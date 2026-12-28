using UnityEngine;

namespace Inkleap.Editor
{
    // A rect by its centre and size in mockup pixels, measured top-down on the 1560x720 concept frames.
    public readonly struct Box
    {
        public readonly float X, Y, W, H;

        public Box(float x, float y, float w, float h)
        {
            X = x;
            Y = y;
            W = w;
            H = h;
        }

        public Box Offset(float dx, float dy) => new Box(X + dx, Y + dy, W, H);
    }

    // Every placement and type size of the built screens, read off concept/02-menu, 03-level-select, 04-gameplay and 05-storyboard.
    public static class UiLayout
    {
        public const float Width = 1560f;
        public const float Height = 720f;
        public const float MatchWidthOrHeight = 0.5f;
        public const float DimAlpha = 0.72f;
        public const float CaptionAlpha = 0.9f;
        public const float SealTilt = -8f;
        public const float UnderlineWidth = 0.8f;
        public const float UnderlineHeight = 12f;

        public static class Menu
        {
            public static readonly Box Title = new Box(500, 180, 800, 200);
            public const int TitleSize = 150;
            public static readonly Box Tagline = new Box(500, 293, 720, 50);
            public const int TaglineSize = 30;
            public static readonly Box Play = new Box(455, 403, 330, 104);
            public const int PlaySize = 58;
            public static readonly Box PlayLabel = new Box(462, 480, 760, 40);
            public const int PlayLabelSize = 22;
            public static readonly Box Levels = new Box(1050, 140, 300, 70);
            public const float ItemStep = 94f;
            public const int ItemSize = 34;
            public static readonly Box Total = new Box(1300, 46, 130, 40);
            public const int TotalSize = 24;
            public static readonly Box Blossom = new Box(1395, 46, 38, 38);
            public const float BlossomStep = 43f;
            public static readonly Box Moon = new Box(1400, 215, 200, 200);
            // The rows tools/art crops menu_hills to, so its hills sit where the concept washes them.
            public const float MountainsTop = 224f;
            public const float MountainsBottom = 584f;
            // The ground_stroke band, sized so its brush is the concept's 26 px stroke centred on y 576.
            public const float GroundY = 580f;
            public const float GroundHeight = 48f;
            public static readonly Box Pip = new Box(1265, 410, 72, 76);
            // Concept menu(): 15 trail samples 12.48 px apart rising on a sine arc 120 px high toward Pip, ink radius 30 px.
            public static readonly Vector2 TrailStart = new Vector2(1092, 570);
            public const float TrailStep = 12.48f;
            public const float TrailRise = 120f;
            public const float TrailArc = 26f;
            public const int TrailSamples = 15;
            public const float TrailRadius = 30f;
            public static readonly Box Thorn = new Box(1265, 550, 26, 34);
            public const float ThornStep = 55f;
            public static readonly Box RemoveAds = new Box(1050, 417, 300, 44);
            public const int RemoveAdsSize = 22;
        }

        public static class LevelSelect
        {
            public static readonly Box Back = new Box(40, 75, 64, 64);
            public static readonly Box Title = new Box(170, 75, 220, 70);
            public const int TitleSize = 46;
            public static readonly Box Total = new Box(1400, 70, 280, 40);
            public const int TotalSize = 24;
            public static readonly Vector2[] Nodes =
            {
                new Vector2(108, 340), new Vector2(258, 420), new Vector2(408, 412), new Vector2(558, 328), new Vector2(708, 260),
                new Vector2(858, 282), new Vector2(1008, 370), new Vector2(1158, 428), new Vector2(1308, 392), new Vector2(1458, 302),
            };
            public const float NodeSize = 112f;
            public const int NumberSize = 46;
            public static readonly Box Name = new Box(0, 80, 180, 26);
            public const int NameSize = 17;
            public static readonly Box Status = new Box(0, 101, 180, 22);
            public const int StatusSize = 15;
            public static readonly Box Blossom = new Box(-26, 126, 20, 20);
            public const float BlossomStep = 26f;
            public static readonly Box Seal = new Box(44, -44, 50, 50);
            public const float PathThickness = 10f;
            public static readonly Box Pip = new Box(0, -88, 62, 64);
            public static readonly Box Footer = new Box(780, 607, 900, 40);
            public const int FooterSize = 22;
        }

        public static class Hud
        {
            public static readonly Box Pause = new Box(54, 53, 72, 72);
            public static readonly Box Bar = new Box(780, 50, 624, 14);
            public static readonly Vector2 BestMarker = new Vector2(4, 30);
            public static readonly Box Percent = new Box(780, 83, 140, 36);
            public const int PercentSize = 24;
            // Left-aligned from x 1110 as in the mockup, so a longer count grows rightward.
            public static readonly Box Try = new Box(1165, 50, 110, 30);
            public const int TrySize = 18;
            public static readonly Box Blossom = new Box(1432, 52, 40, 40);
            public const float BlossomStep = 44f;
            public static readonly Box TryBanner = new Box(780, 290, 520, 110);
            public const int TryBannerSize = 72;
            public static readonly Box Caption = new Box(355, 673, 680, 50);
            public const int CaptionSize = 26;
            public static readonly Box Continue = new Box(780, 470, 540, 100);
            public const int ContinueSize = 32;
        }

        public static class Card
        {
            public static readonly Box Pause = new Box(780, 360, 560, 500);
            public static readonly Box PauseTitle = new Box(780, 160, 400, 60);
            public const int TitleSize = 46;
            public static readonly Box Resume = new Box(780, 250, 320, 88);
            public const int PillSize = 36;
            public static readonly Box Restart = new Box(780, 335, 300, 64);
            public static readonly Box Levels = new Box(780, 405, 300, 64);
            public const int StrokeSize = 30;
            public static readonly Box CalibrationLabel = new Box(780, 470, 300, 30);
            public const int SmallSize = 20;
            public static readonly Box Stepper = new Box(780, 530, 300, 60);

            public static readonly Box Results = new Box(780, 360, 620, 430);
            public static readonly Box ResultsName = new Box(760, 215, 520, 64);
            public static readonly Box ResultsLine = new Box(760, 268, 400, 34);
            public const int LineSize = 22;
            public static readonly Box ResultsBlossom = new Box(720, 330, 54, 54);
            public const float ResultsBlossomStep = 60f;
            public static readonly Box Assisted = new Box(780, 385, 300, 30);
            public static readonly Box Retry = new Box(640, 480, 220, 64);
            public static readonly Box Next = new Box(925, 480, 230, 76);
            public static readonly Box Menu = new Box(520, 190, 52, 52);
            public static readonly Box Seal = new Box(1040, 200, 150, 150);
        }

        public static class Trails
        {
            public static readonly Box Card = new Box(180, 370, 210, 290);
            public const float CardStep = 240f;
            public static readonly Box Swatch = new Box(0, -70, 150, 26);
            public static readonly Box Name = new Box(0, 10, 190, 34);
            public const int NameSize = 22;
            public static readonly Box Status = new Box(0, 50, 190, 28);
            public const int StatusSize = 16;
            public static readonly Box Lock = new Box(0, 95, 40, 40);
            public static readonly Box Check = new Box(70, -115, 40, 40);
        }

        public static class Settings
        {
            public const float LabelX = 560f;
            public const float ControlX = 920f;
            public const float FirstRowY = 175f;
            public const float RowStep = 82f;
            public static readonly Vector2 Label = new Vector2(320, 44);
            public const int LabelSize = 26;
            public static readonly Vector2 Slider = new Vector2(360, 40);
            public static readonly Vector2 Handle = new Vector2(44, 44);
            public static readonly Vector2 Toggle = new Vector2(220, 60);
            public static readonly Vector2 Stepper = new Vector2(300, 60);
            public static readonly Box Restore = new Box(580, 520, 360, 60);
            public static readonly Box RemoveAds = new Box(980, 520, 360, 60);
            public static readonly Box Privacy = new Box(580, 600, 360, 60);
            public static readonly Box AdChoices = new Box(980, 600, 360, 60);
            public static readonly Box Message = new Box(780, 668, 700, 36);
            public const int MessageSize = 20;
        }

        public static class Stepper
        {
            public static readonly Vector2 Button = new Vector2(56, 56);
            public const float ButtonOffset = 110f;
            public static readonly Vector2 Value = new Vector2(150, 44);
            public const int ValueSize = 24;
            public const int SignSize = 40;
        }
    }
}
