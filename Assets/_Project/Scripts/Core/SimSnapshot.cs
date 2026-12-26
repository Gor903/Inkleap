namespace Inkleap.Core
{
    // Everything Step() reads except the tap queue, so a run can be resumed (solver look-ahead, continue after death).
    public readonly struct SimSnapshot
    {
        public readonly int Step;
        public readonly double X, Y, Vy;
        public readonly bool Grounded;
        public readonly bool HasPending;
        public readonly double Pending;
        public readonly int Mask;

        public SimSnapshot(int step, double x, double y, double vy, bool grounded, bool hasPending, double pending, int mask)
        {
            Step = step;
            X = x;
            Y = y;
            Vy = vy;
            Grounded = grounded;
            HasPending = hasPending;
            Pending = pending;
            Mask = mask;
        }
    }
}
