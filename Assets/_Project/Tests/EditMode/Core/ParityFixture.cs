using System;
using System.IO;
using UnityEngine;

namespace Inkleap.Tests.Core
{
    [Serializable]
    public class ParityCase
    {
        public int level;
        public string label;
        public double[] taps;
        public bool alive;
        public string cause;
        public double x;
        public int mask;
    }

    [Serializable]
    public class ParityFile
    {
        public ParityCase[] cases;
    }

    // Tap vectors run through tools/levelgen/levels.py, with the outcome the reference produced.
    public static class ParityFixture
    {
        public static string Path =>
            System.IO.Path.Combine(Application.dataPath, "_Project", "Tests", "EditMode", "Fixtures", "parity.json");

        public static ParityCase[] Load() => JsonUtility.FromJson<ParityFile>(File.ReadAllText(Path)).cases;
    }
}
