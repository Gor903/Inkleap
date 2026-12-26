using System;
using System.Collections.Generic;

namespace Inkleap.Core
{
    // The concept's 8-beat phrases (levels.py P): x is phrase-relative, and so are plank fall and stamp down beats.
    public static class PhraseLibrary
    {
        public const double PhraseBeats = 8;
        public const double PlankWidth = 1.0;
        public const double StampWidth = 1.0;
        public const double NeverFalls = 99;

        static readonly Dictionary<string, Element[]> Phrases = new Dictionary<string, Element[]>
        {
            { "rest", new Element[0] },
            { "t", Join(Thorn(4)) },
            { "tt", Join(Thorn(2), Thorn(6)) },
            { "t2", Join(Thorn(4, 2)) },
            { "tq", Join(Thorn(1.2), Thorn(3.2), Thorn(5.2), Thorn(7.2)) },
            { "t2t", Join(Thorn(2, 2), Thorn(6)) },
            { "t3", Join(Block(1, 2, 1), Thorn(3, 3)) },
            { "g", Join(Gap(4, 1.0)) },
            { "g2", Join(Gap(3.5, 1.5)) },
            { "gt", Join(Gap(2, 1.0), Thorn(6)) },
            { "tg", Join(Thorn(2), Gap(5.5, 1.5)) },
            { "b", Join(Block(3, 3, 1)) },
            { "bt", Join(Block(2, 4, 1), Thorn(4, 1, 1.0)) },
            { "stairs", Join(Block(2, 2, 1), Block(4, 2, 2), Gap(6, 2)) },
            { "bg", Join(Block(1.5, 2, 1), Gap(3.5, 2.0), Block(5.5, 2.5, 1)) },
            { "bgs", Join(Block(1.5, 2, 1), Gap(3.5, 1.5), Block(5.0, 3, 1)) },
            { "lotus", Join(Lotus(2), Block(4, 3, 3), Blossom(5.5, 4.5)) },
            { "lotusg", Join(Lotus(1.5), Gap(2.2, 2.6)) },
            { "lotust", Join(Lotus(2), Thorn(3.2, 3)) },
            { "ceil", Join(Block(2, 5, 1), Ceil(2.5, 4.5, 3.2), Thorn(4.5, 1, 1.0)) },
            { "ceilt", Join(Ceil(2.0, 1.5, 1.6), Thorn(4.5), Ceil(5.6, 1.6, 1.6)) },
            { "bridge", Join(Gap(1, 6), Plank(1, NeverFalls), Plank(2, 1.5), Plank(3, NeverFalls), Plank(4, NeverFalls),
                             Plank(5, 4.5), Plank(6, NeverFalls)) },
            { "bridge2", Join(Gap(0.5, 7), Plank(0.5, NeverFalls), Plank(1.5, 1.0), Plank(2.5, NeverFalls), Plank(3.5, 3.0),
                              Plank(4.5, NeverFalls), Plank(5.5, 5.0), Plank(6.5, NeverFalls)) },
            { "wind", Join(Wind(0, 8), Thorn(2, 3), Blossom(4.5, 3.0)) },
            { "windg", Join(Wind(0, 8), Gap(2, 3.0), Thorn(7)) },
            { "stamp", Join(Stamp(3, 3.0), Thorn(5.2)) },
            { "stamp2", Join(Stamp(2, 2.0), Stamp(4, 4.0), Thorn(6.2)) },
            { "fog", Join(Fog(0, 8), Thorn(2), Thorn(5.2)) },
            { "fogg", Join(Fog(0, 8), Gap(2, 1.0), Thorn(5.5, 2)) },
        };

        public static bool Contains(string name) => Phrases.ContainsKey(name);

        public static IReadOnlyList<Element> Get(string name) =>
            Phrases.TryGetValue(name, out var p) ? p : throw new ArgumentException($"Unknown phrase '{name}'.", nameof(name));

        public static bool HasBlossom(string name)
        {
            foreach (var e in Get(name))
                if (e.Kind == ElementKind.Blossom) return true;
            return false;
        }

        static Element[] Join(params Element[][] parts)
        {
            var all = new List<Element>();
            foreach (var p in parts) all.AddRange(p);
            return all.ToArray();
        }

        // A run of n thorns side by side, as levels.py thorn(): each x is x + i * width.
        static Element[] Thorn(double x, int n = 1, double y = 0.0)
        {
            double width = PhysicsConfig.Reference().ThornWidth;
            var run = new Element[n];
            for (int i = 0; i < n; i++) run[i] = new Element(ElementKind.Thorn, x + i * width, y, 0);
            return run;
        }

        static Element[] Gap(double x, double w) => new[] { new Element(ElementKind.Gap, x, w, 0) };
        static Element[] Block(double x, double w, double h) => new[] { new Element(ElementKind.Block, x, w, h) };
        static Element[] Ceil(double x, double w, double y) => new[] { new Element(ElementKind.Ceil, x, w, y) };
        static Element[] Lotus(double x) => new[] { new Element(ElementKind.Lotus, x, 0, 0) };
        static Element[] Plank(double x, double fall) => new[] { new Element(ElementKind.Plank, x, PlankWidth, fall) };
        static Element[] Wind(double x, double w) => new[] { new Element(ElementKind.Wind, x, w, 0) };
        static Element[] Stamp(double x, double down) => new[] { new Element(ElementKind.Stamp, x, StampWidth, down) };
        static Element[] Fog(double x, double w) => new[] { new Element(ElementKind.Fog, x, w, 0) };
        static Element[] Blossom(double x, double y) => new[] { new Element(ElementKind.Blossom, x, y, 0) };
    }
}
