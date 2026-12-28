using UnityEngine;

namespace Inkleap.Game
{
    // The concept palette (PLAN section 8, ink.py) and the colour each sprite falls back to while its art is missing.
    public static class Palette
    {
        public static readonly Color Paper = Rgb(0xF1, 0xEA, 0xD9);
        public static readonly Color Ink = Rgb(0x1B, 0x1B, 0x1B);
        public static readonly Color Ink2 = Rgb(0x4A, 0x4A, 0x4A);
        public static readonly Color Ink3 = Rgb(0x6B, 0x6B, 0x6B);
        public static readonly Color Red = Rgb(0xD7, 0x38, 0x1F);
        public static readonly Color Gold = Rgb(0xC8, 0x9B, 0x3C);

        static readonly Color[] Trails =
        {
            Ink3, Red, Color.Lerp(Red, Paper, 0.45f), Ink, Gold, Ink2,
        };

        public static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f, 1f);

        // Indexed like TrailCatalog.All.
        public static Color TrailTint(int trailIndex) => Trails[Mathf.Clamp(trailIndex, 0, Trails.Length - 1)];

        public static Color Fallback(string key)
        {
            switch (key)
            {
                case SpriteKeys.Paper: return Paper;
                case SpriteKeys.GroundFill: return Color.Lerp(Paper, Ink3, 0.32f);
                case SpriteKeys.MountainsFar: return Color.Lerp(Paper, Ink3, 0.2f);
                case SpriteKeys.MountainsMid: return Color.Lerp(Paper, Ink3, 0.32f);
                case SpriteKeys.MountainsNear: return Color.Lerp(Paper, Ink3, 0.45f);
                case SpriteKeys.Mist: return WithAlpha(Paper, 0.6f);
                case SpriteKeys.Vignette: return Color.clear;
                case SpriteKeys.Fog: return WithAlpha(Color.Lerp(Paper, Color.white, 0.3f), 0.94f);
                case SpriteKeys.GapWash: return Ink2;
                case SpriteKeys.GapEdgeL:
                case SpriteKeys.GapEdgeR:
                case SpriteKeys.GroundTicks:
                case SpriteKeys.Lotus:
                case SpriteKeys.PlankSolid:
                case SpriteKeys.PlankCrack:
                case SpriteKeys.Kite:
                case SpriteKeys.Ripple:
                case SpriteKeys.RingLand:
                case SpriteKeys.StampRope:
                    return Ink2;
                case SpriteKeys.Gust1:
                case SpriteKeys.Gust2:
                case SpriteKeys.Gust0:
                    return WithAlpha(Ink3, 0.47f);
                case SpriteKeys.StampShadow: return Ink;
                case SpriteKeys.EnsoMoon: return WithAlpha(Ink3, 0.43f);
                case SpriteKeys.Blossom:
                case SpriteKeys.Splat:
                    return Red;
                case SpriteKeys.TrailDot: return Ink3;
                default: return Ink;
            }
        }

        static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }
    }

    // Sprite names as the art generator writes them (Art/art-manifest.json).
    public static class SpriteKeys
    {
        public const string Pip = "pip";
        public const string PipBlink = "pip_blink";
        public const string Thorn0 = "thorn_0";
        public const string Thorn1 = "thorn_1";
        public const string Thorn2 = "thorn_2";
        public const string ThornDown0 = "thorn_down_0";
        public const string ThornDown1 = "thorn_down_1";
        public const string GroundStroke = "ground_stroke";
        public const string GroundFill = "ground_fill";
        public const string GroundTicks = "ground_ticks";
        public const string GapEdgeL = "gap_edge_l";
        public const string GapEdgeR = "gap_edge_r";
        public const string GapWash = "gap_wash";
        public const string StoneTile = "stone_tile";
        public const string StoneCap = "stone_cap";
        public const string Beam = "beam";
        public const string Lotus = "lotus";
        public const string PlankSolid = "plank_solid";
        public const string PlankCrack = "plank_crack";
        public const string StampBody = "stamp_body";
        public const string StampRope = "stamp_rope";
        public const string StampShadow = "stamp_shadow";
        public const string Kite = "kite";
        public const string Gust0 = "gust_0";
        public const string Gust1 = "gust_1";
        public const string Gust2 = "gust_2";
        public const string Fog = "fog";
        public const string Ripple = "ripple";
        public const string RingLand = "ring_land";
        public const string EnsoGate = "enso_gate";
        public const string EnsoMoon = "enso_moon";
        public const string Blossom = "blossom";
        public const string Droplet = "droplet";
        public const string Splat = "splat";
        public const string TrailDot = "trail_dot";
        public const string MountainsFar = "mountains_far";
        public const string MountainsMid = "mountains_mid";
        public const string MountainsNear = "mountains_near";
        public const string Mist = "mist";
        public const string Paper = "paper";
        public const string Vignette = "vignette";

        public static readonly string[] Thorns = { Thorn0, Thorn1, Thorn2 };
        public static readonly string[] ThornsDown = { ThornDown0, ThornDown1 };
        public static readonly string[] Gusts = { Gust0, Gust1, Gust2 };
        public static readonly string[] Mountains = { MountainsFar, MountainsMid, MountainsNear };

        // Every key the run view asks for, so a test can hold them against the art manifest.
        public static readonly string[] All =
        {
            Pip, PipBlink, Thorn0, Thorn1, Thorn2, ThornDown0, ThornDown1, GroundStroke, GroundFill, GroundTicks,
            GapEdgeL, GapEdgeR, GapWash, StoneTile, StoneCap, Beam, Lotus, PlankSolid, PlankCrack, StampBody,
            StampRope, StampShadow, Kite, Gust0, Gust1, Gust2, Fog, Ripple, RingLand, EnsoGate, EnsoMoon, Blossom,
            Droplet, Splat, TrailDot, MountainsFar, MountainsMid, MountainsNear, Mist, Paper, Vignette,
        };
    }
}
