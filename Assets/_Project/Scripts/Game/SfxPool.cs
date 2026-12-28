using UnityEngine;

namespace Inkleap.Game
{
    // A fixed ring of sources, so a tap's sound allocates nothing and cuts the oldest voice when all are busy.
    public sealed class SfxPool : MonoBehaviour
    {
        [SerializeField] int voices = 8;

        AudioSource[] _sources;
        int _next;

        public float Volume { get; set; } = 1f;
        public int PlayCount { get; private set; }

        void Awake() => EnsureSources();

        // Built on first use as well, because an edit-mode object never gets Awake.
        void EnsureSources()
        {
            if (_sources != null) return;
            _sources = new AudioSource[voices];
            for (int i = 0; i < _sources.Length; i++)
            {
                _sources[i] = gameObject.AddComponent<AudioSource>();
                _sources[i].playOnAwake = false;
            }
        }

        public void Play(AudioClip clip, float pitch = 1f)
        {
            if (clip == null || Volume <= 0f) return;
            EnsureSources();
            AudioSource source = _sources[_next];
            _next = (_next + 1) % _sources.Length;
            source.clip = clip;
            source.pitch = pitch;
            source.volume = Volume;
            source.Play();
            PlayCount++;
        }
    }
}
