using System;

namespace Inkleap.Core
{
    // Turns whatever was read from disk into a save the game can trust; anything unreadable becomes defaults.
    public static class SaveRules
    {
        public const int MaxCalibrationMs = 150;
        public const int MaxPercent = 100;

        public static SaveData Normalise(SaveData data, int levelCount)
        {
            if (data == null || data.version != SaveData.CurrentVersion || data.levels == null)
                return Fresh(levelCount);

            var levels = new LevelProgress[levelCount];
            for (int i = 0; i < levelCount; i++)
            {
                var src = i < data.levels.Length ? data.levels[i] : null;
                levels[i] = src == null ? new LevelProgress() : Clean(src);
            }
            data.levels = levels;
            data.calibrationMs = Math.Max(-MaxCalibrationMs, Math.Min(MaxCalibrationMs, data.calibrationMs));
            data.musicVolume = Clamp01(data.musicVolume);
            data.sfxVolume = Clamp01(data.sfxVolume);
            var total = new Progress(data).TotalBlossoms;
            if (data.selectedTrail < 0 || data.selectedTrail >= TrailCatalog.UnlockedCount(total))
                data.selectedTrail = 0;
            return data;
        }

        // Parses with the caller's JSON reader; a throw or a null result is a corrupt file.
        public static SaveData FromJson(string json, int levelCount, Func<string, SaveData> parse)
        {
            try
            {
                return Normalise(string.IsNullOrEmpty(json) ? null : parse(json), levelCount);
            }
            catch (Exception)
            {
                return Fresh(levelCount);
            }
        }

        public static SaveData Fresh(int levelCount)
        {
            var d = new SaveData { levels = new LevelProgress[levelCount] };
            for (int i = 0; i < levelCount; i++) d.levels[i] = new LevelProgress();
            return d;
        }

        static LevelProgress Clean(LevelProgress p)
        {
            p.bestPercent = Math.Max(0, Math.Min(MaxPercent, p.bestPercent));
            p.blossomMask &= Progress.AllBlossomsMask;
            p.tries = Math.Max(0, p.tries);
            if (p.cleared) p.bestPercent = MaxPercent;
            return p;
        }

        static float Clamp01(float v) => float.IsNaN(v) ? 1f : Math.Max(0f, Math.Min(1f, v));
    }
}
