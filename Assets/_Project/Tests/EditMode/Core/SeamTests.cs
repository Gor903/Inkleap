using System.Collections.Generic;
using Inkleap.Core;
using NUnit.Framework;

namespace Inkleap.Tests.Core
{
    public class SeamTests
    {
        const int ReferencePairs = 145;

        // Any two phrases that meet in a level must clear back to back, framed by rests.
        [Test]
        public void EveryAdjacentPhrasePairClearsBetweenRests()
        {
            var pairs = new List<(string, string)>();
            for (int n = 1; n <= TestLevels.Count; n++)
            {
                var ph = TestLevels.Load(n).Phrases;
                for (int i = 0; i + 1 < ph.Length; i++)
                    if (!pairs.Contains((ph[i], ph[i + 1]))) pairs.Add((ph[i], ph[i + 1]));
            }
            Assert.AreEqual(ReferencePairs, pairs.Count);
            var stuck = new List<string>();
            foreach (var (a, b) in pairs)
            {
                var layout = LevelBuilder.Build(new[] { LevelBuilder.RestPhrase, a, b, LevelBuilder.RestPhrase }, new int[0]);
                Assert.AreEqual(4 * PhraseLibrary.PhraseBeats, layout.Beats);
                if (Solver.Solve(layout.World(PhysicsConfig.Reference())) == null) stuck.Add($"{a}+{b}");
            }
            Assert.IsEmpty(stuck, string.Join(", ", stuck));
        }
    }
}
