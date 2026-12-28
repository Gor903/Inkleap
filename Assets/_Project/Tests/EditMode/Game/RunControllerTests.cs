using System;
using Inkleap.Core;
using Inkleap.Game;
using Inkleap.Tests.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace Inkleap.Tests.Game
{
    public sealed class FakeAudioClock : IAudioClock
    {
        public double RealtimeNow { get; set; } = 100.0;
        public double DspNow { get; set; } = 40.0;

        public void Advance(double seconds)
        {
            RealtimeNow += seconds;
            DspNow += seconds;
        }
    }

    // Time passes between two reads of the DSP clock, as it does on a phone between the music's read and the run's.
    public sealed class DriftingDspClock : IAudioClock
    {
        readonly double _driftPerRead;
        double _dsp;

        public DriftingDspClock(double realtime, double dsp, double driftPerRead)
        {
            RealtimeNow = realtime;
            _dsp = dsp;
            _driftPerRead = driftPerRead;
        }

        public double RealtimeNow { get; set; }

        public double DspNow
        {
            get
            {
                double now = _dsp;
                _dsp += _driftPerRead;
                return now;
            }
        }

        public double DspBase => _dsp;
    }

    public class RunControllerTests : InputTestFixture
    {
        const double Frame = 1.0 / 60;
        const double MaxSeconds = 120.0;

        GameObject host;
        TapInput input;
        GameConfig config;
        FakeAudioClock clock;
        RunController run;
        LevelData level;
        int tries, leaps, lands, deaths, clears;

        public override void Setup()
        {
            base.Setup();
            host = new GameObject("TapInput");
            input = host.AddComponent<TapInput>();
            config = ScriptableObject.CreateInstance<GameConfig>();
            clock = new FakeAudioClock();
            run = new RunController(config, input, clock);
            run.TryStarted += () => tries++;
            run.Leapt += () => leaps++;
            run.Landed += () => lands++;
            run.Died += () => deaths++;
            run.Cleared += () => clears++;
            tries = leaps = lands = deaths = clears = 0;
            level = TestLevels.Load(1);
        }

        public override void TearDown()
        {
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(config);
            base.TearDown();
        }

        void Step(double seconds = Frame)
        {
            clock.Advance(seconds);
            run.Tick(clock.DspNow, clock.RealtimeNow);
        }

        void RunFor(double seconds)
        {
            for (double t = 0; t < seconds - 1e-9; t += Frame) Step();
        }

        void RunUntil(Func<bool> done)
        {
            for (double t = 0; t < MaxSeconds && !done(); t += Frame) Step();
            Assert.IsTrue(done(), "condition not reached within the time limit");
        }

        // Feeds each tap at its exact time, the way the input system stamps a press between frames.
        void PlayWithTaps(double[] taps, Func<bool> done)
        {
            int next = 0;
            for (double t = 0; t < MaxSeconds && !done(); t += Frame)
            {
                clock.Advance(Frame);
                while (next < taps.Length && run.RealtimeAtBeat(taps[next]) <= clock.RealtimeNow)
                    input.Inject(run.RealtimeAtBeat(taps[next++]), Vector2.zero);
                run.Tick(clock.DspNow, clock.RealtimeNow);
            }
            Assert.IsTrue(done(), "condition not reached within the time limit");
        }

        [Test]
        public void Begin_CountsDownForTheLeadThenRuns()
        {
            run.Begin(level, null, 0);
            Assert.AreEqual(RunState.Countdown, run.State);
            Assert.AreEqual(1, run.Try);
            Assert.AreEqual(1, tries);
            Step(config.timing.leadSeconds / 2);
            Assert.AreEqual(RunState.Countdown, run.State);
            Step(config.timing.leadSeconds);
            Assert.AreEqual(RunState.Running, run.State);
        }

        [Test]
        public void Begin_CountsOnFromPriorTries()
        {
            run.Begin(level, null, 4);
            Assert.AreEqual(5, run.Try);
        }

        [Test]
        public void SongBeat_FollowsTheTempoFromTheEndOfTheLead()
        {
            run.Begin(level, null, 0);
            Step(config.timing.leadSeconds);
            RunFor(3.0);
            Assert.AreEqual(3.0 * level.Bpm / 60.0, run.SongBeat, 0.05);
            Assert.AreEqual(run.SongBeat, run.RenderX, config.physics.Step + 1e-6);
        }

        [Test]
        public void RenderX_IsTheSongBeat_WhileRunning_NotAStepBehind()
        {
            run.Begin(level, null, 0);
            Step(config.timing.leadSeconds);
            for (int f = 0; f < 120; f++)
            {
                Step();
                Assert.AreEqual(RunState.Running, run.State);
                Assert.AreEqual(run.SongBeat, run.RenderX, 1e-9);
            }
        }

        [Test]
        public void RenderX_StopsAtTheDeath()
        {
            run.Begin(level, null, 0);
            RunUntil(() => run.State == RunState.Dead);
            Assert.AreEqual(run.Sim.X, run.RenderX, 1e-9);
            RunFor(0.1);
            Assert.AreEqual(run.Sim.X, run.RenderX, 1e-9);
        }

        [Test]
        public void SongClock_IsAnchoredOnTheMusicsScheduledStart_NotASecondClockRead()
        {
            const double Drift = 0.1;
            const double SongSeconds = 2.0;
            var drifting = new DriftingDspClock(100.0, 40.0, Drift);
            var musicHost = new GameObject("Music", typeof(AudioSource));
            var music = musicHost.AddComponent<MusicPlayer>();
            music.Clock = drifting;
            var clip = AudioClip.Create("song", 44100 * 20, 1, 44100, false);
            try
            {
                var withMusic = new RunController(config, input, drifting, music);
                double dspBefore = drifting.DspBase;
                withMusic.Begin(level, clip, 0);
                // The music read the clock first, so its song second 0 is that read plus the lead.
                double songZeroDsp = dspBefore + config.timing.leadSeconds;
                double rt = drifting.RealtimeNow + config.timing.leadSeconds + SongSeconds;
                withMusic.Tick(songZeroDsp + SongSeconds, rt);
                Assert.AreEqual(level.Tempo.Beat(SongSeconds), withMusic.SongBeat, 1e-6);
            }
            finally
            {
                Object.DestroyImmediate(clip);
                Object.DestroyImmediate(musicHost);
            }
        }

        [Test]
        public void CalibrationPlus100_HearsTheSongLater_AndCalibratedTapsStillClear()
        {
            run.CalibrationMs = 100;
            run.Begin(level, null, 0);
            Step(config.timing.leadSeconds);
            RunFor(3.0);
            Assert.AreEqual((3.0 - 0.1) * level.Bpm / 60.0, run.SongBeat, 0.05);

            run.Restart();
            PlayWithTaps(level.PlayTaps, () => run.State == RunState.Cleared);
            Assert.AreEqual(0, deaths);
            Assert.AreEqual(level.PlayTaps.Length, leaps);
        }

        [Test]
        public void CalibrationPlus100_ATapOnTheUncalibratedBeat_LandsATenthOfASecondEarly()
        {
            run.CalibrationMs = 100;
            run.Begin(level, null, 0);
            double beat = level.PlayTaps[0];
            double calibrated = run.RealtimeAtBeat(beat);
            run.CalibrationMs = 0;
            double raw = run.RealtimeAtBeat(beat);
            Assert.AreEqual(0.1, calibrated - raw, 1e-9, "a +100 ms player's press for this beat arrives 100 ms later");
        }

        [Test]
        public void NoTaps_DiesAtTheFirstThorn_ThenRestartsAfterTheDelay()
        {
            run.Begin(level, null, 0);
            RunUntil(() => run.State == RunState.Dead);
            Assert.AreEqual(1, deaths);
            Assert.AreEqual(DeathCause.Thorn, run.Sim.Cause);
            Assert.That(run.DeathBeat, Is.InRange(11.0, 12.5));
            Assert.IsTrue(run.HasDeath);
            Assert.AreEqual(run.Sim.X, run.LastDeathX, 1e-9);
            double deathX = run.LastDeathX;

            RunFor(config.timing.restartSeconds - 0.05);
            Assert.AreEqual(RunState.Dead, run.State);
            Assert.AreEqual(1, run.Try);

            RunFor(0.1);
            Assert.AreEqual(2, run.Try);
            Assert.AreEqual(2, tries);
            RunFor(config.timing.leadSeconds + 0.05);
            Assert.AreEqual(RunState.Running, run.State);
            Assert.Less(run.Sim.X, 1.0);
            Assert.AreEqual(deathX, run.LastDeathX, 1e-9);
        }

        [Test]
        public void PlayTaps_ClearTheLevel()
        {
            run.Begin(level, null, 0);
            PlayWithTaps(level.PlayTaps, () => run.State == RunState.Cleared);
            Assert.AreEqual(1, clears);
            Assert.AreEqual(0, deaths);
            Assert.AreEqual(level.PlayTaps.Length, leaps);
            Assert.GreaterOrEqual(lands, level.PlayTaps.Length);
            Assert.AreEqual(1, run.Try);
        }

        [Test]
        public void Pause_FreezesTheRun_AndResumeCarriesOnFromTheSameBeat()
        {
            run.Begin(level, null, 0);
            RunFor(3.0);
            run.Pause();
            Assert.AreEqual(RunState.Paused, run.State);
            double x = run.Sim.X;
            RunFor(5.0);
            Assert.AreEqual(x, run.Sim.X, 1e-9);
            run.Resume();
            Assert.AreEqual(RunState.Countdown, run.State);
            RunFor(config.timing.leadSeconds + 0.05);
            Assert.AreEqual(RunState.Running, run.State);
            Assert.That(run.Sim.X, Is.InRange(x, x + 0.25));
        }

        [Test]
        public void PauseWhileDead_HoldsTheRestart()
        {
            run.Begin(level, null, 0);
            RunUntil(() => run.State == RunState.Dead);
            run.Pause();
            RunFor(5.0);
            Assert.AreEqual(RunState.Paused, run.State);
            Assert.AreEqual(1, run.Try);
            run.Resume();
            Assert.AreEqual(RunState.Dead, run.State);
            RunFor(config.timing.restartSeconds + 0.05);
            Assert.AreEqual(2, run.Try);
        }

        [Test]
        public void Continue_IsOfferedAfterTheDelay_AndResumesABarBackOnTheSameTry()
        {
            run.Begin(level, null, 0);
            RunUntil(() => run.State == RunState.Dead);
            Assert.IsFalse(run.ContinueOffered);
            RunFor(config.timing.offerDelaySeconds + 0.02);
            Assert.IsTrue(run.ContinueOffered);
            double resume = run.Session.ResumeBeat(run.DeathBeat);
            Assert.Greater(resume, 0);

            Assert.IsTrue(run.AcceptContinue());
            Assert.AreEqual(RunState.Countdown, run.State);
            Assert.AreEqual(resume, run.Sim.X, 1e-9);
            Assert.AreEqual(1, run.Try);
            Assert.IsTrue(run.Session.Assisted);

            RunUntil(() => run.State == RunState.Dead);
            Assert.AreEqual(2, deaths);
            RunFor(config.timing.offerDelaySeconds + 0.02);
            Assert.IsFalse(run.ContinueOffered);
            Assert.IsFalse(run.AcceptContinue());
        }

        [Test]
        public void Continue_FromThePausedDeath_Works()
        {
            run.Begin(level, null, 0);
            RunUntil(() => run.State == RunState.Dead);
            run.Pause();
            RunFor(2.0);
            Assert.IsTrue(run.AcceptContinue());
            Assert.AreEqual(RunState.Countdown, run.State);
        }

        [Test]
        public void Restart_StartsTheNextTry()
        {
            run.Begin(level, null, 0);
            RunFor(2.0);
            run.Restart();
            Assert.AreEqual(2, run.Try);
            Assert.AreEqual(2, tries);
            Assert.AreEqual(RunState.Countdown, run.State);
            Assert.AreEqual(0, run.Sim.X, 1e-9);
        }

        [Test]
        public void TapsWhilePaused_AreDropped()
        {
            run.Begin(level, null, 0);
            RunFor(2.0);
            run.Pause();
            input.Inject(clock.RealtimeNow, Vector2.zero);
            Step();
            run.Resume();
            RunFor(0.5);
            Assert.AreEqual(0, leaps);
        }

        [Test]
        public void Tick_AllocatesNothingAcrossDeathAndRestart()
        {
            run.Begin(level, null, 0);
            RunUntil(() => run.Try == 2);
            void Ticks()
            {
                for (int i = 0; i < 600; i++) Step(0.02);
            }
            Assert.That(Ticks, Is.Not.AllocatingGCMemory());
            Assert.GreaterOrEqual(deaths, 2);
        }

        [Test]
        public void Stop_GoesIdle_AndLaterTicksAndTapsDoNothing()
        {
            run.Begin(level, null, 0);
            Step(config.timing.leadSeconds);
            RunFor(1.0);
            double x = run.Sim.X;
            run.Stop();
            Assert.AreEqual(RunState.Idle, run.State);
            input.Inject(clock.RealtimeNow, Vector2.zero);
            RunFor(1.0);
            Assert.AreEqual(x, run.Sim.X);
            Assert.AreEqual(0, leaps);
            Assert.IsFalse(input.TryDequeue(out _), "taps while stopped should be dropped");
        }
    }
}
