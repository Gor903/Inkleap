using UnityEngine;

namespace Inkleap.Game
{
    // The two clocks the song clock needs, behind a seam so a test can drive them.
    public interface IAudioClock
    {
        double RealtimeNow { get; }
        double DspNow { get; }
    }

    public sealed class UnityAudioClock : IAudioClock
    {
        public double RealtimeNow => Time.realtimeSinceStartupAsDouble;
        public double DspNow => AudioSettings.dspTime;
    }
}
