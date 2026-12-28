using System;

namespace Inkleap.Core
{
    // Reference values of the concept physics; the C# simulation must match them exactly. Units are beats.
    [Serializable]
    public sealed class PhysicsConfig
    {
        public double Radius = 0.25;
        public double Gravity = 3.0;
        public double JumpVelocity = 3.0;
        public double LotusVelocity = 5.4;
        public double WindGravity = 1.5;
        public double ThornWidth = 0.5;
        public double ThornHeight = 0.5;
        public double ThornInset = 0.12;
        public double ThornKillHeight = 0.34;
        public double Step = 1.0 / 32;
        public double TapBuffer = 0.25;
        public double LotusTrigger = 0.3;
        public double BlockEdgeSlack = 0.5;
        public double BlockSideReach = 0.6;
        public double BlockTopSlack = 0.08;
        public double BlockSideDepth = 0.4;
        public double StampLow = 1.0;
        public double StampPress = 1.0;
        public double FallDepth = -1.5;
        public double BlossomReach = 0.5;
        public double TimeEpsilon = 1e-9;
        public double LandingEpsilon = 1e-9;
        public double HeightEpsilon = 1e-6;

        public static PhysicsConfig Reference() => new PhysicsConfig();
    }
}
