using UnityEditor;
using UnityEngine;

namespace Inkleap.Editor
{
    // Tracks stream compressed so ten 80 s files cost no memory; effects decode on load so a tap never waits on a decoder.
    public sealed class AudioImportRules : AssetPostprocessor
    {
        public const string MusicDir = "Assets/_Project/Audio/Music/";
        public const string SfxDir = "Assets/_Project/Audio/Sfx/";
        public const float VorbisQuality = 0.4f;

        public override uint GetVersion() => 1;

        void OnPreprocessAudio()
        {
            var importer = (AudioImporter)assetImporter;
            if (assetPath.StartsWith(MusicDir)) Apply(importer, AudioClipLoadType.Streaming);
            else if (assetPath.StartsWith(SfxDir)) Apply(importer, AudioClipLoadType.DecompressOnLoad);
        }

        static void Apply(AudioImporter importer, AudioClipLoadType load)
        {
            importer.forceToMono = true;
            importer.loadInBackground = false;
            importer.ambisonic = false;
            var settings = importer.defaultSampleSettings;
            settings.loadType = load;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = VorbisQuality;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
        }
    }
}
