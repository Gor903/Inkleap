using System.Linq;
using Inkleap.Core;
using NUnit.Framework;

namespace Inkleap.Tests.Core
{
    public class BuilderTests
    {
        static readonly int[] Levels = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };

        static double[] BlossomXs(LevelLayout l) => l.Elements.Where(e => e.Kind == ElementKind.Blossom).Select(e => e.X).ToArray();

        [TestCaseSource(nameof(Levels))]
        public void BuildingTheCommittedPhrasesGivesTheCommittedElements(int n)
        {
            var level = TestLevels.Load(n);
            var built = LevelBuilder.Build(level.Phrases);
            Assert.AreEqual(level.Beats, built.Beats);
            Assert.AreEqual(level.Elements.Length, built.Elements.Length);
            for (int i = 0; i < built.Elements.Length; i++)
            {
                var (want, got) = (level.Elements[i], built.Elements[i]);
                Assert.AreEqual((want.Kind, want.X, want.A, want.B), (got.Kind, got.X, got.A, got.B), $"L{n} element {i}");
            }
        }

        [Test]
        public void PhraseBlossomsAreTrimmedToThreeInOrder()
        {
            var phrases = Enumerable.Repeat(new[] { "rest", "wind" }, 5).SelectMany(p => p).ToArray();
            CollectionAssert.AreEqual(new[] { 12.5, 28.5, 44.5 }, BlossomXs(LevelBuilder.Build(phrases, new int[0])));
        }

        [Test]
        public void ARestBlossomSitsMidPhrase()
        {
            var built = LevelBuilder.Build(new[] { "rest", "rest", "rest" }, new[] { 2 });
            Assert.AreEqual(24.0, built.Beats);
            Assert.AreEqual(1, built.Elements.Length);
            var b = built.Elements[0];
            Assert.AreEqual((ElementKind.Blossom, 20.0, 1.75), (b.Kind, b.X, b.A));
        }

        [Test]
        public void PlankAndStampBeatsBecomeAbsolute()
        {
            var built = LevelBuilder.Build(new[] { "rest", "bridge", "stamp" }, new int[0]);
            var falling = built.Elements.First(e => e.Kind == ElementKind.Plank && e.X == 10.0);
            Assert.AreEqual((1.0, 9.5), (falling.A, falling.B));
            var stamp = built.Elements.Single(e => e.Kind == ElementKind.Stamp);
            Assert.AreEqual((19.0, 1.0, 19.0), (stamp.X, stamp.A, stamp.B));
        }

        [Test]
        public void EveryCommittedPhraseIsInTheLibrary()
        {
            foreach (int n in Levels)
                foreach (var p in TestLevels.Load(n).Phrases)
                    Assert.IsTrue(PhraseLibrary.Contains(p), $"L{n} phrase {p}");
            Assert.Throws<System.ArgumentException>(() => LevelBuilder.Build(new[] { "dragon" }, new int[0]));
        }
    }
}
