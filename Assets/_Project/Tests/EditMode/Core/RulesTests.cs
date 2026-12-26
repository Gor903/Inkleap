using Inkleap.Core;
using NUnit.Framework;
using UnityEngine;

namespace Inkleap.Tests.Core
{
    public class SaveRulesTests
    {
        const int Levels = 10;

        [Test]
        public void NullBecomesDefaults()
        {
            var s = SaveRules.Normalise(null, Levels);
            Assert.AreEqual(SaveData.CurrentVersion, s.version);
            Assert.AreEqual(Levels, s.levels.Length);
            Assert.AreEqual(0, new Progress(s).TotalBlossoms);
        }

        [Test]
        public void WrongVersionBecomesDefaults()
        {
            var s = SaveRules.Normalise(new SaveData { version = 99, adsRemoved = true }, Levels);
            Assert.IsFalse(s.adsRemoved);
        }

        [Test]
        public void CorruptJsonFallsBackToDefaults()
        {
            var s = SaveRules.FromJson("{not json", Levels, JsonUtility.FromJson<SaveData>);
            Assert.AreEqual(Levels, s.levels.Length);
            Assert.AreEqual(0, new Progress(s).TotalBlossoms);
        }

        [Test]
        public void RoundTripKeepsEverything()
        {
            var s = SaveRules.Normalise(null, Levels);
            var p = new Progress(s);
            p.RecordClear(0, 100, 0b101, assisted: true);
            s.adsRemoved = true;
            s.calibrationMs = -40;
            var back = SaveRules.FromJson(JsonUtility.ToJson(s), Levels, JsonUtility.FromJson<SaveData>);
            Assert.AreEqual(2, new Progress(back).Blossoms(0));
            Assert.IsTrue(back.levels[0].assisted);
            Assert.IsTrue(back.adsRemoved);
            Assert.AreEqual(-40, back.calibrationMs);
        }

        [Test]
        public void OutOfRangeValuesAreClamped()
        {
            var s = SaveRules.Normalise(new SaveData
            {
                version = SaveData.CurrentVersion,
                levels = new[] { new LevelProgress { bestPercent = 400, blossomMask = 0xFF, tries = -3 } },
                calibrationMs = 9000,
                musicVolume = 5f,
                sfxVolume = -1f,
                selectedTrail = 4,
            }, Levels);
            Assert.AreEqual(Levels, s.levels.Length);
            Assert.AreEqual(100, s.levels[0].bestPercent);
            Assert.AreEqual(0b111, s.levels[0].blossomMask);
            Assert.AreEqual(0, s.levels[0].tries);
            Assert.AreEqual(SaveRules.MaxCalibrationMs, s.calibrationMs);
            Assert.AreEqual(1f, s.musicVolume);
            Assert.AreEqual(0f, s.sfxVolume);
            Assert.AreEqual(0, s.selectedTrail, "a trail not yet unlocked falls back to the first");
        }

        [Test]
        public void ExtraLevelEntriesAreDropped()
        {
            var s = SaveRules.Normalise(new SaveData { version = SaveData.CurrentVersion, levels = new LevelProgress[20] }, Levels);
            Assert.AreEqual(Levels, s.levels.Length);
            Assert.IsNotNull(s.levels[19 - 10]);
        }
    }

    public class ProgressTests
    {
        static Progress Fresh() => new Progress(SaveRules.Normalise(null, 10));

        [Test]
        public void OnlyLevelOneStartsUnlocked()
        {
            var p = Fresh();
            Assert.IsTrue(p.IsUnlocked(0));
            Assert.IsFalse(p.IsUnlocked(1));
        }

        [Test]
        public void ClearingUnlocksTheNextAndAssistedStillUnlocks()
        {
            var p = Fresh();
            p.RecordClear(0, 100, 0, assisted: true);
            Assert.IsTrue(p.IsUnlocked(1));
            Assert.IsFalse(p.IsUnlocked(2));
        }

        [Test]
        public void BestPercentOnlyGoesUp()
        {
            var p = Fresh();
            p.RecordTry(0, 40);
            p.RecordTry(0, 25);
            Assert.AreEqual(40, p.BestPercent(0));
            Assert.AreEqual(2, p.Tries(0));
        }

        [Test]
        public void BlossomsAreSavedOnClearOnlyAndAccumulate()
        {
            var p = Fresh();
            p.RecordTry(0, 90);
            Assert.AreEqual(0, p.Blossoms(0));
            p.RecordClear(0, 100, 0b001, assisted: false);
            p.RecordClear(0, 100, 0b110, assisted: false);
            Assert.AreEqual(3, p.Blossoms(0));
            Assert.AreEqual(3, p.TotalBlossoms);
        }

        [Test]
        public void AssistedFlagClearsOnceCleanClearHappens()
        {
            var p = Fresh();
            p.RecordClear(0, 100, 0, assisted: true);
            Assert.IsTrue(p.IsAssisted(0));
            p.RecordClear(0, 100, 0, assisted: false);
            Assert.IsFalse(p.IsAssisted(0));
        }

        [Test]
        public void TotalBlossomsSumsAllLevels()
        {
            var p = Fresh();
            p.RecordClear(0, 100, 0b111, false);
            p.RecordClear(1, 100, 0b011, false);
            Assert.AreEqual(5, p.TotalBlossoms);
        }

        [Test]
        public void OutOfRangeLevelIsLocked()
        {
            var p = Fresh();
            Assert.IsFalse(p.IsUnlocked(-1));
            Assert.IsFalse(p.IsUnlocked(10));
        }
    }

    public class TrailTests
    {
        [Test]
        public void SixTrailsUnlockAtThePlannedBlossomCounts()
        {
            var t = TrailCatalog.All;
            Assert.AreEqual(6, t.Count);
            int[] want = { 0, 5, 10, 15, 20, 30 };
            for (int i = 0; i < want.Length; i++) Assert.AreEqual(want[i], t[i].RequiredBlossoms, t[i].Name);
        }

        [TestCase(0, 1)]
        [TestCase(4, 1)]
        [TestCase(5, 2)]
        [TestCase(14, 3)]
        [TestCase(29, 5)]
        [TestCase(30, 6)]
        public void UnlockedCountFollowsTotalBlossoms(int blossoms, int unlocked)
        {
            Assert.AreEqual(unlocked, TrailCatalog.UnlockedCount(blossoms));
        }

        [Test]
        public void TrailNeverChangesHitbox()
        {
            // The simulation takes no trail input at all, so every id must give the identical run.
            var level = TestLevels.Load(1);
            var world = new World(level, PhysicsConfig.Reference());
            var baseline = Simulation.Run(world, level.PlayTaps);
            foreach (var trail in TrailCatalog.All)
            {
                var run = Simulation.Run(new World(level, PhysicsConfig.Reference()), level.PlayTaps);
                Assert.AreEqual(baseline.Alive, run.Alive, trail.Id);
                Assert.AreEqual(baseline.X, run.X, trail.Id);
                Assert.AreEqual(baseline.Cause, run.Cause, trail.Id);
                Assert.AreEqual(baseline.Mask, run.Mask, trail.Id);
                Assert.AreEqual(baseline.Steps, run.Steps, trail.Id);
            }
            Assert.AreEqual(6, TrailCatalog.All.Count);
        }
    }

    public class AdPacingTests
    {
        static InterstitialPacing Make() => new InterstitialPacing(AdPacingConfig.Reference());

        [Test]
        public void ReferenceValuesMatchThePlan()
        {
            var c = AdPacingConfig.Reference();
            Assert.AreEqual(300, c.FirstAdAfterSeconds);
            Assert.AreEqual(180, c.MinSecondsBetween);
        }

        [Test]
        public void NeverInTheFirstFiveMinutes()
        {
            var p = Make();
            Assert.IsFalse(p.ShouldShow(AdMoment.ResultsClosed, 299.9, false));
            Assert.IsTrue(p.ShouldShow(AdMoment.ResultsClosed, 300, false));
        }

        [Test]
        public void AtMostOnePerThreeMinutes()
        {
            var p = Make();
            p.NoteInterstitialShown(400);
            Assert.IsFalse(p.ShouldShow(AdMoment.LeftLevelToMenu, 579.9, false));
            Assert.IsTrue(p.ShouldShow(AdMoment.LeftLevelToMenu, 580, false));
        }

        [Test]
        public void RewardedAdCountsAsAnAdWatched()
        {
            var p = Make();
            p.NoteRewardedShown(500);
            Assert.IsFalse(p.ShouldShow(AdMoment.ResultsClosed, 600, false));
            Assert.IsTrue(p.ShouldShow(AdMoment.ResultsClosed, 680, false));
        }

        [Test]
        public void NeverAfterADeathRestart()
        {
            Assert.IsFalse(Make().ShouldShow(AdMoment.DeathRestart, 10000, false));
        }

        [Test]
        public void NeverWithRemoveAds()
        {
            Assert.IsFalse(Make().ShouldShow(AdMoment.ResultsClosed, 10000, true));
        }
    }

    public class BannerTests
    {
        [TestCase(ScreenId.Menu, true)]
        [TestCase(ScreenId.LevelSelect, true)]
        [TestCase(ScreenId.Game, false)]
        [TestCase(ScreenId.Pause, false)]
        [TestCase(ScreenId.Results, false)]
        [TestCase(ScreenId.ContinueOffer, false)]
        [TestCase(ScreenId.Trails, false)]
        [TestCase(ScreenId.Settings, false)]
        public void OnlyMenuAndLevelSelectShowTheBanner(ScreenId screen, bool shown)
        {
            Assert.AreEqual(shown, BannerRules.ShouldShow(screen, false));
        }

        [Test]
        public void RemoveAdsHidesTheBanner()
        {
            Assert.IsFalse(BannerRules.ShouldShow(ScreenId.Menu, true));
        }
    }

    public class ContinueTests
    {
        static RunSession Make() => new RunSession(RunRules.Reference());

        [Test]
        public void DeathAtBeat30Point4ResumesAtBeat24()
        {
            var s = Make();
            Assert.AreEqual(24, s.ResumeBeat(30.4));
            Assert.IsTrue(s.CanContinue(30.4));
        }

        [TestCase(0.0, 0)]
        [TestCase(3.9, 0)]
        [TestCase(4.0, 0)]
        [TestCase(7.9, 0)]
        [TestCase(8.0, 4)]
        [TestCase(8.1, 4)]
        public void ResumeBeatIsOneBarBackClampedAtZero(double death, double resume)
        {
            Assert.AreEqual(resume, Make().ResumeBeat(death));
        }

        [Test]
        public void NotOfferedWhenResumeWouldBeTheStart()
        {
            Assert.IsFalse(Make().CanContinue(6));
        }

        [Test]
        public void OncePerTryAndMarksAssisted()
        {
            var s = Make();
            Assert.IsFalse(s.Assisted);
            Assert.AreEqual(24, s.UseContinue(30.4));
            Assert.IsTrue(s.Assisted);
            Assert.IsFalse(s.CanContinue(40));
        }

        [Test]
        public void NewTryResetsContinueAndAssistedAndCountsUp()
        {
            var s = Make();
            Assert.AreEqual(1, s.Try);
            s.UseContinue(30.4);
            s.NextTry();
            Assert.AreEqual(2, s.Try);
            Assert.IsTrue(s.CanContinue(30.4));
            Assert.IsFalse(s.Assisted);
        }

        [TestCase(0.0, 80.0, 0)]
        [TestCase(39.9, 80.0, 49)]
        [TestCase(40.0, 80.0, 50)]
        [TestCase(79.99, 80.0, 99)]
        [TestCase(80.0, 80.0, 100)]
        [TestCase(95.0, 80.0, 100)]
        [TestCase(-3.0, 80.0, 0)]
        public void ProgressPercentFloors(double x, double length, int percent)
        {
            Assert.AreEqual(percent, RunSession.Percent(x, length));
        }
    }

    public class StringsTests
    {
        [Test]
        public void PlayerFacingStringsAreNotEmpty()
        {
            Assert.IsNotEmpty(Strings.Continue);
            Assert.IsNotEmpty(Strings.Clear);
            Assert.AreEqual("try 3", Strings.Try(3));
        }
    }
}
