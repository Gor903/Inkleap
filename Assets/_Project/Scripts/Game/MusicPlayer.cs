using UnityEngine;

namespace Inkleap.Game
{
    // Plays the level's song on the DSP clock so the song start is sample-exact and the run can lock to it.
    [RequireComponent(typeof(AudioSource))]
    public sealed class MusicPlayer : MonoBehaviour
    {
        AudioSource _source;
        IAudioClock _clock;

        public IAudioClock Clock
        {
            get => _clock ??= new UnityAudioClock();
            set => _clock = value;
        }

        public float Volume
        {
            get => Source.volume;
            set => Source.volume = Mathf.Clamp01(value);
        }

        public int TimeSamples => Source.timeSamples;
        public bool IsPlaying => Source.isPlaying;

        AudioSource Source
        {
            get
            {
                if (_source == null)
                {
                    _source = GetComponent<AudioSource>();
                    _source.playOnAwake = false;
                    _source.loop = false;
                }
                return _source;
            }
        }

        // Returns the DSP time song second startSeconds will sound at.
        public double PlayScheduled(AudioClip clip, double leadSeconds, double startSeconds = 0)
        {
            Source.Stop();
            Source.clip = clip;
            Source.timeSamples = Mathf.Clamp((int)(startSeconds * clip.frequency), 0, clip.samples - 1);
            double dspStart = Clock.DspNow + leadSeconds;
            Source.PlayScheduled(dspStart);
            return dspStart;
        }

        public void Pause() => Source.Pause();

        public void Resume() => Source.UnPause();

        public void Stop() => Source.Stop();
    }
}
