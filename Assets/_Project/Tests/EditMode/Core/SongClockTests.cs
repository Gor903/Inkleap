using Inkleap.Core;
using NUnit.Framework;

namespace Inkleap.Tests.Core
{
    public class SongClockTests
    {
        const double Frame = 1.0 / 60;
        const double DspChunk = 1024.0 / 48000;

        static SongClock Started(double lead = 2.0) => SongClock.Begin(SongClockConfig.Reference(), 100.0, 50.0, lead);

        // dsp value a healthy audio thread would report at a real time: quantised to whole chunks.
        static double Dsp(double realtime) => 50.0 + System.Math.Floor((realtime - 100.0) / DspChunk) * DspChunk;

        [Test]
        public void ReferenceValuesMatchTheDecision()
        {
            var c = SongClockConfig.Reference();
            Assert.AreEqual(0.03, c.ResyncSeconds);
            Assert.AreEqual(0.25, c.StallSeconds);
        }

        [Test]
        public void IsNegativeBeforeTheSongStarts()
        {
            var clock = Started(2.0);
            clock.Tick(100.5, Dsp(100.5));
            Assert.AreEqual(-1.5, clock.Now, 0.05);
            Assert.Less(clock.Now, 0);
        }

        [Test]
        public void NeverGoesBackwardsAndTracksRealtime()
        {
            var clock = Started(0);
            double prev = double.NegativeInfinity;
            for (int i = 1; i <= 600; i++)
            {
                double rt = 100.0 + i * Frame;
                clock.Tick(rt, Dsp(rt));
                Assert.GreaterOrEqual(clock.Now, prev);
                prev = clock.Now;
            }
            Assert.AreEqual(10.0, clock.Now, 0.03);
            Assert.IsFalse(clock.RealtimeOnly);
        }

        [Test]
        public void SmallDspJitterDoesNotMoveTheClock()
        {
            var clock = Started(0);
            clock.Tick(101.0, 51.0 + 0.02);
            Assert.AreEqual(1.0, clock.Now, 1e-9);
        }

        [Test]
        public void LargeDspDriftResyncsForward()
        {
            var clock = Started(0);
            clock.Tick(101.0, 51.0 + 0.1);
            Assert.AreEqual(1.1, clock.Now, 1e-9);
        }

        [Test]
        public void LargeBackwardDriftHoldsTheClockThenFollows()
        {
            var clock = Started(0);
            clock.Tick(101.0, 51.0);
            clock.Tick(101.1, 50.99);
            Assert.AreEqual(1.0, clock.Now, 1e-9, "held, not rewound");
            clock.Tick(101.2, 51.1);
            Assert.Greater(clock.Now, 1.0);
        }

        [Test]
        public void MapsAnInputTimestampBetweenTicksToSongSeconds()
        {
            var clock = Started(0);
            clock.Tick(101.0, Dsp(101.0));
            clock.Tick(101.0 + Frame, Dsp(101.0 + Frame));
            double tap = clock.ToSongSeconds(101.0 + Frame / 2);
            Assert.AreEqual(1.0 + Frame / 2, tap, 0.03);
            Assert.Less(tap, clock.Now);
        }

        [Test]
        public void FrozenDspFallsBackToRealtimeOnlyAfterTheStallThreshold()
        {
            var clock = Started(0);
            clock.Tick(100.0, 50.0);
            clock.Tick(100.2, 50.0);
            Assert.IsFalse(clock.RealtimeOnly);
            clock.Tick(100.3, 50.0);
            Assert.IsTrue(clock.RealtimeOnly);
            clock.Tick(105.0, 50.0);
            Assert.AreEqual(5.0, clock.Now, 1e-9, "keeps running on the realtime clock");
        }

        [Test]
        public void FrozenDspEarlyOnDoesNotFreezeTheClock()
        {
            var clock = Started(0);
            clock.Tick(100.0, 50.0);
            clock.Tick(100.1, 50.0);
            Assert.AreEqual(0.1, clock.Now, 1e-9);
        }

        [Test]
        public void ResumesDspTrackingWhenItAdvancesAgain()
        {
            var clock = Started(0);
            clock.Tick(100.0, 50.0);
            clock.Tick(100.5, 50.0);
            Assert.IsTrue(clock.RealtimeOnly);
            clock.Tick(101.0, 51.0);
            Assert.IsFalse(clock.RealtimeOnly);
        }

        [Test]
        public void CalibrationOffsetShiftsGameSeconds()
        {
            var clock = Started(0);
            clock.Tick(102.0, Dsp(102.0));
            Assert.AreEqual(clock.Now, clock.GameSeconds(0), 1e-9);
            Assert.AreEqual(clock.Now - 0.1, clock.GameSeconds(100), 1e-9);
            Assert.AreEqual(clock.Now + 0.05, clock.GameSeconds(-50), 1e-9);
            Assert.AreEqual(clock.ToSongSeconds(101.5) - 0.1, clock.GameSeconds(101.5, 100), 1e-9);
        }

        [Test]
        public void RestartBehavesLikeAFreshBegin()
        {
            var reused = Started(0);
            for (int i = 1; i <= 30; i++) reused.Tick(100.0 + i * Frame, Dsp(100.0 + i * Frame) + 0.2);
            reused.Restart(103.0, 70.0, 0.5);
            var fresh = SongClock.Begin(SongClockConfig.Reference(), 103.0, 70.0, 0.5);
            reused.Tick(103.6, 70.6);
            fresh.Tick(103.6, 70.6);
            Assert.AreEqual(fresh.Now, reused.Now, 1e-12);
            Assert.AreEqual(fresh.ToSongSeconds(104.0), reused.ToSongSeconds(104.0), 1e-12);
            Assert.AreEqual(fresh.RealtimeOnly, reused.RealtimeOnly);
        }
    }
}
