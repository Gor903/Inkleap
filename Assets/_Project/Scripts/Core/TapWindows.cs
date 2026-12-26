using System;
using System.Collections.Generic;

namespace Inkleap.Core
{
    public readonly struct TapWindow
    {
        public readonly double Tap;
        public readonly double Early;
        public readonly double Late;

        public TapWindow(double tap, double early, double late)
        {
            Tap = tap;
            Early = early;
            Late = late;
        }

        public double Centre => Tap + (Late - Early) / 2;
    }

    // Per tap, how far it can move (other taps fixed) and still clear: the port of levels.py windows.
    public static class TapWindows
    {
        const double MsPerMinute = 60000;

        public static TapWindow[] Measure(World world, IReadOnlyList<double> taps, SolverConfig config = null)
        {
            var sc = config ?? SolverConfig.Reference();
            var sim = new Simulation(world);
            var buffer = new double[taps.Count];
            var result = new TapWindow[taps.Count];
            for (int i = 0; i < taps.Count; i++)
            {
                double tp = taps[i];
                double lo = 0.0, hi = 0.0;
                double s = sc.WindowStep;
                while (s < sc.WindowLimit && Clears(sim, taps, i, tp - s, buffer))
                {
                    lo = s;
                    s += sc.WindowStep;
                }
                s = sc.WindowStep;
                while (s < sc.WindowLimit && Clears(sim, taps, i, tp + s, buffer))
                {
                    hi = s;
                    s += sc.WindowStep;
                }
                result[i] = new TapWindow(tp, lo, hi);
            }
            return result;
        }

        public static double Milliseconds(TapWindow w, TempoMap tempo) => (w.Early + w.Late) * MsPerMinute / tempo.Bpm(w.Tap);

        // Python round(): halves go to even.
        public static int Tightest(TapWindow[] windows, TempoMap tempo)
        {
            double min = double.PositiveInfinity;
            foreach (var w in windows) min = Math.Min(min, Milliseconds(w, tempo));
            return (int)Math.Round(min, MidpointRounding.ToEven);
        }

        public static int Median(TapWindow[] windows, TempoMap tempo)
        {
            var ms = new double[windows.Length];
            for (int i = 0; i < ms.Length; i++) ms[i] = Milliseconds(windows[i], tempo);
            Array.Sort(ms);
            return (int)Math.Round(ms[ms.Length / 2], MidpointRounding.ToEven);
        }

        // The taps with each one moved to the middle of its window.
        public static double[] Centred(TapWindow[] windows)
        {
            var taps = new double[windows.Length];
            for (int i = 0; i < taps.Length; i++) taps[i] = windows[i].Centre;
            Array.Sort(taps);
            return taps;
        }

        static bool Clears(Simulation sim, IReadOnlyList<double> taps, int moved, double to, double[] buffer)
        {
            for (int j = 0; j < buffer.Length; j++) buffer[j] = j == moved ? to : taps[j];
            Array.Sort(buffer);
            sim.Reset();
            return sim.Play(buffer).Alive;
        }
    }
}
