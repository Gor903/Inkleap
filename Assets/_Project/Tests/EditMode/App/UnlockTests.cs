using Inkleap.Core;
using Inkleap.Game;
using NUnit.Framework;
using UnityEngine;

namespace Inkleap.Tests.App
{
    public class UnlockTests : AppFixture
    {
        [Test]
        public void ClearingLevel1_UnlocksLevel2_OnTheLevelSelect()
        {
            Boot();
            Click(app.Menu.LevelsButton);
            Assert.IsTrue(app.LevelSelect.Nodes[0].Button.interactable);
            Assert.IsFalse(app.LevelSelect.Nodes[1].Button.interactable);
            Assert.IsFalse(app.OpenLevel(1));

            Click(app.LevelSelect.Nodes[0].Button);
            ClearLevel(0);
            app.Back();
            Assert.IsTrue(app.LevelSelect.Nodes[1].Button.interactable);
            Assert.IsTrue(app.LevelSelect.Nodes[0].Seal.activeSelf);
            Assert.IsFalse(app.LevelSelect.Nodes[1].Seal.activeSelf);
            Assert.IsFalse(app.LevelSelect.Nodes[2].Button.interactable);
        }

        [Test]
        public void Blossoms_AreKeptOnlyOnAClear()
        {
            Boot();
            app.OpenLevel(0);
            var level = app.Levels[0];
            PlayTaps(level.BlossomTaps, () => Run.Sim.Mask != 0, "the first blossom");
            RunUntil(() => Run.State == RunState.Dead, "a death after the first blossom");
            RunUntil(() => Run.Try == 2, "the restart");
            Assert.AreEqual(0, app.Progress.Blossoms(0));
            Assert.AreEqual(0, ReadSave().levels[0].blossomMask);

            ClearLevel(0, level.BlossomTaps);
            Assert.AreEqual(3, app.Progress.Blossoms(0));
            Assert.AreEqual(Progress.AllBlossomsMask, ReadSave().levels[0].blossomMask);
            Assert.AreEqual(3, CountOn(app.Results));
            Click(app.Results.MenuButton);
            Assert.AreEqual(Strings.BlossomTotal(3, 30), app.Menu.BlossomTotal.text);
        }

        [Test]
        public void Trails_UnlockByBlossomTotal_AndOnlyUnlockedOnesCanBeChosen()
        {
            Seed(d => { d.levels[0].cleared = true; d.levels[0].blossomMask = 7; d.levels[1].cleared = true; d.levels[1].blossomMask = 3; });
            Boot();
            Click(app.Menu.TrailsButton);
            Assert.IsTrue(app.Trails.Cards[0].Button.interactable);
            Assert.IsTrue(app.Trails.Cards[1].Button.interactable);
            Assert.IsFalse(app.Trails.Cards[2].Button.interactable);
            Assert.IsTrue(app.Trails.Cards[0].SelectedMark.activeSelf);

            Click(app.Trails.Cards[1].Button);
            Assert.AreEqual(1, app.Save.Data.selectedTrail);
            Assert.AreEqual(1, ReadSave().selectedTrail);
            Assert.IsTrue(app.Trails.Cards[1].SelectedMark.activeSelf);
            Assert.IsFalse(app.Trails.Cards[0].SelectedMark.activeSelf);

            Click(app.Trails.BackButton);
            app.OpenLevel(0);
            Assert.AreEqual(Palette.TrailTint(1), app.Rig.Trail.Tint);
        }

        [Test]
        public void MenuTrail_InksPipsLeapInTheChosenTrail_RedAtTheHead()
        {
            Seed(d => { d.levels[0].cleared = true; d.levels[0].blossomMask = 7; d.levels[1].cleared = true; d.levels[1].blossomMask = 3; });
            Boot();
            Assert.Greater(app.Menu.TrailDots.Length, 0);
            AssertMenuTrail(Palette.TrailTint(0));

            Click(app.Menu.TrailsButton);
            Click(app.Trails.Cards[1].Button);
            Click(app.Trails.BackButton);
            AssertMenuTrail(Palette.TrailTint(1));
        }

        void AssertMenuTrail(Color tint)
        {
            var dots = app.Menu.TrailDots;
            var ages = app.Menu.TrailAges;
            Assert.AreEqual(dots.Length, ages.Length);
            for (int i = 0; i < dots.Length; i++)
                Assert.AreEqual(ViewMath.TrailColour(tint, ages[i]), dots[i].color, "dot " + i);
        }

        static int CountOn(ResultsScreen results)
        {
            int n = 0;
            foreach (var b in results.Blossoms)
                if (b.sprite != null && b.sprite.name == SpriteKeys.Blossom) n++;
            return n;
        }
    }
}
