using UnityEngine;

namespace Inkleap.Game
{
    // Concept ink.trail: a short smear of small bristle dots behind Pip, one sample per simulation step, Pip red fading with age into the chosen trail's tint.
    public sealed class TrailView : MonoBehaviour
    {
        ViewContext _ctx;
        SpritePart[] _dots;
        Vector2[] _points;
        int[] _serials;
        int _head;
        int _count;
        int _serial;
        float _lastX;
        Vector2 _prev;
        bool _sampled;
        Color _tint = Palette.Ink3;

        public int Count => _count;
        public Color Tint => _tint;

        static int Bristles => ViewLayout.TrailBristles.Length;

        public void Setup(ViewContext ctx)
        {
            _ctx = ctx;
            int n = Mathf.Max(1, ctx.View.trailLength);
            _points = new Vector2[n];
            _serials = new int[n];
            _dots = new SpritePart[n * Bristles];
            for (int i = 0; i < _dots.Length; i++)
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
            _sampled = false;
            if (_dots == null) return;
            for (int i = 0; i < _dots.Length; i++) _dots[i].Show(false);
        }

        public void Sync(RunController run)
        {
            var now = new Vector2((float)run.RenderX, (float)run.RenderY + ViewLayout.TrailLift);
            if (run.State == RunState.Running) Sample(now);
            int n = _points.Length;
            for (int i = 0; i < n; i++)
            {
                // i = 0 is the newest point.
                int slot = (_head - 1 - i + n) % n;
                float age = (float)i / n;
                float radius = ViewMath.TrailInkRadius(ViewLayout.TrailRadius, age);
                float size = ViewMath.TrailBristleDiameter(radius) / ViewLayout.TrailDotFill;
                Color colour = ViewMath.TrailColour(_tint, age);
                for (int b = 0; b < Bristles; b++)
                {
                    var dot = _dots[i * Bristles + b];
                    bool shown = i < _count && ViewMath.TrailBristleShown(age, ViewMath.Noise(_serials[slot], b));
                    dot.Show(shown);
                    if (!shown) continue;
                    dot.Place(_points[slot] + new Vector2(0f, ViewLayout.TrailBristles[b] * radius), new Vector2(size, size));
                    dot.Colour(colour);
                }
            }
        }

        // Samples between frames are laid on the step grid along the straight line from the last frame, as the trace would have them.
        void Sample(Vector2 now)
        {
            float spacing = _ctx.View.trailSpacing;
            if (!_sampled || now.x < _lastX)
            {
                Push(now);
                _lastX = now.x;
                _prev = now;
                _sampled = true;
                return;
            }
            int due = ViewMath.TrailSamplesDue(_lastX, now.x, spacing);
            float dx = now.x - _prev.x;
            for (int j = Mathf.Max(1, due - _points.Length + 1); j <= due; j++)
            {
                float x = _lastX + j * spacing;
                float f = dx > 0f ? Mathf.Clamp01((x - _prev.x) / dx) : 1f;
                Push(new Vector2(x, Mathf.Lerp(_prev.y, now.y, f)));
            }
            _lastX += due * spacing;
            _prev = now;
        }

        void Push(Vector2 p)
        {
            _points[_head] = p;
            _serials[_head] = _serial++;
            _head = (_head + 1) % _points.Length;
            if (_count < _points.Length) _count++;
        }
    }
}
