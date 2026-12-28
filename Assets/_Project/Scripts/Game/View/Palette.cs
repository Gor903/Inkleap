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
                case SpriteKeys.GroundWash: return Color.Lerp(Paper, Ink3, 0.32f);
                case SpriteKeys.Mountains1: return Color.Lerp(Paper, Ink3, 0.2f);
                case SpriteKeys.Mountains2: return Color.Lerp(Paper, Ink3, 0.32f);
                case SpriteKeys.Mountains3: return Color.Lerp(Paper, Ink3, 0.45f);
                case SpriteKeys.Mist: return WithAlpha(Paper, 0.6f);
                case SpriteKeys.Fog: return WithAlpha(Color.Lerp(Paper, Color.white, 0.3f), 0.94f);
                case SpriteKeys.FogEdge: return WithAlpha(Color.Lerp(Paper, Color.white, 0.3f), 0.6f);
                case SpriteKeys.GapWash: return Ink2;
                case SpriteKeys.GapEdgeL:
                case SpriteKeys.GapEdgeR:
                case SpriteKeys.Ticks:
                case SpriteKeys.Lotus:
                case SpriteKeys.Plank:
                case SpriteKeys.PlankCracked:
                case SpriteKeys.Kite:
                case SpriteKeys.Ripple:
                    return Ink2;
                case SpriteKeys.Gust1:
                case SpriteKeys.Gust2:
                case SpriteKeys.Gust3:
                    return WithAlpha(Ink3, 0.47f);
                case SpriteKeys.StampShadow: return Ink;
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

    // Sprite names as the art generator writes them.
    public static class SpriteKeys
    {
        public const string Pip = "pip";
        public const string PipBlink = "pip_blink";
        public const string Thorn = "thorn";
        public const string ThornHang = "thorn_hang";
        public const string GroundStroke = "ground_stroke";
        public const string GroundWash = "ground_wash";
        public const string Ticks = "ticks";
        public const string GapEdgeL = "gap_edge_l";
        public const string GapEdgeR = "gap_edge_r";
        public const string GapWash = "gap_wash";
        public const string Stone = "stone";
        public const string Beam = "beam";
        public const string Lotus = "lotus";
        public const string Plank = "plank";
        public const string PlankCracked = "plank_cracked";
        public const string Stamp = "stamp";
        public const string StampShadow = "stamp_shadow";
        public const string Kite = "kite";
        public const string Gust1 = "gust_1";
        public const string Gust2 = "gust_2";
        public const string Gust3 = "gust_3";
        public const string Fog = "fog";
        public const string FogEdge = "fog_edge";
        public const string Ripple = "ripple";
        public const string EnsoGate = "enso_gate";
        public const string Blossom = "blossom";
        public const string Droplet = "droplet";
        public const string Splat = "splat";
        public const string TrailDot = "trail_dot";
        public const string Mountains1 = "mountains_1";
        public const string Mountains2 = "mountains_2";
        public const string Mountains3 = "mountains_3";
        public const string Mist = "mist";
        public const string Paper = "paper";

        public static readonly string[] Gusts = { Gust1, Gust2, Gust3 };
        public static readonly string[] Mountains = { Mountains1, Mountains2, Mountains3 };
    }
}
