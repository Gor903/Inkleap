using System;
using System.Collections.Generic;

namespace Inkleap.Core
{
    public sealed class LevelLayout
    {
        public Element[] Elements { get; }
        public double Beats { get; }

        public LevelLayout(Element[] elements, double beats)
        {
            Elements = elements;
            Beats = beats;
        }

        public World World(PhysicsConfig config) => new World(Elements, Beats, config);
    }

    // Phrases to absolute elements the way levels.py build and the generator's blossom placement do it.
    public static class LevelBuilder
    {
        public const int BlossomsPerLevel = 3;
        public const double RestBlossomOffset = 4;
        public const double RestBlossomHeight = 1.75;
        public const string RestPhrase = "rest";
        public const double BlossomTapGrid = 1.0 / 8;
        public const double BlossomTapReach = 5.0;

        // Phrase blossoms are kept in phrase order up to three; blossomRest phrases get one mid-phrase.
        public static LevelLayout Build(IReadOnlyList<string> phrases, ICollection<int> blossomRest)
        {
            var kept = new HashSet<int>();
            for (int i = 0; i < phrases.Count && kept.Count < BlossomsPerLevel; i++)
                if (PhraseLibrary.HasBlossom(phrases[i])) kept.Add(i);

            var els = new List<Element>();
            double x = 0.0;
            for (int i = 0; i < phrases.Count; i++)
            {
                if (blossomRest != null && blossomRest.Contains(i))
                    els.Add(new Element(ElementKind.Blossom, x + RestBlossomOffset, RestBlossomHeight, 0));
                foreach (var e in PhraseLibrary.Get(phrases[i]))
                {
                    if (e.Kind == ElementKind.Blossom && !kept.Contains(i)) continue;
                    bool timed = e.Kind == ElementKind.Plank || e.Kind == ElementKind.Stamp;
                    els.Add(new Element(e.Kind, e.X + x, e.A, timed ? e.B + x : e.B));
                }
                x += PhraseLibrary.PhraseBeats;
            }
            return new LevelLayout(els.ToArray(), x);
        }

        // The generator's full placement: the missing blossoms go to reachable rest phrases (not the first), spread out.
        public static LevelLayout Build(IReadOnlyList<string> phrases, PhysicsConfig physics = null, SolverConfig solver = null)
        {
            var pc = physics ?? PhysicsConfig.Reference();
            var sc = solver ?? SolverConfig.Reference();
            int phraseBlossoms = 0;
            foreach (var p in phrases)
                if (PhraseLibrary.HasBlossom(p)) phraseBlossoms++;
            int need = BlossomsPerLevel - Math.Min(phraseBlossoms, BlossomsPerLevel);
            var plain = Build(phrases, (ICollection<int>)null);
            if (need <= 0) return plain;

            var world = plain.World(pc);
            var solution = Solver.Solve(world, sc) ?? throw new InvalidOperationException("The phrases do not clear.");
            var centred = TapWindows.Centred(TapWindows.Measure(world, solution, sc));
            var play = Simulation.Run(world, centred).Alive ? centred : solution;

            var reachable = new List<int>();
            for (int i = 1; i < phrases.Count; i++)
            {
                if (phrases[i] != RestPhrase) continue;
                var layout = Build(phrases, new[] { i });
                if (Reachable(layout, i, play, pc)) reachable.Add(i);
            }
            if (reachable.Count < need)
                throw new InvalidOperationException($"Only {reachable.Count} reachable rest blossoms, need {need}.");
            var chosen = new int[need];
            for (int j = 0; j < need; j++) chosen[j] = reachable[(int)((j + 0.5) * reachable.Count / need)];
            return Build(phrases, chosen);
        }

        // One extra eighth-beat tap, up to the reach before the blossom, keeps Pip alive and picks it.
        static bool Reachable(LevelLayout layout, int phrase, double[] play, PhysicsConfig pc)
        {
            double bx = phrase * PhraseLibrary.PhraseBeats + RestBlossomOffset;
            int bit = 0;
            foreach (var e in layout.Elements)
            {
                if (e.Kind != ElementKind.Blossom) continue;
                if (e.X == bx) break;
                bit++;
            }
            var world = layout.World(pc);
            var taps = new double[play.Length + 1];
            double lo = Math.Max(0.0, bx - BlossomTapReach);
            for (long k = (long)Math.Ceiling(lo / BlossomTapGrid); k * BlossomTapGrid <= bx + pc.TimeEpsilon; k++)
            {
                Array.Copy(play, taps, play.Length);
                taps[play.Length] = k * BlossomTapGrid;
                var r = Simulation.Run(world, taps);
                if (r.Alive && (r.Mask >> bit & 1) == 1) return true;
            }
            return false;
        }
    }
}
