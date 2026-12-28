namespace Inkleap.Game
{
    // Shape of each drawn piece in beats, read off concept scene.py; a sprite with margins is sized by its whole band (pixels / 256).
    public static class ViewLayout
    {
        public const double GroundLead = 50.0;
        public const double GroundTail = 40.0;
        // Strip sprites are placed at their drawn band (pixels / 256), so the brush inside keeps the concept's width.
        public const float GroundStrokeBand = 0.375f;
        public const float GroundStrokeCentre = -0.03f;
        public const float GroundWashDepth = 3f;
        public const float TickBandTop = -0.08f;
        public const float TickBand = 0.375f;
        public const int TickBar = 4;

        public const float GapEdgeWidth = 0.25f;
        public const float GapEdgeDepth = 1.44f;
        public const float GapDepth = 3f;

        public const float ThornHeight = 0.625f;
        public const float ThornSink = 0.04f;

        public const float StoneCapBand = 0.25f;
        public const float StoneCapOverhang = 0.05f;

        public const float BeamAbove = 0.5f;
        public const float BeamBand = 0.25f;
        public const float HangHeight = 0.5f;

        public const float PlankInset = 0.04f;
        public const float PlankThickness = 0.36f;

        public const double LotusReach = 1.0;
        public const float LotusWidth = 1.2f;
        public const float LotusHeight = 0.7f;
        public const float LotusSink = 0.06f;

        public const float GustLength = 1.5f;
        public const float GustHeight = 0.5f;
        public const float GustStart = 0.3f;
        public const float GustEndRoom = 1.5f;
        public const float GustLow = 1.2f;
        public const float GustHigh = 3.8f;
        public const float KiteOffset = 0.5f;
        public const float KiteHeight = 4.6f;
        public const float KiteWidth = 0.75f;
        public const float KiteTall = 1.25f;

        public const double StampReach = 0.1;
        public const float StampBody = 1.7f;
        public const float StampRopeBand = 0.125f;
        public const float StampRopeLength = 8f;
        public const float StampShadowPad = 0.1f;
        public const float StampShadowHeight = 0.36f;

        public const float FogInset = 0.8f;
        public const float FogOutset = 0.3f;
        public const float FogTop = 5.5f;
        public const float FogBottom = -1.6f;
        // The fog sprite's soft border drawn this much wider, about the concept's 0.6 beat blur either side.
        public const float FogEdgeScale = 2.5f;
        // That border reaches half alpha this far in, so the rect grows by it to put the half point on scene.py's wash edge.
        public const float FogSoftEdge = 0.75f;
        // The ripple sprite already holds the three rings, outermost 0.59 beats out, so one part per obstacle grows as a whole.
        public const int RippleRings = 1;
        public const float RippleWidth = 1.5f;
        public const float RippleTall = 0.375f;
        public const float RippleReach = 0.59f;
        public const float RippleSquash = 0.35f;

        public const double BlossomReach = 0.3;
        public const float BlossomSize = 0.625f;

        public const float GateOffset = 0.5f;
        public const float GateY = 1.6f;
        public const float GateSize = 3.5f;

        public const float PipSize = 0.525f;
        public const float PipBand = 0.75f;
        public const float TrailLift = 0.27f;
        // Concept draw_pip: the trail's radius is Pip's 0.2625 beats times 1.1; each sample is five small bristle dots across it.
        public const float TrailRadius = 0.289f;
        public const float TrailRadiusTail = 0.25f;
        public const float TrailRadiusGrowth = 0.6f;
        public const float TrailBristleSize = 0.32f;
        public const float TrailKeepTail = 0.35f;
        public static readonly float[] TrailBristles = { -0.55f, -0.25f, 0f, 0.25f, 0.55f };
        // The trail_dot circle fills this share of its sprite, so a dot is sized by its sprite band.
        public const float TrailDotFill = 32f / 48f;
        public const float TrailHeadAlpha = 230f / 255f;
        public const float TrailTailAlpha = 60f / 255f;
        public const float TrailRedCurve = 1.5f;
        public const float DropletSize = 0.125f;
        public const float SplatWidth = 3.25f;
        public const float SplatHeight = 2.27f;
        public const float LandRippleSize = 1.6f;

        public const float MoonX = 0.78f;
        public const float MoonY = 0.2f;
        public const float MoonSize = 0.31f;
        // Bands stand on the ground and are sized so each sprite's ridge lands where scene.py draws that layer.
        public const float MountainBottom = 0f;
        public static readonly float[] MountainHeights = { 4.9f, 4.05f, 3.2f };
        public const float MistCentre = 0.5f;
        public const float MistHeight = 1.3f;
        public const float FadeMargin = 2f;

        public const int OrderPaper = -100;
        public const int OrderVignette = -95;
        public const int OrderMoon = -90;
        public const int OrderMountains = -80;
        public const int OrderMist = -60;
        public const int OrderGround = 0;
        public const int OrderGap = 2;
        public const int OrderElement = 10;
        // Under Pip, its trail and the splat: the concept draws Pip after the fog.
        public const int OrderFog = 13;
        public const int OrderBlot = 15;
        public const int OrderTrail = 18;
        public const int OrderPip = 20;
        public const int OrderFx = 30;
        public const int OrderFade = 45;
    }
}
