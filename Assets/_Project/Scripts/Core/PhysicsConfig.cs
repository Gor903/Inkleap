namespace Inkleap.Core
{
    // Reference values of the concept physics; the C# simulation must match them exactly. Units are beats.
    public static class PhysicsConfig
    {
        public const double Radius = 0.25;
        public const double Gravity = 3.0;
        public const double JumpVelocity = 3.0;
        public const double LotusVelocity = 5.4;
        public const double WindGravity = 1.5;
        public const double ThornWidth = 0.5;
        public const double ThornHeight = 0.5;
        public const double ThornInset = 0.12;
        public const double ThornKillHeight = 0.34;
        public const double Step = 1.0 / 32;
        public const double TapBuffer = 0.25;
        public const double LotusTrigger = 0.3;
        public const double BlockEdgeSlack = 0.5;
        public const double BlockSideReach = 0.6;
        public const double BlockTopSlack = 0.08;
        public const double BlockSideDepth = 0.4;
        public const double StampLow = 1.0;
        public const double StampPress = 1.0;
        public const double PlankFall = -1.5;
        public const double BlossomReach = 0.5;
        public const double TimeEpsilon = 1e-9;
        public const double HeightEpsilon = 1e-6;
    }
}
