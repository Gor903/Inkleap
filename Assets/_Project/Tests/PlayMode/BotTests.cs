using System.Collections;
using Inkleap.Core;
using Inkleap.Game;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Inkleap.Tests.PlayMode
{
    // A bot plays through the real scene with touches only: Play on the menu, then a press at every committed play tap.
    public class BotTests : AppTestFixture
    {
        [UnityTest]
        public IEnumerator Level1_PlayedByTouch_ShowsTheClearSealAt100Percent()
        {
            yield return Boot();
            Assert.AreEqual(ScreenId.Menu, app.Router.Current);
            yield return Click(app.Menu.PlayButton);
            Assert.AreEqual(ScreenId.Game, app.Router.Current);
            Assert.AreEqual(0, app.LevelIndex);
            int deaths = 0;
            Run.Died += () => deaths++;

            yield return PlayByTouch(app.Levels[0].PlayTaps, () => app.Router.Current == ScreenId.Results, "the results card");

            Assert.AreEqual(0, deaths, "the committed play taps should clear level 1 first time");
            Assert.AreEqual(RunState.Cleared, Run.State);
            Assert.IsTrue(app.Results.gameObject.activeInHierarchy);
            Assert.IsTrue(app.Results.Seal.activeInHierarchy, "no CLEAR seal");
            Assert.AreEqual(Strings.ResultLine(100, 1), app.Results.LineLabel.text);
            Assert.IsFalse(app.Results.AssistedLabel.gameObject.activeSelf);
            Assert.IsTrue(app.Progress.IsCleared(0));
            Assert.IsTrue(app.Progress.IsUnlocked(1));
            Assert.AreEqual(100, app.Progress.BestPercent(0));
        }

        [UnityTest]
        public IEnumerator Continue_AfterADeath_ResumesAtTheRuleBar_AndTheClearIsAssisted()
        {
            yield return Boot();
            yield return Click(app.Menu.PlayButton);
            var level = app.Levels[0];

            yield return Advance(() => Run.State == RunState.Dead, "a death at the first thorn");
            double death = Run.DeathBeat;
            double resume = Run.Session.ResumeBeat(death);
            Assert.Greater(resume, 0.0);
            yield return Advance(() => app.ContinueOffer.IsShown, "the continue offer");

            yield return Click(app.ContinueOffer.AcceptButton);
            Assert.AreEqual(1, ads.RewardedShows);
            Assert.AreEqual(1, Run.Try, "a continue keeps the same try");
            Assert.IsTrue(Run.Session.ContinueUsed);
            Assert.AreEqual(resume, Run.Sim.Time, 1e-9);

            yield return PlayByTouch(level.PlayTaps, () => app.Router.Current == ScreenId.Results, "the assisted clear");
            Assert.IsTrue(app.Results.Seal.activeInHierarchy);
            Assert.IsTrue(app.Results.AssistedLabel.gameObject.activeInHierarchy, "the clear should be marked assisted");
            Assert.IsTrue(app.Progress.IsCleared(0));
            Assert.IsTrue(app.Progress.IsAssisted(0));
            Assert.IsTrue(app.Progress.IsUnlocked(1), "an assisted clear still unlocks the next level");
        }
    }
}
