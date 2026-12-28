using System.Collections;
using System.IO;
using Inkleap.Core;
using Inkleap.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Inkleap.Tests.PlayMode
{
    // Pictures of the built screens to check by eye, not a correctness test; needs a graphics device, so CI runs it under Xvfb.
    [Category("Screenshots")]
    public class ScreenshotTests : AppTestFixture
    {
        const int Width = 1560;
        const int Height = 720;
        const double GameplayBeat = 30.0;
        // The beats the concept's gameplay mockups are drawn at (mockups.py), so each has a counterpart.
        const double LotusBeat = 25.6;
        const double SealBeat = 10.45;
        const double FogBeat = 25.3;
        const int ClearedForBeats = 8;
        // The best try and try count each concept mockup shows (mockups.py), so its bar's best mark has a counterpart; the level itself stays uncleared.
        static readonly int[] ConceptBest = { 0, 0, 0, 62, 0, 0, 0, 35, 20, 0 };
        static readonly int[] ConceptTries = { 0, 0, 0, 6, 0, 0, 0, 11, 3, 0 };
        // Storyboard frame 7: the enso gate stands about this far ahead of Pip.
        const double GateLead = 1.2;

        RenderTexture rt;
        string outDir;

        [UnityTest]
        public IEnumerator BuiltScreens()
        {
            Prepare();
            yield return Boot(seed: d =>
            {
                for (int i = 0; i < 3; i++)
                {
                    d.levels[i].cleared = true;
                    d.levels[i].bestPercent = 100;
                    d.levels[i].tries = 3;
                }
                d.levels[0].blossomMask = 7;
                d.levels[1].blossomMask = 3;
                d.levels[2].blossomMask = 3;
                d.levels[3].bestPercent = 62;
                d.levels[3].tries = 6;
            });
            yield return Shoot("01-menu");

            yield return Click(app.Menu.LevelsButton);
            yield return Shoot("02-level-select");

            yield return PressBack();
            yield return Click(app.Menu.TrailsButton);
            yield return Shoot("03-trails");

            yield return PressBack();
            yield return Click(app.Menu.SettingsButton);
            yield return Shoot("04-settings");

            yield return PressBack();
            yield return Click(app.Menu.LevelsButton);
            yield return Click(app.LevelSelect.Nodes[0].Button);
            yield return PlayByTouch(app.Levels[0].BlossomTaps, () => Run.Sim.Time >= GameplayBeat, "the middle of level 1");
            yield return Shoot("05-gameplay");

            yield return Click(app.Hud.PauseButton);
            yield return Shoot("06-pause");
            yield return PressBack();
            yield return PlayByTouch(app.Levels[0].BlossomTaps, () => app.Router.Current == ScreenId.Results, "the results");
            for (int i = 0; i < 30; i++) yield return null;
            yield return Shoot("07-results");
        }

        [UnityTest]
        public IEnumerator ConceptBeats(
            [Values("08-gameplay-lotus", "09-gameplay-seal", "10-gameplay-fog", "12-gameplay-gate")] string shot)
        {
            Prepare();
            int level = shot.Contains("lotus") ? 4 : shot.Contains("seal") ? 8 : shot.Contains("fog") ? 9 : 1;
            double beat = level == 4 ? LotusBeat : level == 8 ? SealBeat : level == 9 ? FogBeat : 0;
            yield return Boot(seed: d =>
            {
                for (int i = 0; i < ClearedForBeats; i++) d.levels[i].cleared = i < level - 1 || level == 1;
                d.levels[level - 1].bestPercent = ConceptBest[level - 1];
                d.levels[level - 1].tries = ConceptTries[level - 1];
            });
            yield return Click(app.Menu.LevelsButton);
            yield return Click(app.LevelSelect.Nodes[level - 1].Button);
            if (level == 1) beat = app.Levels[0].Beats - GateLead;
            yield return PlayByTouch(app.Levels[level - 1].BlossomTaps, () => Run.Sim.Time >= beat, "beat " + beat + " of level " + level);
            yield return Shoot(shot);
        }

        [UnityTest]
        public IEnumerator DeathFrame()
        {
            Prepare();
            yield return Boot();
            yield return Click(app.Menu.LevelsButton);
            yield return Click(app.LevelSelect.Nodes[0].Button);
            yield return PlayByTouch(new double[0], () => Run.State == RunState.Dead, "the first death");
            yield return Advance(() => Run.SecondsDead >= app.Config.timing.fadeSeconds, "the paper fade");
            Assert.AreEqual(RunState.Dead, Run.State);
            yield return Shoot("11-death");
        }

        void Prepare()
        {
            Assume.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(GraphicsDeviceType.Null), "screenshots need a graphics device");
            outDir = Path.Combine(Application.dataPath, "..", ".artifacts", "screens");
            Directory.CreateDirectory(outDir);
            rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
        }

        public override void TearDown()
        {
            if (Camera.main != null) Camera.main.targetTexture = null;
            if (rt != null) rt.Release();
            base.TearDown();
        }

        // The overlay canvas does not draw into a render texture, so it rides on the camera for the picture only and goes back before the next touch.
        IEnumerator Shoot(string name)
        {
            var cam = Camera.main;
            var canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            // On the camera the canvas sorts against the run's sprites, so it is put last as the overlay is.
            canvas.sortingOrder = short.MaxValue;
            cam.targetTexture = rt;
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            string path = Path.Combine(outDir, name + ".png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex);
            cam.targetTexture = null;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            TestContext.WriteLine("wrote " + path);
        }
    }
}
