using System;
using System.IO;
using Inkleap.Ads;
using Inkleap.Core;
using Inkleap.Editor;
using Inkleap.Game;
using Inkleap.Tests.Game;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Inkleap.Tests.App
{
    public sealed class SpyAdService : IAdService
    {
        public bool RewardedReady = true;
        public bool InterstitialReady = true;
        public bool Earn = true;
        public bool HoldRewarded;
        public Action<bool> PendingRewarded;
        public int RewardedShows, InterstitialShows, BannerShows, BannerHides;
        public bool BannerVisible { get; private set; }
        public bool PrivacyRequired;
        public int PrivacyShows;

        public event Action ReadinessChanged;

        public void Init() { }
        public bool IsRewardedReady => RewardedReady;
        public bool IsInterstitialReady => InterstitialReady;
        public bool PrivacyOptionsRequired => PrivacyRequired;
        public void ShowPrivacyOptions() => PrivacyShows++;

        public void RaiseReadinessChanged() => ReadinessChanged?.Invoke();

        public void ShowRewarded(Action<bool> onDone)
        {
            RewardedShows++;
            if (HoldRewarded) PendingRewarded = onDone;
            else onDone(Earn);
        }

        public void ShowInterstitial(Action onClosed)
        {
            InterstitialShows++;
            onClosed();
        }

        public void ShowBanner()
        {
            BannerShows++;
            BannerVisible = true;
        }

        public void HideBanner()
        {
            BannerHides++;
            BannerVisible = false;
        }
    }

    public sealed class NoHaptics : IHapticsDriver
    {
        public int Buzzes;
        public void Vibrate(long milliseconds, int amplitude) => Buzzes++;
    }

    // Builds the real scene into an empty one, boots the app against a throwaway save and a stepped clock, and ticks it by hand.
    public abstract class AppFixture : InputTestFixture
    {
        protected const double Frame = 1.0 / 60;
        const double MaxSeconds = 150.0;

        protected AppController app;
        protected FakeAudioClock clock;
        protected SpyAdService ads;
        protected EditorPurchaseService store;
        protected readonly System.Collections.Generic.List<string> openedUrls = new System.Collections.Generic.List<string>();
        protected NoHaptics haptics;
        protected string savePath;
        string saveDir;

        protected RunController Run => app.Rig.Controller;

        public override void Setup()
        {
            base.Setup();
            saveDir = Path.Combine(Application.temporaryCachePath, "inkleap-tests", Guid.NewGuid().ToString("N"));
            savePath = Path.Combine(saveDir, "save.json");
            clock = new FakeAudioClock();
            ads = new SpyAdService();
            store = new EditorPurchaseService();
            openedUrls.Clear();
            haptics = new NoHaptics();
            AppController.SavePathOverride = savePath;
            AppController.ClockOverride = clock;
            AppController.AdServiceOverride = ads;
            AppController.PurchaseServiceOverride = store;
            AppController.HapticsDriverOverride = haptics;
        }

        public override void TearDown()
        {
            AppController.SavePathOverride = null;
            AppController.ClockOverride = null;
            AppController.AdServiceOverride = null;
            AppController.PurchaseServiceOverride = null;
            AppController.HapticsDriverOverride = null;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (Directory.Exists(saveDir)) Directory.Delete(saveDir, true);
            base.TearDown();
        }

        protected void Boot()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneBuilder.Populate();
            app = Object.FindAnyObjectByType<AppController>();
            Assert.IsNotNull(app, "the built scene has no AppController");
            app.OpenUrl = openedUrls.Add;
            app.Boot();
        }

        protected void Reload() => Boot();

        protected void Seed(Action<SaveData> edit)
        {
            var data = SaveRules.Fresh(10);
            edit(data);
            Directory.CreateDirectory(saveDir);
            File.WriteAllText(savePath, JsonUtility.ToJson(data));
        }

        protected SaveData ReadSave() => new SaveService(savePath, 10).Data;

        protected void Step(double seconds = Frame)
        {
            clock.Advance(seconds);
            app.Rig.Tick(clock.DspNow, clock.RealtimeNow, (float)seconds);
            app.Refresh();
        }

        protected void RunFor(double seconds)
        {
            for (double t = 0; t < seconds - 1e-9; t += Frame) Step();
        }

        protected void RunUntil(Func<bool> done, string what)
        {
            for (double t = 0; t < MaxSeconds && !done(); t += Frame) Step();
            Assert.IsTrue(done(), "timed out waiting for " + what);
        }

        // Feeds each tap at its exact time, as a press between frames is stamped; taps behind the run are skipped.
        protected void PlayTaps(double[] taps, Func<bool> done, string what)
        {
            int next = 0;
            for (double t = 0; t < MaxSeconds && !done(); t += Frame)
            {
                clock.Advance(Frame);
                while (next < taps.Length && taps[next] < Run.Sim.Time) next++;
                while (next < taps.Length && Run.RealtimeAtBeat(taps[next]) <= clock.RealtimeNow)
                    app.Rig.Input.Inject(Run.RealtimeAtBeat(taps[next++]), Vector2.zero);
                app.Rig.Tick(clock.DspNow, clock.RealtimeNow, (float)Frame);
                app.Refresh();
            }
            Assert.IsTrue(done(), "timed out waiting for " + what);
        }

        protected void ClearLevel(int index, double[] taps = null)
        {
            if (app.Router.Current != ScreenId.Game || app.LevelIndex != index) Assert.IsTrue(app.OpenLevel(index), "level " + (index + 1) + " is locked");
            PlayTaps(taps ?? app.Levels[index].PlayTaps, () => app.Router.Current == ScreenId.Results, "the results of level " + (index + 1));
        }

        protected static void Click(Button button)
        {
            Assert.IsTrue(button.gameObject.activeInHierarchy, button.name + " is not on screen");
            Assert.IsTrue(button.interactable, button.name + " is not interactable");
            button.onClick.Invoke();
        }
    }
}
