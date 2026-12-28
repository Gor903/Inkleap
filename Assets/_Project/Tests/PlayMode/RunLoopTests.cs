using System.Collections;
using System.IO;
using Inkleap.Core;
using Inkleap.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Inkleap.Tests.PlayMode
{
    sealed class SteppedClock : IAudioClock
    {
        public double RealtimeNow { get; private set; } = 500.0;
        public double DspNow { get; private set; } = 20.0;

        public void Advance(double seconds)
        {
            RealtimeNow += seconds;
            DspNow += seconds;
        }
    }

    public class RunLoopTests
    {
        const float Frame = 1f / 60f;
        const int FrameLimit = 20000;

        GameConfig config;
        SpriteLibrary sprites;
        Camera camera;
        RunRig rig;
        SteppedClock clock;

        static LevelData Level(int num)
        {
            string path = Path.Combine(Application.dataPath, "_Project", "Levels", $"L{num:00}.json");
            return LevelData.FromDto(JsonUtility.FromJson<LevelDto>(File.ReadAllText(path)));
        }

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            sprites = ScriptableObject.CreateInstance<SpriteLibrary>();
            camera = new GameObject("Camera").AddComponent<Camera>();
            rig = RunRig.Build(config, sprites, camera);
            clock = new SteppedClock();
            rig.Clock = clock;
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(rig.gameObject);
            Object.Destroy(camera.gameObject);
            Object.Destroy(sprites);
            Object.Destroy(config);
        }

        // Injects every tap whose time has come, stamped with its exact time like a real press between frames.
        static int InjectDue(RunRig rig, double[] taps, int next, double now)
        {
            while (next < taps.Length && rig.Controller.RealtimeAtBeat(taps[next]) <= now)
                rig.Input.Inject(rig.Controller.RealtimeAtBeat(taps[next++]), Vector2.zero);
            return next;
        }

        [UnityTest]
        public IEnumerator TickAllocatesNothing()
        {
            var level = Level(1);
            rig.AutoTick = false;
            rig.Begin(level, null, 0);
            yield return null;

            // Long warm-up frames get through a death and a restart before measuring.
            const double WarmFrame = 0.1;
            for (int i = 0; i < 120; i++)
            {
                clock.Advance(WarmFrame);
                rig.Tick(clock.DspNow, clock.RealtimeNow, (float)WarmFrame);
            }
            Assert.GreaterOrEqual(rig.Controller.Try, 2, "warm-up should include a death and restart");

            int next = 0;
            int tryNow = rig.Controller.Try;
            void Ticks()
            {
                for (int i = 0; i < 600; i++)
                {
                    clock.Advance(Frame);
                    if (rig.Controller.Try != tryNow)
                    {
                        tryNow = rig.Controller.Try;
                        next = 0;
                    }
                    while (next < level.PlayTaps.Length && level.PlayTaps[next] < rig.Controller.Sim.Time) next++;
                    next = InjectDue(rig, level.PlayTaps, next, clock.RealtimeNow);
                    rig.Tick(clock.DspNow, clock.RealtimeNow, Frame);
                }
            }
            Assert.That(Ticks, Is.Not.AllocatingGCMemory());
            Assert.Greater(rig.Controller.Sim.X, 10.0, "the measured ticks should reach the first thorn");
        }

        [UnityTest]
        public IEnumerator Level1PlayTapsClearViaFakeClock()
        {
            var level = Level(1);
            bool died = false;
            rig.Controller.Died += () => died = true;
            rig.Begin(level, null, 0);
            int next = 0;
            for (int f = 0; f < FrameLimit && rig.Controller.State != RunState.Cleared; f++)
            {
                clock.Advance(Frame * 2);
                next = InjectDue(rig, level.PlayTaps, next, clock.RealtimeNow);
                yield return null;
            }
            Assert.AreEqual(RunState.Cleared, rig.Controller.State);
            Assert.IsFalse(died);
            Assert.AreEqual(1, rig.Controller.Try);
            Assert.AreEqual(level.PlayTaps.Length, next);
        }

        [UnityTest]
        public IEnumerator DeathRestartsWithinOneSecond()
        {
            var level = Level(1);
            double diedAt = -1;
            rig.Controller.Died += () => diedAt = clock.RealtimeNow;
            rig.Begin(level, null, 0);
            for (int f = 0; f < FrameLimit && diedAt < 0; f++)
            {
                clock.Advance(Frame);
                yield return null;
            }
            Assert.GreaterOrEqual(diedAt, 0, "Pip should die at the first thorn without taps");
            Assert.AreEqual(RunState.Dead, rig.Controller.State);

            for (int f = 0; f < FrameLimit && rig.Controller.State != RunState.Running; f++)
            {
                clock.Advance(Frame);
                yield return null;
            }
            Assert.AreEqual(RunState.Running, rig.Controller.State);
            Assert.AreEqual(2, rig.Controller.Try);
            Assert.Less(clock.RealtimeNow - diedAt, 1.0);
        }
    }
}
