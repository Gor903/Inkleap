using System.Collections.Generic;
using Inkleap.Core;

namespace Inkleap.Tests.Core
{
    // Tiny hand-made worlds; the expected numbers in the tests using them come from tools/levelgen/levels.py.
    public static class TestWorlds
    {
        public const double Beats = 16;

        public static World Make(params Element[] elements) => new World(elements, Beats, PhysicsConfig.Reference());

        public static Element Thorn(double x, double y = 0) => new Element(ElementKind.Thorn, x, y, 0);
        public static Element Gap(double x, double w) => new Element(ElementKind.Gap, x, w, 0);
        public static Element Block(double x, double w, double h) => new Element(ElementKind.Block, x, w, h);
        public static Element Ceil(double x, double w, double y) => new Element(ElementKind.Ceil, x, w, y);
        public static Element Plank(double x, double w, double fall) => new Element(ElementKind.Plank, x, w, fall);
        public static Element Lotus(double x) => new Element(ElementKind.Lotus, x, 0, 0);
        public static Element Wind(double x, double w) => new Element(ElementKind.Wind, x, w, 0);
        public static Element Stamp(double x, double w, double down) => new Element(ElementKind.Stamp, x, w, down);
        public static Element Blossom(double x, double y) => new Element(ElementKind.Blossom, x, y, 0);

        public sealed class Trace
        {
            public readonly List<double> Leaps = new List<double>();
            public readonly List<double> Bounces = new List<double>();
            public readonly List<(double X, double Y)> Landings = new List<(double, double)>();
            public double MaxY;
            public Simulation Sim;
        }

        // Steps a fresh run to its end, noting the x at which each flag was raised.
        public static Trace Record(World world, params double[] taps)
        {
            var sim = new Simulation(world);
            foreach (double t in taps) sim.Tap(t);
            var trace = new Trace { Sim = sim };
            while (!sim.IsOver)
            {
                sim.Step();
                if (sim.JustLeapt) trace.Leaps.Add(sim.X);
                if (sim.JustBounced) trace.Bounces.Add(sim.X);
                if (sim.JustLanded) trace.Landings.Add((sim.X, sim.Y));
                if (sim.Y > trace.MaxY) trace.MaxY = sim.Y;
            }
            return trace;
        }
    }
}
