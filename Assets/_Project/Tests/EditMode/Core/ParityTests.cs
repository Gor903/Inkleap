using System.Collections.Generic;
using System.Linq;
using Inkleap.Core;
using NUnit.Framework;

namespace Inkleap.Tests.Core
{
    public class ParityTests
    {
        const double XTolerance = 1e-9;

        // The reference spells causes the way levels.py prints them.
        static readonly Dictionary<string, DeathCause> Causes = new Dictionary<string, DeathCause>
        {
            { "", DeathCause.None },
            { "thorn", DeathCause.Thorn },
            { "block side", DeathCause.BlockSide },
            { "hanging thorn", DeathCause.HangingThorn },
            { "stamp", DeathCause.Stamp },
            { "fell", DeathCause.Fell },
        };

        [Test]
        public void EveryFixtureCaseMatchesTheReference()
        {
            var cases = ParityFixture.Load();
            Assert.GreaterOrEqual(cases.Length, TestLevels.Count * 150);
            var worlds = Enumerable.Range(1, TestLevels.Count)
                .Select(n => new World(TestLevels.Load(n), PhysicsConfig.Reference())).ToArray();
            var levelsSeen = new HashSet<int>();
            var mismatches = new List<string>();
            foreach (var c in cases)
            {
                levelsSeen.Add(c.level);
                var r = Simulation.Run(worlds[c.level - 1], c.taps);
                var want = Causes[c.cause ?? ""];
                if (r.Alive != c.alive || r.Cause != want || System.Math.Abs(r.X - c.x) > XTolerance || r.Mask != c.mask)
                    mismatches.Add($"L{c.level} {c.label}: got ({r.Alive}, {r.Cause}, {r.X:R}, {r.Mask}) " +
                                   $"want ({c.alive}, {want}, {c.x:R}, {c.mask})");
            }
            Assert.AreEqual(TestLevels.Count, levelsSeen.Count);
            Assert.IsEmpty(mismatches, string.Join("\n", mismatches.Take(20)));
        }
    }
}
