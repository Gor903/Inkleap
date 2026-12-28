using Inkleap.Core;
using Inkleap.Game;
using NUnit.Framework;

namespace Inkleap.Tests.App
{
    public class SaveReloadTests : AppFixture
    {
        [Test]
        public void AClear_SurvivesAReload()
        {
            Boot();
            ClearLevel(0);
            Reload();
            Assert.IsTrue(app.Progress.IsCleared(0));
            Assert.IsTrue(app.Progress.IsUnlocked(1));
            Assert.AreEqual(1, app.Progress.Tries(0));
            Assert.AreEqual(Strings.PlayLabel(2, "Torn Page", 0), app.Menu.PlayLabel.text);
        }

        [Test]
        public void TriesAndBest_SurviveAReload()
        {
            Boot();
            app.OpenLevel(0);
            RunUntil(() => Run.Try == 2, "a death and restart");
            int best = app.Progress.BestPercent(0);
            Assert.Greater(best, 0);
            Reload();
            Assert.AreEqual(1, app.Progress.Tries(0));
            Assert.AreEqual(best, app.Progress.BestPercent(0));
            Assert.IsFalse(app.Progress.IsCleared(0));
        }

        [Test]
        public void Settings_SurviveAReload_AndReachTheRun()
        {
            Boot();
            Click(app.Menu.SettingsButton);
            app.Settings.MusicSlider.value = 0.3f;
            app.Settings.SfxSlider.value = 0.6f;
            Click(app.Settings.HapticsButton);
            Click(app.Settings.Calibration.Plus);
            Click(app.Settings.Calibration.Plus);
            Assert.AreEqual(Strings.CalibrationValue(10), app.Settings.Calibration.Value.text);
            Assert.AreEqual(Strings.Off, app.Settings.HapticsLabel.text);
            app.Back();

            Reload();
            Assert.AreEqual(0.3f, app.Save.Data.musicVolume, 1e-4f);
            Assert.AreEqual(0.6f, app.Save.Data.sfxVolume, 1e-4f);
            Assert.IsFalse(app.Save.Data.haptics);
            Assert.AreEqual(10, app.Save.Data.calibrationMs);
            app.OpenLevel(0);
            Assert.AreEqual(10, Run.CalibrationMs);
            Assert.AreEqual(0.3f, app.Rig.Music.Volume, 1e-4f);
        }

        [Test]
        public void Calibration_StaysInItsRange()
        {
            Boot();
            Click(app.Menu.SettingsButton);
            for (int i = 0; i < 40; i++) app.Settings.Calibration.Plus.onClick.Invoke();
            Assert.AreEqual(app.Config.calibration.maxMs, app.Save.Data.calibrationMs);
            for (int i = 0; i < 80; i++) app.Settings.Calibration.Minus.onClick.Invoke();
            Assert.AreEqual(app.Config.calibration.minMs, app.Save.Data.calibrationMs);
        }

        [Test]
        public void HapticsOff_SilencesTheDeathBuzz()
        {
            Boot();
            app.OpenLevel(0);
            RunUntil(() => Run.State == RunState.Dead, "a death");
            Assert.AreEqual(1, haptics.Buzzes);
            app.Back();
            Click(app.Pause.LevelsButton);
            app.Back();
            Click(app.Menu.SettingsButton);
            Click(app.Settings.HapticsButton);
            app.Back();
            app.OpenLevel(0);
            RunUntil(() => Run.State == RunState.Dead, "a second death");
            Assert.AreEqual(1, haptics.Buzzes);
        }
    }
}
