using Inkleap.Tests.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Inkleap.Tests.Assets
{
    public class AudioAssetTests
    {
        const string MusicDir = "Assets/_Project/Audio/Music/";
        const string SfxDir = "Assets/_Project/Audio/Sfx/";
        const double TailSeconds = 2.0;
        const double LengthTolerance = 0.05;
        const float MaxEffectSeconds = 1.6f;
        const int SampleRate = 44100;
        static readonly int[] Levels = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
        static readonly string[] Effects = { "leap", "land", "splash", "stamp" };

        [TestCaseSource(nameof(Levels))]
        public void TrackLastsTheLevelPlusItsTail(int n)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{MusicDir}L{n:00}.ogg");
            Assert.IsNotNull(clip, "missing track");
            Assert.AreEqual(TestLevels.Dto(n).seconds + TailSeconds, clip.length, LengthTolerance);
            Assert.AreEqual(SampleRate, clip.frequency);
            Assert.AreEqual(1, clip.channels);
        }

        [TestCaseSource(nameof(Levels))]
        public void TracksStreamFromDisk(int n)
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath($"{MusicDir}L{n:00}.ogg");
            Assert.AreEqual(AudioClipLoadType.Streaming, importer.defaultSampleSettings.loadType);
            Assert.AreEqual(AudioCompressionFormat.Vorbis, importer.defaultSampleSettings.compressionFormat);
            Assert.IsTrue(importer.forceToMono);
        }

        [TestCaseSource(nameof(Effects))]
        public void EffectsAreShortAndDecodedOnLoad(string name)
        {
            var path = $"{SfxDir}{name}.ogg";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            Assert.IsNotNull(clip, "missing effect");
            Assert.Less(clip.length, MaxEffectSeconds);
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            Assert.AreEqual(AudioClipLoadType.DecompressOnLoad, importer.defaultSampleSettings.loadType);
            Assert.IsTrue(importer.forceToMono);
        }
    }
}
