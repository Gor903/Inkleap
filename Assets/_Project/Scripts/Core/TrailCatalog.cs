using System.Collections.Generic;

namespace Inkleap.Core
{
    public readonly struct Trail
    {
        public string Id { get; }
        public string Name { get; }
        public int RequiredBlossoms { get; }

        public Trail(string id, string name, int requiredBlossoms)
        {
            Id = id;
            Name = name;
            RequiredBlossoms = requiredBlossoms;
        }
    }

    // Cosmetic only: nothing in the simulation reads a trail.
    public static class TrailCatalog
    {
        public static readonly IReadOnlyList<Trail> All = new[]
        {
            new Trail("sumi", "Sumi grey", 0),
            new Trail("ribbon", "Red ribbon", 5),
            new Trail("petals", "Cherry petals", 10),
            new Trail("dots", "Splash dots", 15),
            new Trail("gold", "Gold leaf", 20),
            new Trail("double", "Double stroke", 30),
        };

        public static int UnlockedCount(int totalBlossoms)
        {
            int n = 0;
            foreach (var t in All)
                if (totalBlossoms >= t.RequiredBlossoms) n++;
            return n;
        }

        public static bool IsUnlocked(int trailIndex, int totalBlossoms) =>
            trailIndex >= 0 && trailIndex < All.Count && totalBlossoms >= All[trailIndex].RequiredBlossoms;
    }
}
