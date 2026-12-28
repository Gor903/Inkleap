using System.Collections;
using Inkleap.Core;
using Inkleap.Game;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Inkleap.Tests.PlayMode
{
    // The menus through real touches and the back key, on the real scene.
    public class TouchFlowTests : AppTestFixture
    {
        [UnityTest]
        public IEnumerator Menu_Levels_Node_PauseButtonIsNotARunTap_BackKeyWalksBack()
        {
            yield return Boot();
            Assert.IsTrue(ads.BannerVisible);
            yield return Click(app.Menu.LevelsButton);
            Assert.AreEqual(ScreenId.LevelSelect, app.Router.Current);
            yield return Click(app.LevelSelect.Nodes[0].Button);
            Assert.AreEqual(ScreenId.Game, app.Router.Current);
            Assert.IsFalse(ads.BannerVisible);
            yield return Advance(() => Run.State == RunState.Running && Run.Sim.Time > 2.0, "the run to get going");

            int leaps = 0;
            Run.Leapt += () => leaps++;
            yield return Click(app.Hud.PauseButton);
            Assert.AreEqual(ScreenId.Pause, app.Router.Current);
            Assert.AreEqual(RunState.Paused, Run.State);
            yield return PressBack();
            Assert.AreEqual(ScreenId.Game, app.Router.Current);
            yield return Advance(() => Run.State == RunState.Running, "the run to resume");
            Assert.AreEqual(0, leaps, "the press on the pause button must not reach the run");

            yield return PressBack();
            Assert.AreEqual(ScreenId.Pause, app.Router.Current);
            yield return Click(app.Pause.LevelsButton);
            Assert.AreEqual(ScreenId.LevelSelect, app.Router.Current);
            Assert.AreEqual(1, app.Progress.Tries(0));
            yield return PressBack();
            Assert.AreEqual(ScreenId.Menu, app.Router.Current);
        }

        [UnityTest]
        public IEnumerator Progress_SurvivesASceneReload()
        {
            yield return Boot(seed: d => { d.levels[0].cleared = true; d.levels[0].blossomMask = 5; });
            Assert.AreEqual(Strings.PlayLabel(2, "Torn Page", 0), app.Menu.PlayLabel.text);
            Assert.AreEqual(Strings.BlossomTotal(2, 30), app.Menu.BlossomTotal.text);
            yield return Click(app.Menu.PlayButton);
            Assert.AreEqual(1, app.LevelIndex);
        }
    }
}
