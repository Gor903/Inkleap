namespace Inkleap.Game
{
    // Shape of each drawn piece in beats, read off concept scene.py so the sprites sit where the physics expects them.
    public static class ViewLayout
    {
        public const double GroundLead = 50.0;
        public const double GroundTail = 40.0;
        public const float GroundStroke = 0.2f;
        public const float GroundWashDepth = 3f;
        public const float TickTop = -0.12f;
        public const float TickHeight = 0.28f;

        public const float GapEdgeWidth = 0.16f;
        public const float GapDepth = 3f;

        public const float ThornHeight = 0.55f;
        public const float ThornSink = 0.04f;

        public const float StoneCapThickness = 0.12f;
        public const float StoneCapOverhang = 0.05f;

        public const float BeamAbove = 0.5f;
        public const float BeamThickness = 0.16f;
        public const float HangHeight = 0.5f;

        public const float PlankInset = 0.04f;
        public const float PlankThickness = 0.18f;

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
        public const float KiteWidth = 0.5f;
        public const float KiteTall = 0.75f;

        public const double StampReach = 0.1;
        public const float StampBody = 1.7f;
        public const float StampRopeWidth = 0.06f;
        public const float StampRopeLength = 8f;
        public const float StampShadowPad = 0.1f;
        public const float StampShadowHeight = 0.16f;

        public const float FogInset = 0.8f;
        public const float FogOutset = 0.3f;
        public const float FogTop = 5.5f;
        public const float FogBottom = -1.6f;
        public const int RippleRings = 3;
        public const float RippleBase = 0.15f;
        public const float RippleStep = 0.22f;
        public const float RippleSquash = 0.35f;

        public const double BlossomReach = 0.3;
        public const float BlossomSize = 0.56f;

        public const float GateOffset = 0.5f;
        public const float GateY = 1.6f;
        public const float GateSize = 3f;

        public const float PipSize = 0.525f;
        public const float TrailLift = 0.27f;
        public const float TrailDotSize = 0.29f;
        public const float TrailShrink = 0.6f;
        public const float DropletSize = 0.08f;
        public const float SplatSize = 0.65f;
        public const float LandRippleSize = 0.6f;

        public const float MountainRise = 0.2f;
        public const float MoonX = 0.78f;
        public const float MoonY = 0.2f;
        public const float MoonSize = 0.22f;
        public static readonly float[] MountainHeights = { 2.4f, 3.0f, 3.6f };
        public const float MistHeight = 1.2f;

        public const int OrderPaper = -100;
        public const int OrderMoon = -90;
        public const int OrderMountains = -80;
        public const int OrderMist = -60;
        public const int OrderGround = 0;
        public const int OrderGap = 2;
        public const int OrderElement = 10;
        public const int OrderBlot = 15;
        public const int OrderTrail = 18;
        public const int OrderPip = 20;
        public const int OrderFx = 30;
        public const int OrderFog = 40;
    }
}
