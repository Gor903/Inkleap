using System;

namespace Inkleap.Core
{
    [Serializable]
    public sealed class RunRules
    {
        public int BeatsPerBar = 4;
        public int ContinueBarsBack = 1;

        public static RunRules Reference() => new RunRules();
    }

    // One level attempt sequence: try counter, the once-per-try continue and the assisted mark.
    public sealed class RunSession
    {
        readonly RunRules _rules;

        public int Try { get; private set; } = 1;
        public bool ContinueUsed { get; private set; }
        public bool Assisted { get; private set; }

        public RunSession(RunRules rules)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        }

        public double ResumeBeat(double deathBeat)
        {
            double bar = _rules.BeatsPerBar;
            return Math.Max(0, Math.Floor(deathBeat / bar) * bar - _rules.ContinueBarsBack * bar);
        }

        public bool CanContinue(double deathBeat) => !ContinueUsed && ResumeBeat(deathBeat) > 0;

        public double UseContinue(double deathBeat)
        {
            ContinueUsed = true;
            Assisted = true;
            return ResumeBeat(deathBeat);
        }

        public void NextTry()
        {
            Try++;
            ContinueUsed = false;
            Assisted = false;
        }

        public static int Percent(double x, double length)
        {
            if (length <= 0) return 0;
            int p = (int)Math.Floor(100 * x / length);
            return Math.Max(0, Math.Min(SaveRules.MaxPercent, p));
        }
    }
}
