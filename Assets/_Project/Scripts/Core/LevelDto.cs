using System;

namespace Inkleap.Core
{
    // Field names mirror the generated Levels/LNN.json so JsonUtility can fill them; LevelData is the checked form.
    [Serializable]
    public class TempoDto
    {
        public double beat;
        public double bpm;
    }

    [Serializable]
    public class ElementDto
    {
        public string kind;
        public double x;
        public double a;
        public double b;
    }

    [Serializable]
    public class LevelDto
    {
        public int num;
        public string name;
        public double bpm;
        public string adds;
        public double beats;
        public double seconds;
        public TempoDto[] tempo;
        public string[] phrases;
        public ElementDto[] elements;
        public double[] solutionTaps;
        public double[] playTaps;
        public double[] blossomTaps;
        public int tightestWindowMs;
        public int medianWindowMs;
    }
}
