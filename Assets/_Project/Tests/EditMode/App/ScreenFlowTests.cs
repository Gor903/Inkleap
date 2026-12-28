using Inkleap.Core;
using Inkleap.Game;
using NUnit.Framework;
using UnityEngine;

namespace Inkleap.Tests.App
{
    public class ScreenFlowTests : AppFixture
    {
        [Test]
        public void Boot_OpensTheMenu_WithTheBanner()
        {
            Boot();
            Assert.AreEqual(ScreenId.Menu, app.Router.Current);
            Assert.IsTrue(app.Menu.gameObject.activeSelf);
            Assert.AreEqual(Strings.Title, app.Menu.Title.text);
            Assert.AreEqual(Strings.BlossomTotal(0, 30), app.Menu.BlossomTotal.text);
            Assert.AreEqual(Strings.PlayLabel(1, "First Stroke", 0), app.Menu.PlayLabel.text);
            Assert.IsTrue(ads.BannerVisible);
            Assert.IsFalse(app.Rig.gameObject.activeSelf, "the run world stays hidden behind the menus");
        }

        [Test]
        public void Menu_Select_Level_Results_Select()
        {
            Boot();
            Click(app.Menu.LevelsButton);
            Assert.AreEqual(ScreenId.LevelSelect, app.Router.Current);
            Assert.IsTrue(ads.BannerVisible);

            Click(app.LevelSelect.Nodes[0].Button);
            Assert.AreEqual(ScreenId.Game, app.Router.Current);
            Assert.IsFalse(ads.BannerVisible, "no banner during a run");
            Assert.IsTrue(app.Rig.gameObject.activeSelf);
            Assert.AreEqual(0, app.LevelIndex);

            ClearLevel(0);
            Assert.IsTrue(app.Results.gameObject.activeSelf);
            Assert.IsTrue(app.Results.Seal.activeSelf);
            Assert.AreEqual(Strings.ResultLine(100, 1), app.Results.LineLabel.text);
            Assert.AreEqual("First Stroke", app.Results.NameLabel.text);
            Assert.IsFalse(ads.BannerVisible);

            app.Back();
            Assert.AreEqual(ScreenId.LevelSelect, app.Router.Current);
            Assert.AreEqual(RunState.Idle, Run.State);
            Assert.IsFalse(app.Rig.gameObject.activeSelf);
        }

        [Test]
        public void Play_OpensTheFirstUnclearedLevel()
        {
            Seed(d => d.levels[0].cleared = true);
            Boot();
            Assert.AreEqual(Strings.PlayLabel(2, "Torn Page", 0), app.Menu.PlayLabel.text);
            Click(app.Menu.PlayButton);
            Assert.AreEqual(ScreenId.Game, app.Router.Current);
            Assert.AreEqual(1, app.LevelIndex);
        }

        [Test]
        public void Results_NextOpensTheNextLevel_RetryTheSameAndMenuTheMenu()
        {
            Boot();
            ClearLevel(0);
            Click(app.Results.NextButton);
            Assert.AreEqual(ScreenId.Game, app.Router.Current);
            Assert.AreEqual(1, app.LevelIndex);

            app.Back();
            Click(app.Pause.LevelsButton);
            Click(app.LevelSelect.Nodes[0].Button);
            ClearLevel(0);
            Click(app.Results.RetryButton);
            Assert.AreEqual(0, app.LevelIndex);
            Assert.AreEqual(2, app.Progress.Tries(0));
            Assert.AreEqual(3, Run.Try, "a retry counts on from the saved tries");

            ClearLevel(0);
            Click(app.Results.MenuButton);
            Assert.AreEqual(ScreenId.Menu, app.Router.Current);
        }

        [Test]
        public void Pause_FreezesTheRun_AndResumeCarriesOn()
        {
            Boot();
            app.OpenLevel(0);
            RunFor(2.0);
            Click(app.Hud.PauseButton);
            Assert.AreEqual(ScreenId.Pause, app.Router.Current);
            Assert.AreEqual(RunState.Paused, Run.State);
            double x = Run.Sim.X;
            RunFor(1.0);
            Assert.AreEqual(x, Run.Sim.X);

            Click(app.Pause.ResumeButton);
            Assert.AreEqual(ScreenId.Game, app.Router.Current);
            RunFor(1.0);
            Assert.AreEqual(RunState.Running, Run.State);
            Assert.Greater(Run.Sim.X, x);
        }

        [Test]
        public void Pause_Restart_StartsTheNextTry_AndLevelsLeavesTheLevel()
        {
            Boot();
            app.OpenLevel(0);
            RunFor(2.0);
            Click(app.Hud.PauseButton);
            Click(app.Pause.RestartButton);
            Assert.AreEqual(ScreenId.Game, app.Router.Current);
            Assert.AreEqual(2, Run.Try);
            Assert.AreEqual(1, app.Progress.Tries(0));

            RunFor(1.0);
            Click(app.Hud.PauseButton);
            Click(app.Pause.LevelsButton);
            Assert.AreEqual(ScreenId.LevelSelect, app.Router.Current);
            Assert.AreEqual(RunState.Idle, Run.State);
            Assert.AreEqual(2, app.Progress.Tries(0), "leaving mid-run still counts the try");
        }

        [Test]
        public void Back_GoesUpFromEveryScreen()
        {
            Boot();
            Click(app.Menu.LevelsButton);
            app.Back();
            Assert.AreEqual(ScreenId.Menu, app.Router.Current);
            Click(app.Menu.TrailsButton);
            Assert.AreEqual(ScreenId.Trails, app.Router.Current);
            Click(app.Trails.BackButton);
            Assert.AreEqual(ScreenId.Menu, app.Router.Current);
            Click(app.Menu.SettingsButton);
            Assert.AreEqual(ScreenId.Settings, app.Router.Current);
            app.Back();
            Assert.AreEqual(ScreenId.Menu, app.Router.Current);

            Click(app.Menu.LevelsButton);
            Click(app.LevelSelect.BackButton);
            Assert.AreEqual(ScreenId.Menu, app.Router.Current);

            app.OpenLevel(0);
            RunFor(1.0);
            app.Back();
            Assert.AreEqual(ScreenId.Pause, app.Router.Current);
            app.Back();
            Assert.AreEqual(ScreenId.Game, app.Router.Current);
        }

        [Test]
        public void Hud_ShowsProgressTryAndBlossoms()
        {
            Seed(d => { d.levels[0].bestPercent = 40; d.levels[0].tries = 6; });
            Boot();
            app.OpenLevel(0);
            Assert.AreEqual(Strings.Try(7), app.Hud.TryLabel.text);
            RunFor(4.0);
            int percent = RunSession.Percent(Run.Sim.X, app.Levels[0].Beats);
            Assert.Greater(percent, 0);
            Assert.AreEqual(Strings.Percent(percent), app.Hud.PercentLabel.text);
            Assert.AreEqual(percent / 100f, app.Hud.Fill.fillAmount, 0.02f);
            Assert.AreEqual(0.4f, app.Hud.BestMarker.anchorMin.x, 0.001f);
        }

        [Test]
        public void Hud_HidesTheBestMarkUntilThereIsABest()
        {
            Boot();
            app.OpenLevel(0);
            RunFor(1.0);
            Assert.IsFalse(app.Hud.BestMarker.gameObject.activeSelf);
        }

        [Test]
        public void Caption_ShowsWithItsCardAtTheStartOnly_AndTheTryBannerAfterARestart()
        {
            Boot();
            app.OpenLevel(0);
            GameObject card = app.Hud.Caption.transform.parent.gameObject;
            Assert.IsTrue(card.activeSelf);
            Assert.AreEqual(Strings.LevelCaption(1, app.Levels[0].Adds), app.Hud.Caption.text);
            Assert.IsFalse(app.Hud.TryBanner.gameObject.activeSelf);
            RunFor(app.Config.ui.captionSeconds + 0.1);
            Assert.IsFalse(card.activeSelf, "the caption card goes with its text");

            RunUntil(() => Run.Try == 2, "the restart");
            Step();
            Assert.IsTrue(app.Hud.TryBanner.gameObject.activeSelf);
            Assert.AreEqual(Strings.Try(2), app.Hud.TryBanner.text);
            Assert.IsFalse(card.activeSelf);
            RunFor(app.Config.ui.tryBannerSeconds + 0.1);
            Assert.IsFalse(app.Hud.TryBanner.gameObject.activeSelf);
        }

        [Test]
        public void ContinueOffer_AppearsAfterTheDelay_AndResumesABarBack()
        {
            Boot();
            app.OpenLevel(0);
            RunUntil(() => Run.State == RunState.Dead, "the first death");
            Assert.IsFalse(app.ContinueOffer.IsShown, "the offer waits out the accept delay");
            RunFor(0.2);
            Assert.IsTrue(app.ContinueOffer.IsShown);
            double death = Run.DeathBeat;

            Click(app.ContinueOffer.AcceptButton);
            Assert.AreEqual(1, ads.RewardedShows);
            Assert.AreEqual(1, Run.Try);
            Assert.IsTrue(Run.Session.ContinueUsed);
            Assert.AreEqual(Run.Session.ResumeBeat(death), Run.Sim.Time, 1e-9);
            Assert.IsFalse(app.ContinueOffer.IsShown);

            RunUntil(() => Run.State == RunState.Dead, "the second death");
            RunFor(0.3);
            Assert.IsFalse(app.ContinueOffer.IsShown, "only one continue per try");
        }

        [Test]
        public void ContinueOffer_IgnoredOrUnfilled_LetsTheRestartHappen()
        {
            ads.RewardedReady = false;
            Boot();
            app.OpenLevel(0);
            RunUntil(() => Run.State == RunState.Dead, "the first death");
            RunFor(0.3);
            Assert.IsFalse(app.ContinueOffer.IsShown, "no offer without an ad to show");
            RunUntil(() => Run.Try == 2, "the restart");
            Assert.AreEqual(0, ads.RewardedShows);
        }

        [Test]
        public void ContinueOffer_AdNotEarned_ResumesTheRestart()
        {
            ads.Earn = false;
            Boot();
            app.OpenLevel(0);
            RunUntil(() => app.ContinueOffer.IsShown, "the offer");
            Click(app.ContinueOffer.AcceptButton);
            Assert.AreEqual(1, Run.Try);
            RunUntil(() => Run.Try == 2, "the restart after the unearned ad");
        }

        [Test]
        public void Interstitial_IsAskedForOnlyOnceTheSessionIsFiveMinutesOld()
        {
            Boot();
            ClearLevel(0);
            Click(app.Results.MenuButton);
            Assert.AreEqual(0, ads.InterstitialShows);

            clock.Advance(app.Config.adPacing.FirstAdAfterSeconds);
            app.OpenLevel(0);
            ClearLevel(0);
            Click(app.Results.MenuButton);
            Assert.AreEqual(1, ads.InterstitialShows);
            Assert.AreEqual(ScreenId.Menu, app.Router.Current);
        }
    }
}
