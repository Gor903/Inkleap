using System;
using System.Collections.Generic;

namespace Inkleap.Core
{
    // Release checks a committed level must pass; returns what failed, empty when the level is fine.
    public static class LevelGate
    {
        public const int MinWindowMs = 100;
        public const int RequiredBlossomMask = (1 << LevelBuilder.BlossomsPerLevel) - 1;
        public const double TimingGrid = 0.25;
        const double GridTolerance = 1e-9;

        public static List<string> Check(LevelData level, PhysicsConfig physics = null, SolverConfig solver = null)
        {
            var pc = physics ?? PhysicsConfig.Reference();
            var failures = new List<string>();
            var world = new World(level, pc);

            if (!Simulation.Run(world, level.SolutionTaps).Alive) failures.Add("solutionTaps do not clear");
            if (!Simulation.Run(world, level.PlayTaps).Alive) failures.Add("playTaps do not clear");

            var windows = TapWindows.Measure(world, level.SolutionTaps, solver);
            int tightest = TapWindows.Tightest(windows, level.Tempo);
            int median = TapWindows.Median(windows, level.Tempo);
            if (tightest < MinWindowMs) failures.Add($"tightest window {tightest} ms < {MinWindowMs} ms");
            if (tightest != level.TightestWindowMs) failures.Add($"tightest window {tightest} ms, level says {level.TightestWindowMs}");
            if (median != level.MedianWindowMs) failures.Add($"median window {median} ms, level says {level.MedianWindowMs}");

            if (world.BlossomCount != LevelBuilder.BlossomsPerLevel)
                failures.Add($"{world.BlossomCount} blossoms, want {LevelBuilder.BlossomsPerLevel}");
            var picked = Simulation.Run(world, level.BlossomTaps);
            if (!picked.Alive || picked.Mask != RequiredBlossomMask)
                failures.Add($"blossomTaps: alive {picked.Alive}, mask {picked.Mask}, want {RequiredBlossomMask}");

            foreach (var e in level.Elements)
            {
                if (e.Kind == ElementKind.Plank && !NeverFalls(e)) OnGrid(failures, "plank fall", e.B);
                if (e.Kind == ElementKind.Stamp) OnGrid(failures, "stamp down", e.B);
            }
            if (level.Beats != level.Phrases.Length * PhraseLibrary.PhraseBeats)
                failures.Add($"{level.Beats} beats is not {level.Phrases.Length} phrases of {PhraseLibrary.PhraseBeats}");
            for (int i = 0; i < level.Phrases.Length; i++) OnGrid(failures, "phrase start", i * PhraseLibrary.PhraseBeats);
            foreach (var (beat, _) in level.Tempo.Changes) OnGrid(failures, "tempo change", beat);
            OnGrid(failures, "level length", level.Beats);
            return failures;
        }

        // A plank that stays is written as falling NeverFalls beats after its phrase starts.
        static bool NeverFalls(Element plank) =>
            plank.B - Math.Floor(plank.X / PhraseLibrary.PhraseBeats) * PhraseLibrary.PhraseBeats >= PhraseLibrary.NeverFalls;

        static void OnGrid(List<string> failures, string what, double beat)
        {
            double k = beat / TimingGrid;
            if (Math.Abs(k - Math.Round(k)) > GridTolerance) failures.Add($"{what} at beat {beat} is off the quarter-beat grid");
        }
    }
}
