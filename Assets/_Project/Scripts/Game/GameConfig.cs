using System;
using Inkleap.Core;
using UnityEngine;

namespace Inkleap.Game
{
    [Serializable]
    public sealed class RunTiming
    {
        public float restartSeconds = 0.8f;
        public float fadeSeconds = 0.3f;
        public float leadSeconds = 0.1f;
        public float offerDelaySeconds = 0.15f;
    }

    [Serializable]
    public sealed class CalibrationRange
    {
        public int minMs = -150;
        public int maxMs = 150;
        public int stepMs = 5;
    }

    // Every look-and-feel number of the run view, in beats, seconds or screen fractions as named.
    [Serializable]
    public sealed class ViewTuning
    {
        public float viewBeats = 13f;
        public float pipBeats = 3.5f;
        public float groundFraction = 0.74f;
        public float liftLow = 2.5f;
        public float liftHigh = 6f;
        public float[] parallax = { 0.1f, 0.25f, 0.45f };
        public float squash = 0.75f;
        public float stretch = 1.25f;
        public float squashSeconds = 0.12f;
        public float bob = 0.04f;
        public float blinkSeconds = 3.2f;
        public int flickCount = 5;
        public int burstCount = 22;
        public float shakeSeconds = 0.15f;
        public float shakeAmount = 0.25f;
        public int trailLength = 24;
        public float plankSeconds = 0.5f;
        public float plankFall = 0.8f;
        public float stampHeight = 2.6f;
        public float stampLow = 1.0f;
        public float stampDown = 0.35f;
        public float stampUp = 0.6f;
    }

    // The one tuning asset; created by the editor step, so a value changes in one place.
    public sealed class GameConfig : ScriptableObject
    {
        public PhysicsConfig physics = PhysicsConfig.Reference();
        public AdPacingConfig adPacing = AdPacingConfig.Reference();
        public RunRules run = RunRules.Reference();
        public RunTiming timing = new RunTiming();
        public SongClockConfig songClock = SongClockConfig.Reference();
        public ViewTuning view = new ViewTuning();
        public int[] trailUnlocks = { 0, 5, 10, 15, 20, 30 };
        public CalibrationRange calibration = new CalibrationRange();
    }
}
