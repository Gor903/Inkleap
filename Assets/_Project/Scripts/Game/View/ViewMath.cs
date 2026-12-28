using System;
using System.Collections.Generic;
using Inkleap.Core;

namespace Inkleap.Game
{
    public enum PlankPhase { Solid, Shake, Drop, Gone }

    public readonly struct BeatSpan
    {
        public readonly double A, B;

        public BeatSpan(double a, double b)
        {
            A = a;
            B = b;
        }
    }

    // The frame-free arithmetic of the run view: camera, spawn window and element animation curves (concept scene.py).
    public static class ViewMath
    {
        public static double CameraX(double beat, ViewTuning v) => beat - v.pipBeats;

        // The camera follows Pip up past the low mark so a lotus arc stays on screen, up to the high one.
        public static double Lift(double y, ViewTuning v) => Math.Max(0, Math.Min(y - v.liftLow, v.liftHigh - v.liftLow));

        public static float ViewHeight(ViewTuning v, float aspect) => v.viewBeats / aspect;

        public static float OrthoSize(ViewTuning v, float aspect) => ViewHeight(v, aspect) / 2f;

        // Ground (y 0) sits groundFraction of the screen height down from the top.
        public static float CentreY(ViewTuning v, float aspect, double lift) =>
            (float)lift + (v.groundFraction - 0.5f) * ViewHeight(v, aspect);

        public static BeatSpan Window(double cameraX, ViewTuning v) =>
            new BeatSpan(cameraX - v.spawnMargin, cameraX + v.viewBeats + v.spawnMargin);

        public static bool Visible(BeatSpan item, BeatSpan window) => item.B >= window.A && item.A <= window.B;

        public static BeatSpan Extent(in Element e)
        {
            switch (e.Kind)
            {
                case ElementKind.Thorn: return new BeatSpan(e.X, e.X + PhysicsThornWidth);
                case ElementKind.Lotus: return new BeatSpan(e.X - ViewLayout.LotusReach, e.X + ViewLayout.LotusReach);
                case ElementKind.Stamp: return new BeatSpan(e.X - ViewLayout.StampReach, e.X + e.A + ViewLayout.StampReach);
                case ElementKind.Blossom: return new BeatSpan(e.X - ViewLayout.BlossomReach, e.X + ViewLayout.BlossomReach);
                default: return new BeatSpan(e.X, e.X + e.A);
            }
        }

        static readonly double PhysicsThornWidth = PhysicsConfig.Reference().ThornWidth;

        // Solid ground between the gaps, overlapping gaps merged, from well before the start to past the gate.
        public static List<BeatSpan> GroundSpans(IReadOnlyList<Element> elements, double beats)
        {
            var gaps = new List<BeatSpan>();
            foreach (var e in elements)
                if (e.Kind == ElementKind.Gap) gaps.Add(new BeatSpan(e.X, e.X + e.A));
            gaps.Sort((p, q) => p.A.CompareTo(q.A));
            var spans = new List<BeatSpan>();
            double cur = -ViewLayout.GroundLead;
            foreach (var g in gaps)
            {
                if (g.A > cur) spans.Add(new BeatSpan(cur, g.A));
                cur = Math.Max(cur, g.B);
            }
            spans.Add(new BeatSpan(cur, beats + ViewLayout.GroundTail));
            return spans;
        }

        // The tick strip repeats every bar from its left edge, so it starts on the span's first bar line; a span with none starts at a.
        public static double TickOrigin(double a, double b)
        {
            double bar = Math.Ceiling(a / ViewLayout.TickBar) * ViewLayout.TickBar;
            return bar < b ? bar : a;
        }

        // Each item is in the window for camera x in [A - view - margin, B + margin]; the deepest overlap of those is the pool size.
        public static int MaxConcurrent(IReadOnlyList<BeatSpan> items, ViewTuning v)
        {
            int n = items.Count;
            if (n == 0) return 0;
            var opens = new double[n];
            var closes = new double[n];
            for (int i = 0; i < n; i++)
            {
                opens[i] = items[i].A - v.viewBeats - v.spawnMargin;
                closes[i] = items[i].B + v.spawnMargin;
            }
            Array.Sort(opens);
            Array.Sort(closes);
            int best = 0, open = 0, c = 0;
            for (int o = 0; o < n; o++)
            {
                while (c < n && closes[c] < opens[o])
                {
                    open--;
                    c++;
                }
                open++;
                best = Math.Max(best, open);
            }
            return best;
        }

        public static PlankPhase Plank(double fall, double t, ViewTuning v, out double k)
        {
            if (t < fall - v.plankSeconds)
            {
                k = 0;
                return PlankPhase.Solid;
            }
            if (t < fall)
            {
                k = fall - t;
                return PlankPhase.Shake;
            }
            if (t < fall + v.plankFall)
            {
                k = (t - fall) / v.plankFall;
                return PlankPhase.Drop;
            }
            k = 1;
            return PlankPhase.Gone;
        }

        public static double StampBottom(double down, double t, ViewTuning v, double press)
        {
            double up = v.stampHeight, low = v.stampLow;
            if (down - v.stampDown <= t && t < down)
            {
                double f = (t - (down - v.stampDown)) / v.stampDown;
                return up - (up - low) * f * f;
            }
            if (down <= t && t < down + press) return low;
            if (down + press <= t && t < down + press + v.stampUp) return low + (up - low) * ((t - down - press) / v.stampUp);
            return up;
        }

        // A fixed pseudo-random value in [0, 1) per (seed, k), so decoration places itself the same every try without allocating a Random.
        public static float Noise(int seed, int k)
        {
            unchecked
            {
                uint h = (uint)seed * 0x9E3779B1u ^ (uint)k * 0x85EBCA77u;
                h ^= h >> 15;
                h *= 0x2C1B3C6Du;
                h ^= h >> 12;
                h *= 0x297A2D39u;
                h ^= h >> 15;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        // The concept samples Pip once per simulation step and x moves one beat per beat, so samples sit on an x grid and a frame can cross several.
        public static int TrailSamplesDue(double lastX, double nowX, double spacing) =>
            spacing > 0 && nowX > lastX ? (int)Math.Floor((nowX - lastX) / spacing + GridEpsilon) : 0;

        const double GridEpsilon = 1e-6;

        // Concept ink.trail: a sample's ink radius grows from the tail to the head.
        public static float TrailInkRadius(float r, float age) =>
            r * (ViewLayout.TrailRadiusTail + ViewLayout.TrailRadiusGrowth * (1f - UnityEngine.Mathf.Clamp01(age)));

        public static float TrailBristleDiameter(float radius) => 2f * ViewLayout.TrailBristleSize * radius;

        // Concept ink.trail keeps a bristle under a bar that falls toward the tail, so the smear dries out behind Pip.
        public static bool TrailBristleShown(float age, float noise) =>
            noise <= ViewLayout.TrailKeepTail + (1f - ViewLayout.TrailKeepTail) * (1f - UnityEngine.Mathf.Clamp01(age));

        // Concept ink.trail: Pip red at the head mixing into the trail's own ink toward the tail, alpha falling with age.
        public static UnityEngine.Color TrailColour(UnityEngine.Color tint, float age)
        {
            float u = 1f - UnityEngine.Mathf.Clamp01(age);
            var c = UnityEngine.Color.Lerp(tint, Palette.Red, UnityEngine.Mathf.Pow(u, ViewLayout.TrailRedCurve));
            c.a = UnityEngine.Mathf.Lerp(ViewLayout.TrailTailAlpha, ViewLayout.TrailHeadAlpha, u);
            return c;
        }

        // Paper eased in over the fade after a death, smoothstep so it settles rather than snaps.
        public static float DeathFade(double secondsDead, float fadeSeconds, float maxAlpha)
        {
            if (secondsDead <= 0) return 0f;
            if (fadeSeconds <= 0f) return maxAlpha;
            float t = UnityEngine.Mathf.Clamp01((float)(secondsDead / fadeSeconds));
            return maxAlpha * t * t * (3f - 2f * t);
        }

        public static float StampShadowAlpha(double down, double t, ViewTuning v)
        {
            double near = Math.Max(0, 1 - Math.Abs(t - down) / v.stampShadowBeats);
            return (float)(v.stampShadowMin + (v.stampShadowMax - v.stampShadowMin) * near);
        }
    }
}
