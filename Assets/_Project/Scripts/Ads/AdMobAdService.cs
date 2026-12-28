using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace Inkleap.Ads
{
    // AdMob behind the seam: an adaptive bottom banner, one interstitial and one rewarded unit, all held until UMP allows ad requests.
    public sealed class AdMobAdService : IAdService
    {
        const float RetryCheckSeconds = 1f;

        readonly AdSettings settings = AdSettings.Load();
        readonly AdRetry bannerRetry = new AdRetry();
        readonly AdRetry interstitialRetry = new AdRetry();
        readonly AdRetry rewardedRetry = new AdRetry();
        readonly AdRetry consentRetry = new AdRetry();
        BannerView banner;
        InterstitialAd interstitial;
        RewardedAd rewarded;
        bool bannerWanted;
        bool loadingBanner;
        bool loadingInterstitial;
        bool loadingRewarded;
        bool started;

        public event Action ReadinessChanged;

        public void Init()
        {
            MobileAdsEventExecutor.Initialize();
            UpdateConsent();

            // Consent given in an earlier session already allows requests, so ads need not wait for the round-trip.
            StartIfAllowed();
        }

        void UpdateConsent()
        {
            ConsentInformation.Update(new ConsentRequestParameters(), updateError => OnMain(() =>
            {
                ReadinessChanged?.Invoke();
                if (updateError != null)
                {
                    StartIfAllowed();
                    // A first launch with no internet has no earlier consent to go by, and without an answer no ad may load.
                    if (!started) RetryLater(consentRetry, UpdateConsent);
                    return;
                }
                ConsentForm.LoadAndShowConsentFormIfRequired(_ => OnMain(() =>
                {
                    StartIfAllowed();
                    ReadinessChanged?.Invoke();
                }));
            }));
        }

        // The SDK calls back on its own threads; the game's UI and state are main-thread only.
        static void OnMain(Action action) => MobileAdsEventExecutor.ExecuteInUpdate(action);

        void StartIfAllowed()
        {
            if (started || !ConsentInformation.CanRequestAds()) return;
            started = true;
            MobileAds.Initialize(_ => OnMain(() =>
            {
                LoadInterstitial();
                LoadRewarded();
                if (bannerWanted) LoadBanner();
            }));
        }

        public bool IsRewardedReady
        {
            get
            {
                // Nothing else retires a loaded ad that expired unshown, and the offer would stay hidden for good.
                if (AdExpiry.Drop(ref rewarded, ad => ad.CanShowAd(), ad => ad.Destroy())) LoadRewarded();
                return rewarded != null;
            }
        }

        public bool IsInterstitialReady => interstitial != null && interstitial.CanShowAd();

        public void ShowBanner()
        {
            bannerWanted = true;
            if (banner != null) banner.Show();
            else LoadBanner();
        }

        public void HideBanner()
        {
            bannerWanted = false;
            banner?.Hide();
        }

        void LoadBanner()
        {
            if (!started || loadingBanner || banner != null) return;
            loadingBanner = true;
            // The safe width keeps the banner clear of a landscape cutout.
            AdSize size = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(MobileAds.Utils.GetDeviceSafeWidth());
            BannerView view = new BannerView(settings.Banner, size, AdPosition.Bottom);
            view.OnBannerAdLoaded += () => OnMain(() =>
            {
                loadingBanner = false;
                bannerRetry.NoteLoaded();
                banner = view;
                // The screen may have left the menu while the ad loaded.
                if (!bannerWanted) view.Hide();
            });
            view.OnBannerAdLoadFailed += _ => OnMain(() =>
            {
                // A failed refresh of the loaded banner keeps the last ad; only a first load is torn down and retried.
                if (banner == view) return;
                loadingBanner = false;
                view.Destroy();
                RetryLater(bannerRetry, () => { if (bannerWanted) LoadBanner(); });
            });
            view.LoadAd(new AdRequest());
        }

        void LoadRewarded()
        {
            if (!started || loadingRewarded || rewarded != null) return;
            loadingRewarded = true;
            RewardedAd.Load(settings.RewardedContinue, new AdRequest(), (ad, error) => OnMain(() =>
            {
                loadingRewarded = false;
                if (ad == null)
                {
                    RetryLater(rewardedRetry, LoadRewarded);
                    return;
                }
                rewardedRetry.NoteLoaded();
                rewarded = ad;
                ReadinessChanged?.Invoke();
            }));
        }

        void LoadInterstitial()
        {
            if (!started || loadingInterstitial || interstitial != null) return;
            loadingInterstitial = true;
            InterstitialAd.Load(settings.Interstitial, new AdRequest(), (ad, error) => OnMain(() =>
            {
                loadingInterstitial = false;
                if (ad == null)
                {
                    RetryLater(interstitialRetry, LoadInterstitial);
                    return;
                }
                interstitialRetry.NoteLoaded();
                interstitial = ad;
                ReadinessChanged?.Invoke();
            }));
        }

        static bool Online => Application.internetReachability != NetworkReachability.NotReachable;

        // No network or no ad to serve is often brief, so a failed load is never the last one of the session.
        static async void RetryLater(AdRetry retry, Action load)
        {
            if (!retry.TrySchedule(Online)) return;
            do await Awaitable.WaitForSecondsAsync(RetryCheckSeconds);
            while (!retry.Tick(RetryCheckSeconds, Online));
            load();
        }

        public void ShowRewarded(Action<bool> onDone)
        {
            RewardedAd ad = rewarded;
            rewarded = null;
            if (ad == null || !ad.CanShowAd())
            {
                // An expired ad can no longer show, so it is dropped and a fresh one requested.
                ad?.Destroy();
                LoadRewarded();
                ReadinessChanged?.Invoke();
                onDone?.Invoke(false);
                return;
            }

            bool earned = false, finished = false;

            // Close and fail can both arrive for one ad, and the reward lands before either.
            void Finish()
            {
                if (finished) return;
                finished = true;
                ad.Destroy();
                onDone?.Invoke(earned);
                LoadRewarded();
                ReadinessChanged?.Invoke();
            }

            ad.OnAdFullScreenContentClosed += () => OnMain(Finish);
            ad.OnAdFullScreenContentFailed += _ => OnMain(Finish);
            ad.Show(_ => OnMain(() => earned = true));
        }

        public void ShowInterstitial(Action onClosed)
        {
            InterstitialAd ad = interstitial;
            interstitial = null;
            if (ad == null || !ad.CanShowAd())
            {
                ad?.Destroy();
                LoadInterstitial();
                onClosed?.Invoke();
                return;
            }

            bool finished = false;
            void Finish()
            {
                if (finished) return;
                finished = true;
                ad.Destroy();
                onClosed?.Invoke();
                LoadInterstitial();
                ReadinessChanged?.Invoke();
            }

            ad.OnAdFullScreenContentClosed += () => OnMain(Finish);
            ad.OnAdFullScreenContentFailed += _ => OnMain(Finish);
            ad.Show();
        }

        public bool PrivacyOptionsRequired =>
            ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        public void ShowPrivacyOptions()
        {
            if (ConsentInformation.PrivacyOptionsRequirementStatus != PrivacyOptionsRequirementStatus.Required)
            {
                Application.OpenURL(AdSettings.PrivacyPolicyUrl);
                return;
            }

            ConsentForm.ShowPrivacyOptionsForm(error => OnMain(() =>
            {
                if (error != null) Application.OpenURL(AdSettings.PrivacyPolicyUrl);
                StartIfAllowed();
            }));
        }
    }
}
