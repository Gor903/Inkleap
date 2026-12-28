using System;

namespace Inkleap.Core
{
    [Serializable]
    public sealed class LevelProgress
    {
        public int bestPercent;
        public bool cleared;
        public int blossomMask;
        public int tries;
        public bool assisted;
    }

    // Plain public fields so the game's JSON layer can read and write it; Core stays engine-free.
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public LevelProgress[] levels = new LevelProgress[0];
        public int selectedTrail;
        public bool adsRemoved;
        public float musicVolume = 1f;
        public float sfxVolume = 1f;
        public bool haptics = true;
        public int calibrationMs;
    }
}
