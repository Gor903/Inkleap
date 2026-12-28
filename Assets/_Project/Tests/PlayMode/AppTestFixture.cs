using System;
using System.Collections;
using System.IO;
using Inkleap.Ads;
using Inkleap.Core;
using Inkleap.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Inkleap.Tests.PlayMode
{
    public sealed class FakeAds : IAdService
    {
        public bool RewardedReady = true;
        public bool Earn = true;
        public int RewardedShows, InterstitialShows;
        public bool BannerVisible { get; private set; }

        public event Action ReadinessChanged
        {
            add { }
            remove { }
        }

        public void Init() { }
        public bool IsRewardedReady => RewardedReady;
        public bool IsInterstitialReady => true;
        public bool PrivacyOptionsRequired => false;
        public void ShowPrivacyOptions() { }

        public void ShowRewarded(Action<bool> onDone)
        {
            RewardedShows++;
            onDone(Earn);
        }

        public void ShowInterstitial(Action onClosed)
        {
            InterstitialShows++;
            onClosed();
        }

        public void ShowBanner() => BannerVisible = true;
        public void HideBanner() => BannerVisible = false;
    }

    public sealed class SilentHaptics : IHapticsDriver
    {
        public void Vibrate(long milliseconds, int amplitude) { }
    }

    // A clock the test moves by hand; the input system's clock is moved with it, so a touch stamped at a beat's time is on the run's timeline.
    public sealed class SharedClock : IAudioClock
    {
        readonly Action<double> _setInputTime;

        public SharedClock(double start, Action<double> setInputTime)
        {
            RealtimeNow = start;
            _setInputTime = setInputTime;
            _setInputTime(start);
        }

        public double RealtimeNow { get; private set; }
        public double DspNow => RealtimeNow;

        public void Advance(double seconds)
        {
            RealtimeNow += seconds;
            _setInputTime(RealtimeNow);
        }
    }

    // Boots the real Main scene against a throwaway save and drives it only through injected touches and keys.
    public abstract class AppTestFixture : InputTestFixture
    {
        protected const string MainScene = "Main";
        protected const double Frame = 1.0 / 60;
        const int FrameLimit = 20000;
        const float WaitSeconds = 10f;

        protected Touchscreen touch;
        protected Keyboard keyboard;
        protected AppController app;
        protected FakeAds ads;
        protected SharedClock clock;
        protected string savePath;
        string saveDir;
        int nextTouchId = 1;

        protected RunController Run => app.Rig.Controller;

        public override void TearDown()
        {
            // The scene would otherwise live on into the next test, still playing and still listening for touches.
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects()) UnityEngine.Object.Destroy(root);
            AppController.SavePathOverride = null;
            AppController.AdServiceOverride = null;
            AppController.PurchaseServiceOverride = null;
            AppController.HapticsDriverOverride = null;
            AppController.ClockOverride = null;
            if (saveDir != null && Directory.Exists(saveDir)) Directory.Delete(saveDir, true);
            base.TearDown();
        }

        // fakeClock false runs on the real audio clock, for the device-only tests; adService and store replace the fakes.
        protected IEnumerator Boot(bool fakeClock = true, Action<SaveData> seed = null, IAdService adService = null, IPurchaseService store = null)
        {
            saveDir = Path.Combine(Application.temporaryCachePath, "inkleap-tests", Guid.NewGuid().ToString("N"));
            savePath = Path.Combine(saveDir, "save.json");
            Directory.CreateDirectory(saveDir);
            if (seed != null)
            {
                var data = SaveRules.Fresh(10);
                seed(data);
                File.WriteAllText(savePath, JsonUtility.ToJson(data));
            }
            AppController.SavePathOverride = savePath;
            ads = new FakeAds();
            AppController.AdServiceOverride = adService ?? ads;
            AppController.PurchaseServiceOverride = store ?? new EditorPurchaseService();
            AppController.HapticsDriverOverride = new SilentHaptics();
            if (fakeClock)
            {
                clock = new SharedClock(currentTime + 1.0, t => currentTime = t);
                AppController.ClockOverride = clock;
            }
            touch = InputSystem.AddDevice<Touchscreen>();
            keyboard = InputSystem.AddDevice<Keyboard>();

            SceneManager.LoadScene(MainScene);
            yield return null;
            yield return null;
            app = UnityEngine.Object.FindAnyObjectByType<AppController>();
            Assert.IsNotNull(app, "Main has no AppController");
            Assert.IsNotNull(app.Progress, "the AppController did not start");
        }

        // A real touch on the button's centre, so the event system and the raycaster are in the path.
        protected IEnumerator Click(Button button)
        {
            // A screen shown in the previous frame is raycastable only one frame later.
            yield return null;
            Assert.IsTrue(button.gameObject.activeInHierarchy, button.name + " is not on screen");
            var rect = (RectTransform)button.transform;
            Vector2 px = rect.TransformPoint(rect.rect.center);
            int id = nextTouchId++;
            BeginTouch(id, px);
            yield return null;
            EndTouch(id, px);
            yield return null;
        }

        // Escape is Android's back button; queued so the next frame's input update is the one that sees it.
        protected IEnumerator PressBack()
        {
            Press(keyboard.escapeKey, queueEventOnly: true);
            yield return null;
            Release(keyboard.escapeKey, queueEventOnly: true);
            yield return null;
        }

        // A press on the play field, stamped with the exact time it lands on, as a real press between frames is.
        protected void TouchAt(double time)
        {
            var px = new Vector2(Screen.width * 0.5f, Screen.height * 0.6f);
            int id = nextTouchId++;
            BeginTouch(id, px, time: time);
            EndTouch(id, px, time: time);
        }

        // Plays the given taps by touch until done; the clock moves twice a frame's worth per frame to keep the test short.
        protected IEnumerator PlayByTouch(double[] taps, Func<bool> done, string what)
        {
            int next = 0;
            for (int f = 0; f < FrameLimit && !done(); f++)
            {
                clock.Advance(Frame * 2);
                while (next < taps.Length && taps[next] < Run.Sim.Time) next++;
                while (next < taps.Length && Run.State != RunState.Dead && Run.RealtimeAtBeat(taps[next]) <= clock.RealtimeNow)
                    TouchAt(Run.RealtimeAtBeat(taps[next++]));
                yield return null;
            }
            Assert.IsTrue(done(), "timed out waiting for " + what);
        }

        protected IEnumerator Advance(Func<bool> done, string what, double step = Frame)
        {
            for (int f = 0; f < FrameLimit && !done(); f++)
            {
                clock.Advance(step);
                yield return null;
            }
            Assert.IsTrue(done(), "timed out waiting for " + what);
        }

        protected static IEnumerator WaitFor(Func<bool> condition, string what)
        {
            float deadline = Time.realtimeSinceStartup + WaitSeconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline) Assert.Fail("Timed out waiting for " + what + ".");
                yield return null;
            }
        }
    }
}
