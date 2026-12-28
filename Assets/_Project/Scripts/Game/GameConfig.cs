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
        public float[] parallax = { 0.15f, 0.35f, 0.55f };
        public float squash = 0.75f;
        public float stretch = 1.25f;
        public float squashSeconds = 0.12f;
        public float bob = 0.04f;
        public float blinkSeconds = 3.2f;
        public int flickCount = 5;
        public int burstCount = 22;
        public float shakeSeconds = 0.15f;
        public float shakeAmount = 0.25f;
        public int trailLength = 19;
        public float plankSeconds = 0.5f;
        public float plankFall = 0.8f;
        public float stampHeight = 2.6f;
        public float stampLow = 1.0f;
        public float stampDown = 0.35f;
        public float stampUp = 0.6f;
        public float spawnMargin = 2f;
        public float plankShakeAmount = 0.02f;
        public float plankShakeRate = 60f;
        public float plankDropDepth = 3f;
        public float plankCrackBeats = 4f;
        public float stampShadowMin = 0.16f;
        public float stampShadowMax = 0.63f;
        public float stampShadowBeats = 2f;
        public int gustCount = 6;
        public float gustWobble = 0.12f;
        public float gustRate = 2f;
        public float kiteBob = 0.1f;
        public float kiteRate = 3f;
        public float blossomBob = 0.1f;
        public float blossomRate = 3f;
        public float rippleRate = 1f;
        public float rippleGrow = 0.12f;
        public float blinkHoldSeconds = 0.12f;
        // One simulation step: the concept trail is the last 19 steps of Pip's trace.
        public float trailSpacing = 1f / 32;
        public float dropletSeconds = 0.45f;
        public float flickSpeed = 2.5f;
        public float burstSpeed = 4f;
        public float fxGravity = 9f;
        public float landRippleSeconds = 0.35f;
        public float blotAlpha = 0.25f;
        public float deathFadeAlpha = 0.6f;
    }

    // Screen timings and feedback strengths; layout lives with the scene builder.
    [Serializable]
    public sealed class UiTuning
    {
        public float tryBannerSeconds = 0.9f;
        public float captionSeconds = 3f;
        public float sealSlamSeconds = 0.25f;
        public float sealSlamScale = 2.2f;
        public long deathBuzzMs = 40;
        public int deathBuzzAmplitude = 180;
        public int targetFrameRate = 60;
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
        public UiTuning ui = new UiTuning();
    }
}
