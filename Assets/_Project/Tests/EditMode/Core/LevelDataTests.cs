using Inkleap.Core;
using NUnit.Framework;

namespace Inkleap.Tests.Core
{
    public class LevelDataTests
    {
        // From the generator's printed table: taps per level, tightest and median window in ms.
        static readonly int[] Taps = { 15, 17, 25, 16, 21, 29, 22, 23, 30, 33 };
        static readonly int[] Tightest = { 262, 252, 278, 134, 162, 125, 121, 146, 114, 110 };
        static readonly int[] Median = { 562, 541, 521, 502, 485, 469, 454, 439, 426, 370 };

        static LevelDto Small() => new LevelDto
        {
            num = 3, name = "Small", bpm = 120, adds = "x", beats = 16, seconds = 8,
            tempo = new[] { new TempoDto { beat = 0, bpm = 120 } },
            phrases = new[] { "rest", "t" },
            elements = new[]
            {
                new ElementDto { kind = "thorn", x = 12, a = 0, b = 0 },
                new ElementDto { kind = "block", x = 3, a = 2, b = 1 },
                new ElementDto { kind = "blossom", x = 4, a = 1.75, b = 0 },
            },
            solutionTaps = new[] { 11.75 }, playTaps = new[] { 11.5 }, blossomTaps = new[] { 3.5, 11.5 },
            tightestWindowMs = 300, medianWindowMs = 400,
        };

        [Test]
        public void FromDtoCopiesFieldsAndMapsKinds()
        {
            var level = LevelData.FromDto(Small());
            Assert.AreEqual((3, "Small", "x"), (level.Number, level.Name, level.Adds));
            Assert.AreEqual((120.0, 16.0, 8.0), (level.Bpm, level.Beats, level.Seconds));
            Assert.AreEqual(new[] { "rest", "t" }, level.Phrases);
            Assert.AreEqual(3, level.Elements.Length);
            Assert.AreEqual(ElementKind.Thorn, level.Elements[0].Kind);
            Assert.AreEqual(ElementKind.Block, level.Elements[1].Kind);
            Assert.AreEqual((3.0, 2.0, 1.0), (level.Elements[1].X, level.Elements[1].A, level.Elements[1].B));
            Assert.AreEqual(ElementKind.Blossom, level.Elements[2].Kind);
            Assert.AreEqual(new[] { 11.75 }, level.SolutionTaps);
            Assert.AreEqual(new[] { 11.5 }, level.PlayTaps);
            Assert.AreEqual(new[] { 3.5, 11.5 }, level.BlossomTaps);
            Assert.AreEqual((300, 400), (level.TightestWindowMs, level.MedianWindowMs));
            Assert.AreEqual(4.0, level.Tempo.Seconds(8), 1e-9);
        }

        [Test]
        public void EveryKindNameIsKnown()
        {
            foreach (var name in new[] { "thorn", "gap", "block", "ceil", "plank", "lotus", "wind", "stamp", "fog", "blossom" })
            {
                var dto = Small();
                dto.elements = new[] { new ElementDto { kind = name } };
                Assert.AreEqual(name, LevelData.FromDto(dto).Elements[0].Kind.ToString().ToLowerInvariant());
            }
        }

        [Test]
        public void UnknownKindIsRejected()
        {
            var dto = Small();
            dto.elements = new[] { new ElementDto { kind = "dragon" } };
            Assert.Throws<System.ArgumentException>(() => LevelData.FromDto(dto));
        }

        [Test]
        public void MissingTempoFallsBackToTheBaseBpm()
        {
            var dto = Small();
            dto.tempo = null;
            Assert.AreEqual(4.0, LevelData.FromDto(dto).Tempo.Seconds(8), 1e-9);
        }

        [Test]
        public void DataIsCopiedNotShared()
        {
            var dto = Small();
            var level = LevelData.FromDto(dto);
            dto.solutionTaps[0] = 0;
            Assert.AreEqual(11.75, level.SolutionTaps[0]);
        }

        [Test]
        public void CommittedLevelsMatchTheGeneratorTable()
        {
            for (int n = 1; n <= TestLevels.Count; n++)
            {
                var level = TestLevels.Load(n);
                Assert.AreEqual(n, level.Number);
                Assert.AreEqual(Taps[n - 1], level.SolutionTaps.Length, $"L{n} taps");
                Assert.AreEqual(Taps[n - 1], level.PlayTaps.Length, $"L{n} play taps");
                Assert.AreEqual(Tightest[n - 1], level.TightestWindowMs, $"L{n} tightest");
                Assert.AreEqual(Median[n - 1], level.MedianWindowMs, $"L{n} median");
            }
        }

        [Test]
        public void EveryLevelHasThreeBlossomsInXOrderAndRoundTripsItsDuration()
        {
            for (int n = 1; n <= TestLevels.Count; n++)
            {
                var level = TestLevels.Load(n);
                double last = double.NegativeInfinity;
                int blossoms = 0;
                foreach (var e in level.Elements)
                {
                    if (e.Kind != ElementKind.Blossom) continue;
                    blossoms++;
                    Assert.Greater(e.X, last, $"L{n} blossom order");
                    last = e.X;
                }
                Assert.AreEqual(3, blossoms, $"L{n} blossoms");
                Assert.AreEqual(level.Seconds, System.Math.Round(level.Tempo.Seconds(level.Beats), 1), 1e-9, $"L{n} seconds");
            }
        }

        [Test]
        public void LevelTenKeepsItsTwoTempoChanges()
        {
            var tempo = TestLevels.Load(10).Tempo;
            Assert.AreEqual(136.0, tempo.Bpm(0));
            Assert.AreEqual(144.0, tempo.Bpm(48));
            Assert.AreEqual(152.0, tempo.Bpm(112));
        }
    }
}
