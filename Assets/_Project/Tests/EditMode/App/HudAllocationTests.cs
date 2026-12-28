using Inkleap.Core;
using Inkleap.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Inkleap.Tests.App
{
    public class HudAllocationTests : AppFixture
    {
        const double WarmUpSeconds = 1.0;
        const int MeasuredFrames = 600;

        [Test]
        public void Refresh_WhileRunning_AllocatesNothing_AsThePercentClimbs()
        {
            Boot();
            Assert.IsTrue(app.OpenLevel(0));
            double[] taps = app.Levels[0].PlayTaps;
            int next = 0;
            int startPercent = -1;

            void StepFrame(bool measure)
            {
                clock.Advance(AppFixture.Frame);
                while (next < taps.Length && Run.RealtimeAtBeat(taps[next]) <= clock.RealtimeNow)
                    app.Rig.Input.Inject(Run.RealtimeAtBeat(taps[next++]), Vector2.zero);
                app.Rig.Tick(clock.DspNow, clock.RealtimeNow, (float)AppFixture.Frame);
                if (measure) Assert.That(() => app.Refresh(), Is.Not.AllocatingGCMemory());
                else app.Refresh();
            }

            for (double t = 0; t < WarmUpSeconds; t += AppFixture.Frame) StepFrame(false);
            startPercent = int.Parse(app.Hud.PercentLabel.text.TrimEnd('%'));
            for (int f = 0; f < MeasuredFrames; f++) StepFrame(true);

            Assert.AreEqual(RunState.Running, Run.State, "the run must still be going, or the HUD stopped changing");
            Assert.Greater(int.Parse(app.Hud.PercentLabel.text.TrimEnd('%')), startPercent, "the percent must change while measured");
        }
    }
}
