using UnityEngine;

namespace Inkleap.Game
{
    // Ink dots left behind Pip at fixed beat spacing, fading with age, in the chosen trail's tint.
    public sealed class TrailView : MonoBehaviour
    {
        ViewContext _ctx;
        SpritePart[] _dots;
        Vector2[] _points;
        int _head;
        int _count;
        double _nextSample;
        Color _tint = Palette.Ink3;

        public int Count => _count;
        public Color Tint => _tint;

        public void Setup(ViewContext ctx)
        {
            _ctx = ctx;
            int n = Mathf.Max(1, ctx.View.trailLength);
            _dots = new SpritePart[n];
            _points = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                _dots[i] = new SpritePart(ctx, transform, SpriteKeys.TrailDot, ViewLayout.OrderTrail);
                _dots[i].Show(false);
            }
            Clear();
        }

        public void SetTint(Color tint) => _tint = tint;

        public void Clear()
        {
            _head = 0;
            _count = 0;
            _nextSample = double.NegativeInfinity;
            if (_dots == null) return;
            for (int i = 0; i < _dots.Length; i++) _dots[i].Show(false);
        }

        public void Sync(RunController run)
        {
            if (run.State == RunState.Running && run.RenderX >= _nextSample)
            {
                _points[_head] = new Vector2((float)run.RenderX, (float)run.RenderY + ViewLayout.TrailLift);
                _head = (_head + 1) % _points.Length;
                if (_count < _points.Length) _count++;
                _nextSample = run.RenderX + _ctx.View.trailSpacing;
            }
            int n = _points.Length;
            for (int i = 0; i < n; i++)
            {
                var dot = _dots[i];
                if (i >= _count)
                {
                    dot.Show(false);
                    continue;
                }
                // i = 0 is the newest point.
                Vector2 p = _points[(_head - 1 - i + n) % n];
                float age = (float)i / n;
                float size = ViewLayout.TrailDotSize * (1f - ViewLayout.TrailShrink * age);
                dot.Show(true);
                dot.Place(p, new Vector2(size, size));
                Color c = _tint;
                c.a *= 1f - age;
                dot.Colour(c);
            }
        }
    }
}
