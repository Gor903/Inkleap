using Inkleap.Core;
using Inkleap.Editor;
using Inkleap.Game;
using NUnit.Framework;
using UnityEditor;

namespace Inkleap.Tests.Game
{
    public class GameConfigTests
    {
        const double Tolerance = 1e-9;

        GameConfig Config()
        {
            GameConfigBuilder.EnsureAsset();
            return AssetDatabase.LoadAssetAtPath<GameConfig>(GameConfigBuilder.ConfigPath);
        }

        [Test]
        public void Asset_ExistsAtTheKnownPath()
        {
            Assert.IsNotNull(Config());
        }

        [Test]
        public void EnsureAsset_Twice_KeepsTheSameGuid()
        {
            Config();
            string first = AssetDatabase.AssetPathToGUID(GameConfigBuilder.ConfigPath, AssetPathToGUIDOptions.OnlyExistingAssets);
            Config();
            string second = AssetDatabase.AssetPathToGUID(GameConfigBuilder.ConfigPath, AssetPathToGUIDOptions.OnlyExistingAssets);
            Assert.IsNotEmpty(first);
            Assert.AreEqual(first, second);
        }

        [Test]
        public void Physics_IsTheReferencePhysics()
        {
            PhysicsConfig reference = PhysicsConfig.Reference();
            PhysicsConfig physics = Config().physics;
            Assert.AreEqual(reference.Gravity, physics.Gravity, Tolerance);
            Assert.AreEqual(reference.JumpVelocity, physics.JumpVelocity, Tolerance);
            Assert.AreEqual(reference.LotusVelocity, physics.LotusVelocity, Tolerance);
            Assert.AreEqual(reference.WindGravity, physics.WindGravity, Tolerance);
            Assert.AreEqual(reference.Step, physics.Step, Tolerance);
            Assert.AreEqual(reference.FallDepth, physics.FallDepth, Tolerance);
        }

        [Test]
        public void AdPacing_Is300SecondsThen180()
        {
            Assert.AreEqual(300, Config().adPacing.FirstAdAfterSeconds, Tolerance);
            Assert.AreEqual(180, Config().adPacing.MinSecondsBetween, Tolerance);
        }

        [Test]
        public void RunTiming_MatchesThePlan()
        {
            RunTiming t = Config().timing;
            Assert.AreEqual(0.8f, t.restartSeconds, 1e-6f);
            Assert.AreEqual(0.3f, t.fadeSeconds, 1e-6f);
            Assert.AreEqual(0.1f, t.leadSeconds, 1e-6f);
            Assert.AreEqual(0.15f, t.offerDelaySeconds, 1e-6f);
            Assert.AreEqual(0.03, Config().songClock.ResyncSeconds, Tolerance);
            Assert.AreEqual(0.25, Config().songClock.StallSeconds, Tolerance);
        }

        [Test]
        public void RunRules_AreTheCoreReference()
        {
            Assert.AreEqual(RunRules.Reference().BeatsPerBar, Config().run.BeatsPerBar);
            Assert.AreEqual(RunRules.Reference().ContinueBarsBack, Config().run.ContinueBarsBack);
        }

        [Test]
        public void ViewTuning_MatchesThePlan()
        {
            ViewTuning v = Config().view;
            Assert.AreEqual(13f, v.viewBeats, 1e-6f);
            Assert.AreEqual(3.5f, v.pipBeats, 1e-6f);
            Assert.AreEqual(0.74f, v.groundFraction, 1e-6f);
            Assert.AreEqual(2.5f, v.liftLow, 1e-6f);
            Assert.AreEqual(6f, v.liftHigh, 1e-6f);
            CollectionAssert.AreEqual(new[] { 0.15f, 0.35f, 0.55f }, v.parallax);
            Assert.AreEqual(0.75f, v.squash, 1e-6f);
            Assert.AreEqual(1.25f, v.stretch, 1e-6f);
            Assert.AreEqual(0.12f, v.squashSeconds, 1e-6f);
            Assert.AreEqual(0.04f, v.bob, 1e-6f);
            Assert.AreEqual(3.2f, v.blinkSeconds, 1e-6f);
            Assert.AreEqual(5, v.flickCount);
            Assert.AreEqual(22, v.burstCount);
            Assert.AreEqual(0.15f, v.shakeSeconds, 1e-6f);
            Assert.AreEqual(0.25f, v.shakeAmount, 1e-6f);
            Assert.AreEqual(19, v.trailLength);
            Assert.AreEqual(1f / 32, v.trailSpacing, 1e-6f);
            Assert.AreEqual(0.5f, v.plankSeconds, 1e-6f);
            Assert.AreEqual(0.8f, v.plankFall, 1e-6f);
            Assert.AreEqual(2.6f, v.stampHeight, 1e-6f);
            Assert.AreEqual(1.0f, v.stampLow, 1e-6f);
            Assert.AreEqual(0.35f, v.stampDown, 1e-6f);
            Assert.AreEqual(0.6f, v.stampUp, 1e-6f);
        }

        [Test]
        public void TrailUnlocks_FollowTheTrailCatalog()
        {
            int[] unlocks = Config().trailUnlocks;
            Assert.AreEqual(TrailCatalog.All.Count, unlocks.Length);
            for (int i = 0; i < unlocks.Length; i++)
                Assert.AreEqual(TrailCatalog.All[i].RequiredBlossoms, unlocks[i], "trail " + i);
        }

        [Test]
        public void Calibration_Is150EitherSideInStepsOf5()
        {
            CalibrationRange c = Config().calibration;
            Assert.AreEqual(-150, c.minMs);
            Assert.AreEqual(150, c.maxMs);
            Assert.AreEqual(5, c.stepMs);
            Assert.AreEqual(SaveRules.MaxCalibrationMs, c.maxMs);
        }
    }
}
