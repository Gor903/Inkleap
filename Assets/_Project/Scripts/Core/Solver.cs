using System;
using System.Collections.Generic;

namespace Inkleap.Core
{
    // Backtracking best-first search over eighth-beat tap times, the port of levels.py solve: same candidates, same order.
    public static class Solver
    {
        public static double[] Solve(World world, SolverConfig config = null)
        {
            var sc = config ?? SolverConfig.Reference();
            var pc = world.Config;
            var sim = new Simulation(world);
            var snaps = new SimSnapshot[world.EndStep + 1];
            var stack = new List<(double[] Taps, List<double> Candidates)>();
            var scored = new List<(double X, double Tap)>();
            var taps = new double[0];
            int sims = 0;
            while (sims < sc.Budget)
            {
                sim.Reset();
                var res = sim.Play(taps, 0, snaps);
                sims++;
                if (res.Alive) return taps;
                int recorded = res.Steps;
                double xr = res.X;
                double start = Math.Floor((xr - sc.FinishSlack) / sc.TapGrid) * sc.TapGrid;
                double floor = taps.Length > 0 ? taps[taps.Length - 1] : -1;
                scored.Clear();
                double c = start;
                while (c > floor && c > xr - sc.LookBack)
                {
                    var next = Append(taps, c);
                    var res2 = Try(sim, snaps, recorded, next, pc);
                    sims++;
                    if (res2.Alive) return next;
                    if (res2.X > xr + sc.MinProgress) scored.Add((res2.X, c));
                    c -= sc.TapGrid;
                }
                scored.Sort((p, q) => p.X != q.X ? q.X.CompareTo(p.X) : q.Tap.CompareTo(p.Tap));
                var candidates = new List<double>(scored.Count);
                foreach (var s in scored) candidates.Add(s.Tap);
                stack.Add((taps, candidates));
                while (true)
                {
                    if (stack.Count == 0) return null;
                    var top = stack[stack.Count - 1];
                    if (top.Candidates.Count > 0)
                    {
                        taps = Append(top.Taps, top.Candidates[0]);
                        top.Candidates.RemoveAt(0);
                        break;
                    }
                    stack.RemoveAt(stack.Count - 1);
                }
            }
            return null;
        }

        // A new last tap changes nothing before its step, so the run resumes from the base run's snapshot there.
        static RunResult Try(Simulation sim, SimSnapshot[] snaps, int recorded, double[] taps, PhysicsConfig pc)
        {
            double c = taps[taps.Length - 1];
            int k = (int)Math.Floor(c / pc.Step + pc.TimeEpsilon);
            if (recorded > 0 && k < recorded)
            {
                sim.Restore(snaps[k]);
                return sim.Play(taps, taps.Length - 1);
            }
            sim.Reset();
            return sim.Play(taps);
        }

        static double[] Append(double[] taps, double tap)
        {
            var next = new double[taps.Length + 1];
            Array.Copy(taps, next, taps.Length);
            next[taps.Length] = tap;
            return next;
        }
    }
}
