using System;
using System.Collections.Generic;

namespace Inkleap.Core
{
    // Piecewise-constant tempo: beats to seconds and back, exact at every change. Time before beat 0 runs at the first tempo.
    public sealed class TempoMap
    {
        const double SecondsPerMinute = 60.0;

        readonly double[] _beats;
        readonly double[] _bpms;
        readonly double[] _seconds;
        readonly (double Beat, double Bpm)[] _changes;

        public IReadOnlyList<(double Beat, double Bpm)> Changes => _changes;

        public TempoMap(IReadOnlyList<(double Beat, double Bpm)> changes)
        {
            if (changes == null || changes.Count == 0 || changes[0].Beat != 0)
                throw new ArgumentException("A tempo map starts with a change at beat 0.", nameof(changes));
            int n = changes.Count;
            _beats = new double[n];
            _bpms = new double[n];
            _seconds = new double[n];
            _changes = new (double, double)[n];
            for (int i = 0; i < n; i++)
            {
                if (changes[i].Bpm <= 0)
                    throw new ArgumentException("Tempo must be positive.", nameof(changes));
                if (i > 0 && changes[i].Beat <= changes[i - 1].Beat)
                    throw new ArgumentException("Tempo changes must be in beat order.", nameof(changes));
                _beats[i] = changes[i].Beat;
                _bpms[i] = changes[i].Bpm;
                _changes[i] = changes[i];
                if (i > 0)
                    _seconds[i] = _seconds[i - 1] + (_beats[i] - _beats[i - 1]) * SecondsPerMinute / _bpms[i - 1];
            }
        }

        public double Bpm(double beat) => _bpms[SegmentOfBeat(beat)];

        public double Seconds(double beat)
        {
            int i = SegmentOfBeat(beat);
            return _seconds[i] + (beat - _beats[i]) * SecondsPerMinute / _bpms[i];
        }

        public double Beat(double seconds)
        {
            int i = 0;
            while (i + 1 < _seconds.Length && _seconds[i + 1] <= seconds) i++;
            return _beats[i] + (seconds - _seconds[i]) * _bpms[i] / SecondsPerMinute;
        }

        int SegmentOfBeat(double beat)
        {
            int i = 0;
            while (i + 1 < _beats.Length && _beats[i + 1] <= beat) i++;
            return i;
        }
    }
}
