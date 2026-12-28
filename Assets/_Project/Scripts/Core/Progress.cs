namespace Inkleap.Core
{
    // Level progress rules over a save: unlocks, best percent, tries, blossoms.
    public sealed class Progress
    {
        public const int AllBlossomsMask = (1 << LevelBuilder.BlossomsPerLevel) - 1;

        readonly SaveData _data;

        public Progress(SaveData data)
        {
            _data = data;
        }

        public int LevelCount => _data.levels.Length;

        public int TotalBlossoms
        {
            get
            {
                int total = 0;
                foreach (var l in _data.levels) total += Count(l.blossomMask);
                return total;
            }
        }

        public bool IsUnlocked(int level)
        {
            if (level < 0 || level >= LevelCount) return false;
            return level == 0 || _data.levels[level - 1].cleared;
        }

        public bool IsCleared(int level) => _data.levels[level].cleared;
        public bool IsAssisted(int level) => _data.levels[level].assisted;
        public int BestPercent(int level) => _data.levels[level].bestPercent;
        public int Tries(int level) => _data.levels[level].tries;
        public int Blossoms(int level) => Count(_data.levels[level].blossomMask);

        // One finished try that did not clear; countTry false when it was already counted, before an app kill could lose it.
        public void RecordTry(int level, int percent, bool countTry = true)
        {
            var l = _data.levels[level];
            if (countTry) l.tries++;
            if (percent > l.bestPercent) l.bestPercent = percent;
        }

        // Blossoms are kept only here, on a clear; a clean clear removes the assisted mark for good.
        public void RecordClear(int level, int percent, int blossomMask, bool assisted, bool countTry = true)
        {
            var l = _data.levels[level];
            if (countTry) l.tries++;
            bool stayedClean = l.cleared && !l.assisted;
            l.cleared = true;
            l.bestPercent = SaveRules.MaxPercent;
            l.blossomMask |= blossomMask & AllBlossomsMask;
            l.assisted = !stayedClean && assisted;
        }

        static int Count(int mask)
        {
            int n = 0;
            for (; mask != 0; mask &= mask - 1) n++;
            return n;
        }
    }
}
