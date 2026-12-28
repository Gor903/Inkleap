using System;

namespace Inkleap.Core
{
    // Reference values of the concept's bot (levels.py solve and windows); the committed solutions depend on them.
    [Serializable]
    public sealed class SolverConfig
    {
        public double TapGrid = 1.0 / 8;
        public int Budget = 60000;
        public double FinishSlack = 0.001;
        public double LookBack = 5.0;
        public double MinProgress = 0.5;
        public double WindowStep = 1.0 / 16;
        public double WindowLimit = 1.0;

        public static SolverConfig Reference() => new SolverConfig();
    }
}
