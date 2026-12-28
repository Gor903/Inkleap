using Inkleap.Core;
using NUnit.Framework;

namespace Inkleap.Tests.Core
{
    public class UiTextTests
    {
        [Test]
        public void PlayLabel_NamesTheLevel_AndItsBestOnlyOnceThereIsOne()
        {
            Assert.AreEqual("Level 4 · Lotus Pond · best 62%", Strings.PlayLabel(4, "Lotus Pond", 62));
            Assert.AreEqual("Level 1 · First Stroke", Strings.PlayLabel(1, "First Stroke", 0));
        }

        [Test]
        public void ResultLine_CountsTriesInTheSingularForOne()
        {
            Assert.AreEqual("100% · 3 tries", Strings.ResultLine(100, 3));
            Assert.AreEqual("100% · 1 try", Strings.ResultLine(100, 1));
        }

        [Test]
        public void CalibrationValue_IsSigned()
        {
            Assert.AreEqual("+15 ms", Strings.CalibrationValue(15));
            Assert.AreEqual("0 ms", Strings.CalibrationValue(0));
            Assert.AreEqual("-150 ms", Strings.CalibrationValue(-150));
        }

        [Test]
        public void PercentAndTry_ReturnTheSameStringEachTime_SoTheHudNeverAllocates()
        {
            for (int p = 0; p <= 100; p++)
            {
                Assert.AreEqual(p + "%", Strings.Percent(p));
                Assert.AreSame(Strings.Percent(p), Strings.Percent(p));
            }
            Assert.AreEqual("try 7", Strings.Try(7));
            Assert.AreSame(Strings.Try(7), Strings.Try(7));
            Assert.AreSame(Strings.Try(Strings.CachedTries), Strings.Try(Strings.CachedTries));
        }

        [Test]
        public void PercentAndTry_OutsideTheCache_AreStillRight()
        {
            Assert.AreEqual("101%", Strings.Percent(101));
            Assert.AreEqual("-1%", Strings.Percent(-1));
            Assert.AreEqual("try " + (Strings.CachedTries + 1), Strings.Try(Strings.CachedTries + 1));
        }

        [Test]
        public void SmallLabels()
        {
            Assert.AreEqual("blossoms 7/30", Strings.BlossomsLabel(7, 30));
            Assert.AreEqual("100 bpm", Strings.Bpm(100.0));
            Assert.AreEqual("17%", Strings.Percent(17));
            Assert.AreEqual("5 blossoms", Strings.NeedsBlossoms(5));
            Assert.AreEqual("Level 4 · lotus pads", Strings.LevelCaption(4, "lotus pads"));
        }

        [Test]
        public void NodeStatus_FollowsTheLevelSelectMockup()
        {
            Assert.AreEqual("locked", Strings.NodeStatus(false, false, false, 0, 116));
            Assert.AreEqual("100 bpm", Strings.NodeStatus(true, true, false, 100, 100));
            Assert.AreEqual("100 bpm · assisted", Strings.NodeStatus(true, true, true, 100, 100));
            Assert.AreEqual("best 62%", Strings.NodeStatus(true, false, false, 62, 112));
            Assert.AreEqual("104 bpm", Strings.NodeStatus(true, false, false, 0, 104));
        }

        [TestCase(ScreenId.LevelSelect, ScreenId.Menu)]
        [TestCase(ScreenId.Trails, ScreenId.Menu)]
        [TestCase(ScreenId.Settings, ScreenId.Menu)]
        [TestCase(ScreenId.Game, ScreenId.Pause)]
        [TestCase(ScreenId.ContinueOffer, ScreenId.Pause)]
        [TestCase(ScreenId.Pause, ScreenId.Game)]
        [TestCase(ScreenId.Results, ScreenId.LevelSelect)]
        [TestCase(ScreenId.Menu, ScreenId.Menu)]
        public void Back_GoesOneScreenUp(ScreenId from, ScreenId to)
        {
            Assert.AreEqual(to, ScreenNav.BackFrom(from));
        }
    }
}
