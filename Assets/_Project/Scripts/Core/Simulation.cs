using System;
using System.Collections.Generic;

namespace Inkleap.Core
{
    public readonly struct RunResult
    {
        public readonly bool Alive;
        public readonly double X;
        public readonly DeathCause Cause;
        public readonly int Mask;
        public readonly int Steps;

        public RunResult(bool alive, double x, DeathCause cause, int mask, int steps)
        {
            Alive = alive;
            X = x;
            Cause = cause;
            Mask = mask;
            Steps = steps;
        }
    }

    // Pip's run in fixed steps, one iteration of levels.py simulate per Step(); nothing allocates after construction.
    public sealed class Simulation
    {
        public const int DefaultTapCapacity = 64;

        readonly PhysicsConfig _c;
        readonly double[] _taps;
        int _tapHead, _tapCount;

        int _step;
        double _x, _y, _vy;
        bool _grounded;
        bool _hasPending;
        double _pending;
        int _mask;
        DeathCause _cause;

        public World World { get; }
        public int StepIndex => _step;
        public double Time => _step * _c.Step;
        public double X => _x;
        public double Y => _y;
        public double Vy => _vy;
        public bool Grounded => _grounded;
        public int Mask => _mask;
        public DeathCause Cause => _cause;
        public bool IsDead => _cause != DeathCause.None;
        public bool IsFinished => _step >= World.EndStep;
        public bool IsOver => IsDead || IsFinished;
        public int QueuedTaps => _tapCount;
        public bool JustLeapt { get; private set; }
        public bool JustBounced { get; private set; }
        public bool JustLanded { get; private set; }

        public Simulation(World world, int tapCapacity = DefaultTapCapacity)
        {
            World = world ?? throw new ArgumentNullException(nameof(world));
            if (tapCapacity < 1) throw new ArgumentOutOfRangeException(nameof(tapCapacity));
            _c = world.Config;
            _taps = new double[tapCapacity];
            Reset();
        }

        public void Reset()
        {
            _step = 0;
            _x = _y = _vy = 0.0;
            _grounded = true;
            _hasPending = false;
            _pending = 0.0;
            _mask = 0;
            _cause = DeathCause.None;
            _tapHead = _tapCount = 0;
            JustLeapt = JustBounced = JustLanded = false;
        }

        // Taps are expected in time order; a full queue forgets its oldest, which a later tap would have replaced anyway.
        public void Tap(double beat)
        {
            int cap = _taps.Length;
            if (_tapCount == cap)
            {
                _tapHead = (_tapHead + 1) % cap;
                _tapCount--;
            }
            _taps[(_tapHead + _tapCount) % cap] = beat;
            _tapCount++;
        }

        public void Step()
        {
            JustLeapt = JustBounced = JustLanded = false;
            if (IsOver) return;

            var c = _c;
            double dt = c.Step;
            double t = _step * dt;
            while (_tapCount > 0 && _taps[_tapHead] <= t + c.TimeEpsilon)
            {
                _pending = _taps[_tapHead];
                _hasPending = true;
                _tapHead = (_tapHead + 1) % _taps.Length;
                _tapCount--;
            }
            if (_grounded && _hasPending && t - _pending <= c.TapBuffer + c.TimeEpsilon)
            {
                _vy = c.JumpVelocity;
                _grounded = false;
                _hasPending = false;
                JustLeapt = true;
            }
            if (_grounded && World.NearLotus(_x))
            {
                _vy = c.LotusVelocity;
                _grounded = false;
                JustBounced = true;
            }
            double g = World.GravityAt(_x);
            double nx = _x + dt;
            double ny;
            if (!_grounded)
            {
                _vy -= g * dt;
                ny = _y + _vy * dt;
                if (_vy <= 0 && World.FloorAt(nx, t + dt, out double f) && ny <= f && f <= _y + c.LandingEpsilon)
                {
                    ny = f;
                    _vy = 0.0;
                    _grounded = true;
                    JustLanded = true;
                }
            }
            else
            {
                if (!World.FloorAt(nx, t + dt, out double f) || f < _y - c.HeightEpsilon)
                {
                    _grounded = false;
                    _vy = 0.0;
                    ny = _y;
                }
                else
                {
                    ny = f <= _y + c.HeightEpsilon ? f : _y;
                }
            }
            _x = nx;
            _y = ny;
            _step++;
            _cause = World.Dead(_x, _y, _step * dt);
            if (_cause != DeathCause.None) return;
            _mask |= World.BlossomsAt(_x, _y);
        }

        // Steps while the next step still ends on or before the given beat; returns the steps taken.
        public int AdvanceTo(double beat)
        {
            int taken = 0;
            while (!IsOver && (_step + 1) * _c.Step <= beat + _c.TimeEpsilon)
            {
                Step();
                taken++;
            }
            return taken;
        }

        public SimSnapshot Snapshot() => new SimSnapshot(_step, _x, _y, _vy, _grounded, _hasPending, _pending, _mask);

        // Queued taps are not part of a snapshot: whoever restores feeds the taps after it again.
        public void Restore(in SimSnapshot s)
        {
            _step = s.Step;
            _x = s.X;
            _y = s.Y;
            _vy = s.Vy;
            _grounded = s.Grounded;
            _hasPending = s.HasPending;
            _pending = s.Pending;
            _mask = s.Mask;
            _cause = DeathCause.None;
            _tapHead = _tapCount = 0;
            JustLeapt = JustBounced = JustLanded = false;
        }

        // Runs to the end from the current state, feeding sortedTaps[from..] as their steps come; record[k] gets the state before step k.
        public RunResult Play(IReadOnlyList<double> sortedTaps, int from = 0, SimSnapshot[] record = null)
        {
            int ti = from;
            int n = sortedTaps.Count;
            double eps = _c.TimeEpsilon;
            while (!IsOver)
            {
                if (record != null) record[_step] = Snapshot();
                double t = _step * _c.Step;
                while (ti < n && sortedTaps[ti] <= t + eps) Tap(sortedTaps[ti++]);
                Step();
            }
            return new RunResult(!IsDead, _x, _cause, _mask, _step);
        }

        public static RunResult Run(World world, IReadOnlyList<double> taps)
        {
            var sorted = new double[taps.Count];
            for (int i = 0; i < sorted.Length; i++) sorted[i] = taps[i];
            Array.Sort(sorted);
            return new Simulation(world).Play(sorted);
        }
    }
}
