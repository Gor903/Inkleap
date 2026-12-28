using System;

namespace Inkleap.Core
{
    [Serializable]
    public sealed class SongClockConfig
    {
        public double ResyncSeconds = 0.03;
        public double StallSeconds = 0.25;

        public static SongClockConfig Reference() => new SongClockConfig();
    }

    // Song seconds from a realtime clock steered by the audio DSP clock; takes its times as arguments so Core stays engine-free.
    public sealed class SongClock
    {
        readonly SongClockConfig _config;
        double _realtimeStart;
        double _dspStart;
        double _drift;
        double _now = double.NegativeInfinity;
        double _lastDsp;
        double _lastDspChangeAt;

        public double Now => _now;
        public bool RealtimeOnly { get; private set; }

        SongClock(SongClockConfig config, double realtimeNow, double dspNow, double leadInSeconds)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            Restart(realtimeNow, dspNow, leadInSeconds);
        }

        // Re-anchors the clock exactly as Begin would, so a run restarts its song without allocating.
        public void Restart(double realtimeNow, double dspNow, double leadInSeconds)
        {
            _realtimeStart = realtimeNow + leadInSeconds;
            _dspStart = dspNow + leadInSeconds;
            _drift = 0;
            _lastDsp = dspNow;
            _lastDspChangeAt = realtimeNow;
            RealtimeOnly = false;
            _now = realtimeNow - _realtimeStart;
        }

        // Song second 0 falls leadInSeconds from now on both clocks, so the time before it is negative.
        public static SongClock Begin(SongClockConfig config, double realtimeNow, double dspNow, double leadInSeconds) =>
            new SongClock(config, realtimeNow, dspNow, leadInSeconds);

        public void Tick(double realtimeNow, double dspNow)
        {
            bool dspMoved = dspNow != _lastDsp;
            if (dspMoved)
            {
                _lastDsp = dspNow;
                _lastDspChangeAt = realtimeNow;
            }
            RealtimeOnly = realtimeNow - _lastDspChangeAt > _config.StallSeconds;

            if (dspMoved)
            {
                double dspSong = dspNow - _dspStart;
                if (Math.Abs(ToSongSeconds(realtimeNow) - dspSong) > _config.ResyncSeconds)
                    _drift = dspSong - (realtimeNow - _realtimeStart);
            }
            _now = Math.Max(_now, ToSongSeconds(realtimeNow));
        }

        // Maps an input timestamp on the realtime timeline to song seconds.
        public double ToSongSeconds(double realtime) => realtime - _realtimeStart + _drift;

        public double GameSeconds(int calibrationMs) => _now - calibrationMs / 1000.0;

        public double GameSeconds(double realtime, int calibrationMs) => ToSongSeconds(realtime) - calibrationMs / 1000.0;
    }
}
