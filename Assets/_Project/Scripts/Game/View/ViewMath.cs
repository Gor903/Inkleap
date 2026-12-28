using System.Collections.Generic;
using Inkleap.Core;

namespace Inkleap.Game
{
    public enum PlankPhase { Solid, Shake, Drop, Gone }

    public readonly struct BeatSpan
    {
        public readonly double A, B;

        public BeatSpan(double a, double b)
        {
            A = a;
            B = b;
        }
    }

    // The frame-free arithmetic of the run view: camera, spawn window and element animation curves (concept scene.py).
    public static class ViewMath
    {
        public static double CameraX(double beat, ViewTuning v) => 0;

        public static double Lift(double y, ViewTuning v) => 0;

        public static float OrthoSize(ViewTuning v, float aspect) => 0;

        public static float CentreY(ViewTuning v, float aspect, double lift) => 0;

        public static BeatSpan Window(double cameraX, ViewTuning v) => default;

        public static bool Visible(BeatSpan item, BeatSpan window) => false;

        public static BeatSpan Extent(in Element e) => default;

        public static List<BeatSpan> GroundSpans(IReadOnlyList<Element> elements, double beats) => new List<BeatSpan>();

        public static int MaxConcurrent(IReadOnlyList<BeatSpan> items, ViewTuning v) => 0;

        public static PlankPhase Plank(double fall, double t, ViewTuning v, out double k)
        {
            k = 0;
            return PlankPhase.Gone;
        }

        public static double StampBottom(double down, double t, ViewTuning v, double press) => 0;

        public static float StampShadowAlpha(double down, double t, ViewTuning v) => 0;
    }
}
