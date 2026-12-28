using System;
using Inkleap.Ads;
using Inkleap.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Inkleap.Game
{
    // Owns the save, the progress and the run, and moves between screens; ads are asked for only at their decision points.
    public sealed class AppController : MonoBehaviour
    {
        const string SaveFileName = "save.json";

        // Tests point these at fakes; null means the real file, ad network, store, vibrator and audio clock.
        public static string SavePathOverride;
        public static IAdService AdServiceOverride;
        public static IPurchaseService PurchaseServiceOverride;
        public static IHapticsDriver HapticsDriverOverride;
        public static IAudioClock ClockOverride;

        [SerializeField] GameConfig config;
        [SerializeField] SpriteLibrary sprites;
        [SerializeField] Camera worldCamera;
        [SerializeField] TextAsset[] levelFiles;
        [SerializeField] AudioClip[] songs;
        [SerializeField] AudioClip leapSound;
        [SerializeField] AudioClip landSound;
        [SerializeField] AudioClip splashSound;
        [SerializeField] AudioClip stampSound;
        [SerializeField] SfxPool sfx;
        [SerializeField] ScreenRouter router;
        [SerializeField] MenuScreen menu;
        [SerializeField] LevelSelectScreen levelSelect;
        [SerializeField] Hud hud;
        [SerializeField] PauseScreen pause;
        [SerializeField] ResultsScreen results;
        [SerializeField] TrailsScreen trails;
        [SerializeField] SettingsScreen settings;

        IAudioClock _clock;
        IHapticsDriver _hapticsDriver;
        Haptics _haptics;
        InterstitialPacing _pacing;
        double _sessionStart;
        double _levelStartedAt;
        double _tryStartedAt;
        double _tryBestX;
        bool _firstTry;
        bool _tryCounted;
        bool _awaitingAd;
        bool _booted;

        public GameConfig Config => config;
        public ScreenRouter Router => router;
        public MenuScreen Menu => menu;
        public LevelSelectScreen LevelSelect => levelSelect;
        public Hud Hud => hud;
        public PauseScreen Pause => pause;
        public ResultsScreen Results => results;
        public ContinueOfferScreen ContinueOffer => hud.ContinueOffer;
        public TrailsScreen Trails => trails;
        public SettingsScreen Settings => settings;
        public SfxPool Sfx => sfx;
        public SaveService Save { get; private set; }
        public Progress Progress { get; private set; }
        public IAdService Ads { get; private set; }
        public IPurchaseService Store { get; private set; }

        // Tests swap this out, so a press never opens a real browser.
        public Action<string> OpenUrl { get; set; } = Application.OpenURL;
        public RunRig Rig { get; private set; }
        public LevelData[] Levels { get; private set; }
        public int LevelIndex { get; private set; }

        RunController Run => Rig.Controller;
        int MaxBlossoms => Levels.Length * LevelBuilder.BlossomsPerLevel;
        double SessionSeconds => _clock.RealtimeNow - _sessionStart;

        void Start() => Boot();

        public void Boot()
        {
            if (_booted) return;
            _booted = true;
            // Paced by the target, not the display; skipped in edit mode, where the setting would be saved into the project.
            if (Application.isPlaying)
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = config.ui.targetFrameRate;
            }

            Levels = new LevelData[levelFiles.Length];
            for (int i = 0; i < levelFiles.Length; i++)
                Levels[i] = LevelData.FromDto(JsonUtility.FromJson<LevelDto>(levelFiles[i].text));
            Save = new SaveService(SavePathOverride ?? SaveService.DefaultPath(SaveFileName), Levels.Length);
            Progress = new Progress(Save.Data);

            _clock = ClockOverride ?? new UnityAudioClock();
            _hapticsDriver = HapticsDriverOverride ?? new AndroidHapticsDriver();
            _haptics = new Haptics(() => Save.Data.haptics, _hapticsDriver);
            PickServices();
            _pacing = new InterstitialPacing(config.adPacing);
            _sessionStart = _clock.RealtimeNow;

            Rig = RunRig.Build(config, sprites, worldCamera);
            Rig.Clock = _clock;
            Rig.Input.RegisterBlocker((RectTransform)hud.PauseButton.transform);
            Rig.Input.RegisterBlocker((RectTransform)hud.ContinueOffer.AcceptButton.transform);
            sfx.Volume = Save.Data.sfxVolume;
            router.SetWorld(Rig.gameObject);
            router.Changed += OnScreenChanged;
            Wire();
            Ads.Init();
            Store.Init();
            ShowMenu();
            Store.CheckRemoveAds(OnRemoveAdsChecked);
        }

        // The one place that knows the platform; everything else talks to the interfaces.
        void PickServices()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            Ads = AdServiceOverride ?? new AdMobAdService();
            Store = PurchaseServiceOverride ?? new StorePurchaseService();
#elif UNITY_EDITOR
            Ads = AdServiceOverride ?? new EditorAdService();
            Store = PurchaseServiceOverride ?? new EditorPurchaseService();
#else
            Ads = AdServiceOverride ?? new NullAdService();
            Store = PurchaseServiceOverride ?? new NullPurchaseService();
#endif
        }

        void Wire()
        {
            menu.Init();
            menu.PlayPressed += () => OpenLevel(NextLevel());
            menu.LevelsPressed += ShowLevelSelect;
            menu.TrailsPressed += ShowTrails;
            menu.SettingsPressed += ShowSettings;
            menu.RemoveAds.Pressed += BuyRemoveAds;

            levelSelect.Init();
            levelSelect.LevelPressed += i => OpenLevel(i);
            levelSelect.BackPressed += ShowMenu;

            hud.PauseButton.onClick.AddListener(PauseRun);
            hud.ContinueOffer.Init();
            hud.ContinueOffer.AcceptPressed += AcceptContinue;

            pause.Init();
            pause.ResumePressed += ResumeRun;
            pause.RestartPressed += RestartRun;
            pause.LevelsPressed += LeaveToLevels;
            pause.Calibration.Stepped += StepCalibration;

            results.Init();
            results.RetryPressed += () => CloseResults(() => OpenLevel(LevelIndex));
            results.NextPressed += () => CloseResults(() => OpenLevel(LevelIndex + 1));
            results.MenuPressed += () => CloseResults(ShowMenu);

            trails.Init();
            trails.TrailPressed += ChooseTrail;
            trails.BackPressed += ShowMenu;

            settings.Init();
            settings.BackPressed += CloseSettings;
            settings.MusicChanged += SetMusicVolume;
            settings.SfxChanged += SetSfxVolume;
            settings.HapticsPressed += ToggleHaptics;
            settings.Calibration.Stepped += StepCalibration;
            settings.RestorePressed += RestorePurchases;
            settings.PrivacyPressed += ShowPrivacyPolicy;
            settings.AdChoicesPressed += () => Ads.ShowPrivacyOptions();
            settings.RemoveAds.Pressed += BuyRemoveAds;

            Ads.ReadinessChanged += OnAdsReadinessChanged;
            Store.RemoveAdsOwned += OnRemoveAdsOwned;
            Store.Changed += RefreshStoreOffer;

            Run.TryStarted += OnTryStarted;
            Run.Died += OnDied;
            Run.Cleared += OnCleared;
            Run.Leapt += () => sfx.Play(leapSound);
            Run.Landed += () => sfx.Play(landSound);
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            // Android's back button arrives as Escape.
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Back();
            Refresh(Time.unscaledDeltaTime);
        }

        void OnApplicationPause(bool paused)
        {
            if (!_booted || !paused) return;
            if (router.Current == ScreenId.Game) PauseRun();
            // Android may kill a backgrounded app without another word, so the try in hand is written now.
            if (TryInHand) RecordCurrentTry(Math.Max(_tryBestX, Run.Sim.X));
            Save.Save();
        }

        bool TryInHand => !_firstTry && Run.State != RunState.Idle && Run.State != RunState.Cleared;

        // A try counted early, at an app pause, only raises its best when it really ends.
        void RecordCurrentTry(double bestX)
        {
            Progress.RecordTry(LevelIndex, PercentOf(bestX), countTry: !_tryCounted);
            _tryCounted = true;
        }

        void EndTry(double bestX)
        {
            RecordCurrentTry(bestX);
            _tryCounted = false;
            Save.Save();
        }

        void OnDestroy()
        {
            (_hapticsDriver as IDisposable)?.Dispose();
            if (Ads != null) Ads.ReadinessChanged -= OnAdsReadinessChanged;
            if (Store != null)
            {
                Store.RemoveAdsOwned -= OnRemoveAdsOwned;
                Store.Changed -= RefreshStoreOffer;
            }
        }

        // Per-frame screen state: the HUD numbers and whether the continue offer is up.
        public void Refresh(float deltaSeconds = 0f)
        {
            if (!_booted) return;
            if (router.Current == ScreenId.Results) results.Animate(deltaSeconds);
            if (!ScreenRouter.ShowsWorld(router.Current) || Run.State == RunState.Idle) return;

            double now = _clock.RealtimeNow;
            var ui = config.ui;
            int best = Math.Max(Progress.BestPercent(LevelIndex), PercentOf(_tryBestX));
            bool banner = Run.Session.Try > 1 && now - _tryStartedAt < ui.tryBannerSeconds;
            bool caption = Run.Session.Try == 1 && now - _levelStartedAt < ui.captionSeconds;
            hud.Sync(PercentOf(Run.Sim.X), best, Run.Sim.Mask, Run.Try, banner, caption);
            hud.ContinueOffer.SetShown(router.Current == ScreenId.Game && !_awaitingAd && Run.ContinueOffered && Ads.IsRewardedReady);
        }

        public void Back()
        {
            ScreenId from = router.Current;
            ScreenId to = ScreenNav.BackFrom(from);
            if (to == from) return;
            switch (to)
            {
                case ScreenId.Pause:
                    PauseRun();
                    break;
                case ScreenId.Game:
                    ResumeRun();
                    break;
                case ScreenId.LevelSelect:
                    CloseResults(ShowLevelSelect);
                    break;
                default:
                    if (from == ScreenId.Settings) CloseSettings();
                    else ShowMenu();
                    break;
            }
        }

        public bool OpenLevel(int index)
        {
            if (!Progress.IsUnlocked(index)) return false;
            Run.Stop();
            LevelIndex = index;
            _firstTry = true;
            _tryCounted = false;
            _tryBestX = 0;
            _awaitingAd = false;
            router.Show(ScreenId.Game);
            Run.CalibrationMs = Save.Data.calibrationMs;
            Rig.Music.Volume = Save.Data.musicVolume;
            Rig.Trail.SetTint(Palette.TrailTint(Save.Data.selectedTrail));
            LevelData level = Levels[index];
            hud.Begin(Strings.LevelCaption(level.Number, level.Adds));
            _levelStartedAt = _clock.RealtimeNow;
            Rig.Begin(level, index < songs.Length ? songs[index] : null, Progress.Tries(index));
            Refresh();
            return true;
        }

        int NextLevel()
        {
            for (int i = 0; i < Levels.Length; i++)
                if (Progress.IsUnlocked(i) && !Progress.IsCleared(i)) return i;
            return Levels.Length - 1;
        }

        int PercentOf(double x) => RunSession.Percent(x, Levels[LevelIndex].Beats);

        void ShowMenu()
        {
            int next = NextLevel();
            menu.Show(Strings.PlayLabel(next + 1, Levels[next].Name, Progress.BestPercent(next)),
                Strings.BlossomTotal(Progress.TotalBlossoms, MaxBlossoms));
            menu.TintTrail(Palette.TrailTint(Save.Data.selectedTrail));
            RefreshStoreOffer();
            router.Show(ScreenId.Menu);
        }

        void ShowLevelSelect()
        {
            var nodes = levelSelect.Nodes;
            for (int i = 0; i < nodes.Length && i < Levels.Length; i++)
            {
                bool unlocked = Progress.IsUnlocked(i);
                bool cleared = Progress.IsCleared(i);
                string status = Strings.NodeStatus(unlocked, cleared, Progress.IsAssisted(i), Progress.BestPercent(i), Levels[i].Bpm);
                nodes[i].Show(new LevelNodeView(Levels[i].Name, status, unlocked, cleared, Progress.Blossoms(i), levelSelect.Art));
            }
            levelSelect.TotalLabel.text = Strings.BlossomsLabel(Progress.TotalBlossoms, MaxBlossoms);
            levelSelect.ShowPipAt(NextLevel());
            router.Show(ScreenId.LevelSelect);
        }

        void ShowTrails()
        {
            int total = Progress.TotalBlossoms;
            var cards = trails.Cards;
            for (int i = 0; i < cards.Length && i < TrailCatalog.All.Count; i++)
            {
                Trail trail = TrailCatalog.All[i];
                bool unlocked = TrailCatalog.IsUnlocked(i, total);
                bool selected = i == Save.Data.selectedTrail;
                string status = !unlocked ? Strings.NeedsBlossoms(trail.RequiredBlossoms) : selected ? Strings.Selected : "";
                cards[i].Show(trail.Name, status, Palette.TrailTint(i), unlocked, selected);
            }
            trails.TotalLabel.text = Strings.BlossomsLabel(total, MaxBlossoms);
            router.Show(ScreenId.Trails);
        }

        void ShowSettings()
        {
            var d = Save.Data;
            settings.Show(d.musicVolume, d.sfxVolume, d.haptics, d.haptics ? Strings.On : Strings.Off);
            settings.ShowAdChoices(Ads.PrivacyOptionsRequired);
            settings.ShowMessage(null);
            RefreshStoreOffer();
            ShowCalibration();
            router.Show(ScreenId.Settings);
        }

        void CloseSettings()
        {
            Save.Save();
            ShowMenu();
        }

        void OnScreenChanged(ScreenId id)
        {
            if (BannerRules.ShouldShow(id, Save.Data.adsRemoved)) Ads.ShowBanner();
            else Ads.HideBanner();
            if (id == ScreenId.Pause) ShowCalibration();
        }

        void OnTryStarted()
        {
            // The try that just ended is saved here, not at the death, so a continue keeps it the same try.
            if (!_firstTry) EndTry(_tryBestX);
            _firstTry = false;
            _tryBestX = 0;
            _tryStartedAt = _clock.RealtimeNow;
        }

        void OnDied()
        {
            _tryBestX = Math.Max(_tryBestX, Run.LastDeathX);
            sfx.Play(splashSound);
            _haptics.Buzz(config.ui.deathBuzzMs, config.ui.deathBuzzAmplitude);
        }

        void OnCleared()
        {
            bool assisted = Run.Session.Assisted;
            int mask = Run.Sim.Mask;
            Progress.RecordClear(LevelIndex, SaveRules.MaxPercent, mask, assisted, countTry: !_tryCounted);
            _tryCounted = false;
            Save.Save();
            sfx.Play(stampSound);
            hud.ContinueOffer.SetShown(false);
            results.Show(Levels[LevelIndex].Name, Strings.ResultLine(SaveRules.MaxPercent, Progress.Tries(LevelIndex)),
                mask, assisted, LevelIndex + 1 < Levels.Length, config.ui);
            router.Show(ScreenId.Results);
        }

        void PauseRun()
        {
            if (_awaitingAd) return;
            Run.Pause();
            if (Run.State == RunState.Paused) router.Show(ScreenId.Pause);
        }

        void ResumeRun()
        {
            router.Show(ScreenId.Game);
            Run.Resume();
        }

        void RestartRun()
        {
            if (Run.State != RunState.Cleared) _tryBestX = Math.Max(_tryBestX, Run.Sim.X);
            router.Show(ScreenId.Game);
            Run.Restart();
        }

        void LeaveToLevels()
        {
            if (Run.State != RunState.Idle && Run.State != RunState.Cleared) EndTry(Math.Max(_tryBestX, Run.Sim.X));
            Run.Stop();
            MaybeInterstitial(AdMoment.LeftLevelToMenu, ShowLevelSelect);
        }

        void CloseResults(Action next)
        {
            Run.Stop();
            MaybeInterstitial(AdMoment.ResultsClosed, next);
        }

        void MaybeInterstitial(AdMoment moment, Action proceed)
        {
            double now = SessionSeconds;
            if (_pacing.ShouldShow(moment, now, Save.Data.adsRemoved))
            {
                // With no ad ready the call only drops an expired one and asks for a new one, so nothing counts as shown.
                if (Ads.IsInterstitialReady) _pacing.NoteInterstitialShown(now);
                Ads.ShowInterstitial(proceed);
                return;
            }
            proceed();
        }

        // The restart is held by pausing the death while the ad plays; an unearned ad lets it carry on.
        void AcceptContinue()
        {
            if (_awaitingAd || !Run.ContinueOffered || !Ads.IsRewardedReady) return;
            _awaitingAd = true;
            Run.Pause();
            hud.ContinueOffer.SetShown(false);
            Ads.ShowRewarded(earned =>
            {
                _awaitingAd = false;
                if (!earned || !Run.AcceptContinue()) Run.Resume();
            });
        }

        void ChooseTrail(int index)
        {
            if (!TrailCatalog.IsUnlocked(index, Progress.TotalBlossoms)) return;
            Save.Data.selectedTrail = index;
            Save.Save();
            ShowTrails();
        }

        void SetMusicVolume(float volume)
        {
            Save.Data.musicVolume = volume;
            Rig.Music.Volume = volume;
        }

        void SetSfxVolume(float volume)
        {
            Save.Data.sfxVolume = volume;
            sfx.Volume = volume;
        }

        void ToggleHaptics()
        {
            Save.Data.haptics = !Save.Data.haptics;
            settings.HapticsLabel.text = Save.Data.haptics ? Strings.On : Strings.Off;
            Save.Save();
        }

        void StepCalibration(int direction)
        {
            var range = config.calibration;
            int ms = Mathf.Clamp(Save.Data.calibrationMs + direction * range.stepMs, range.minMs, range.maxMs);
            Save.Data.calibrationMs = ms;
            Run.CalibrationMs = ms;
            ShowCalibration();
            Save.Save();
        }

        void ShowCalibration()
        {
            string text = Strings.CalibrationValue(Save.Data.calibrationMs);
            settings.Calibration.Value.text = text;
            pause.Calibration.Value.text = text;
        }

        void BuyRemoveAds()
        {
            if (!Save.Data.adsRemoved) Store.BuyRemoveAds();
        }

        // A purchase or a restore: the banner goes at once and no interstitial is asked for again.
        void OnRemoveAdsOwned()
        {
            if (!Save.Data.adsRemoved)
            {
                Save.Data.adsRemoved = true;
                Save.Save();
            }
            Ads.HideBanner();
            RefreshStoreOffer();
        }

        // Only a definite "not listed" takes Remove ads back; a silent store leaves the player's purchase alone.
        void OnRemoveAdsChecked(bool owned)
        {
            if (owned || !Save.Data.adsRemoved) return;
            Save.Data.adsRemoved = false;
            Save.Save();
            RefreshStoreOffer();
            OnScreenChanged(router.Current);
        }

        void RefreshStoreOffer()
        {
            string label = Strings.RemoveAdsLabel(Store.RemoveAdsPrice);
            bool owned = Save.Data.adsRemoved;
            menu.RemoveAds.Show(owned, Store.CanBuy, label);
            settings.RemoveAds.Show(owned, Store.CanBuy, label);
        }

        void RestorePurchases()
        {
            settings.ShowMessage(null);
            Store.Restore(result => settings.ShowMessage(result switch
            {
                RestoreResult.Restored => Strings.RestoreDone,
                RestoreResult.NothingFound => Strings.RestoreNothing,
                _ => Strings.RestoreFailed,
            }));
        }

        void ShowPrivacyPolicy() => OpenUrl(AdSettings.PrivacyPolicyUrl);

        // The consent answer arrives with the ads and decides whether Settings offers the ad choices.
        void OnAdsReadinessChanged()
        {
            if (router.Current == ScreenId.Settings) settings.ShowAdChoices(Ads.PrivacyOptionsRequired);
        }
    }
}
