using System;
using System.Collections.Generic;

namespace Inkleap.Core
{
    // The level as the physics sees it: spans per element kind, queried in the same order as tools/levelgen/levels.py.
    public sealed class World
    {
        public PhysicsConfig Config { get; }
        public double Beats { get; }
        public int EndStep { get; }
        public int BlossomCount => _blossomX.Length;

        readonly double[] _gapA, _gapB;
        readonly double[] _plankA, _plankB, _plankFall;
        readonly double[] _blockA, _blockB, _blockH;
        readonly double[] _thornX, _thornY;
        readonly double[] _ceilA, _ceilB, _ceilY;
        readonly double[] _lotusX;
        readonly double[] _windA, _windB;
        readonly double[] _stampA, _stampB, _stampDown;
        readonly double[] _blossomX, _blossomY;

        public World(LevelData level, PhysicsConfig config) : this(level.Elements, level.Beats, config) { }

        public World(IReadOnlyList<Element> elements, double beats, PhysicsConfig config)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
            Beats = beats;
            EndStep = (int)Math.Round(beats / config.Step, MidpointRounding.ToEven);

            var gaps = new List<Element>();
            var planks = new List<Element>();
            var blocks = new List<Element>();
            var thorns = new List<Element>();
            var ceils = new List<Element>();
            var lotus = new List<Element>();
            var winds = new List<Element>();
            var stamps = new List<Element>();
            var blossoms = new List<Element>();
            foreach (var e in elements)
                switch (e.Kind)
                {
                    case ElementKind.Gap: gaps.Add(e); break;
                    case ElementKind.Plank: planks.Add(e); break;
                    case ElementKind.Block: blocks.Add(e); break;
                    case ElementKind.Thorn: thorns.Add(e); break;
                    case ElementKind.Ceil: ceils.Add(e); break;
                    case ElementKind.Lotus: lotus.Add(e); break;
                    case ElementKind.Wind: winds.Add(e); break;
                    case ElementKind.Stamp: stamps.Add(e); break;
                    case ElementKind.Blossom: blossoms.Add(e); break;
                }

            Span(gaps, out _gapA, out _gapB);
            Span(planks, out _plankA, out _plankB, out _plankFall);
            Span(blocks, out _blockA, out _blockB, out _blockH);
            Span(ceils, out _ceilA, out _ceilB, out _ceilY);
            Span(winds, out _windA, out _windB);
            Span(stamps, out _stampA, out _stampB, out _stampDown);
            Point(thorns, out _thornX, out _thornY);
            Point(blossoms, out _blossomX, out _blossomY);
            Point(lotus, out _lotusX, out _);
        }

        static void Span(List<Element> src, out double[] a, out double[] b)
        {
            a = new double[src.Count];
            b = new double[src.Count];
            for (int i = 0; i < src.Count; i++)
            {
                a[i] = src[i].X;
                b[i] = src[i].X + src[i].A;
            }
        }

        static void Span(List<Element> src, out double[] a, out double[] b, out double[] c)
        {
            Span(src, out a, out b);
            c = new double[src.Count];
            for (int i = 0; i < src.Count; i++) c[i] = src[i].B;
        }

        static void Point(List<Element> src, out double[] x, out double[] y)
        {
            x = new double[src.Count];
            y = new double[src.Count];
            for (int i = 0; i < src.Count; i++)
            {
                x[i] = src[i].X;
                y[i] = src[i].A;
            }
        }

        // Highest surface whose span contains x (Pip's centre); false over a hole.
        public bool FloorAt(double x, double t, out double floor)
        {
            bool found = false;
            floor = 0.0;
            bool inGap = false;
            for (int i = 0; i < _gapA.Length; i++)
                if (_gapA[i] < x && x < _gapB[i]) { inGap = true; break; }
            if (inGap)
            {
                for (int i = 0; i < _plankA.Length; i++)
                    if (_plankA[i] <= x && x <= _plankB[i] && t < _plankFall[i])
                    {
                        floor = 0.0;
                        found = true;
                    }
            }
            else
            {
                floor = 0.0;
                found = true;
            }
            double slack = Config.Radius * Config.BlockEdgeSlack;
            for (int i = 0; i < _blockA.Length; i++)
                if (_blockA[i] - slack <= x && x <= _blockB[i] + slack)
                {
                    double h = _blockH[i];
                    floor = found ? (h > floor ? h : floor) : h;
                    found = true;
                }
            return found;
        }

        public double GravityAt(double x)
        {
            for (int i = 0; i < _windA.Length; i++)
                if (_windA[i] <= x && x <= _windB[i]) return Config.WindGravity;
            return Config.Gravity;
        }

        public bool NearLotus(double x)
        {
            for (int i = 0; i < _lotusX.Length; i++)
                if (Math.Abs(x - _lotusX[i]) < Config.LotusTrigger) return true;
            return false;
        }

        // Pip occupies [x-R, x+R] x [y, y+2R].
        public DeathCause Dead(double x, double y, double t)
        {
            var c = Config;
            double r = c.Radius;
            for (int i = 0; i < _thornX.Length; i++)
            {
                double tx = _thornX[i], ty = _thornY[i];
                if (x + r > tx + c.ThornInset && x - r < tx + c.ThornWidth - c.ThornInset && y < ty + c.ThornKillHeight && y + 2 * r > ty)
                    return DeathCause.Thorn;
            }
            for (int i = 0; i < _blockA.Length; i++)
            {
                double a = _blockA[i];
                double front = x + r * c.BlockSideReach;
                if (a < front && front < _blockB[i] && y < _blockH[i] - c.BlockTopSlack && y + 2 * r > 0 && x < a + c.BlockSideDepth)
                    return DeathCause.BlockSide;
            }
            for (int i = 0; i < _ceilA.Length; i++)
                if (x + r > _ceilA[i] && x - r < _ceilB[i] && y + 2 * r > _ceilY[i])
                    return DeathCause.HangingThorn;
            for (int i = 0; i < _stampA.Length; i++)
            {
                double d = _stampDown[i];
                if (x + r > _stampA[i] && x - r < _stampB[i] && d <= t && t < d + c.StampPress && y + 2 * r > c.StampLow)
                    return DeathCause.Stamp;
            }
            if (y < c.FallDepth)
                return DeathCause.Fell;
            return DeathCause.None;
        }

        // Bits of the blossoms (element order) whose reach contains Pip's centre.
        public int BlossomsAt(double x, double y)
        {
            int bits = 0;
            double cy = y + Config.Radius;
            for (int i = 0; i < _blossomX.Length; i++)
            {
                double dx = x - _blossomX[i], dy = cy - _blossomY[i];
                if (Math.Sqrt(dx * dx + dy * dy) <= Config.BlossomReach) bits |= 1 << i;
            }
            return bits;
        }
    }
}
