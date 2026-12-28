using UnityEngine;

namespace Inkleap.Game
{
    // Pip between simulation steps: interpolated position, stretch on a leap, squash on landing, a bob on the beat and a blink.
    public sealed class PipView : MonoBehaviour
    {
        ViewContext _ctx;
        SpritePart _body;
        Sprite _open, _blink;
        Color _openTint, _blinkTint;
        float _squashFrom = 1f;
        float _squashAge;
        float _blinkClock;

        public Vector2 Centre { get; private set; }
        public Vector2 Scale { get; private set; } = Vector2.one;
        public bool Blinking { get; private set; }

        public void Setup(ViewContext ctx)
        {
            _ctx = ctx;
            _body = new SpritePart(ctx, transform, SpriteKeys.Pip, ViewLayout.OrderPip);
            _open = Get(SpriteKeys.Pip, out _openTint);
            _blink = Get(SpriteKeys.PipBlink, out _blinkTint);
            ResetPose();
        }

        Sprite Get(string key, out Color tint)
        {
            if (_ctx.Sprites != null) return _ctx.Sprites.Get(key, out tint);
            tint = Palette.Fallback(key);
            return SpriteLibrary.White;
        }

        public void ResetPose()
        {
            _squashFrom = 1f;
            _squashAge = _ctx.View.squashSeconds;
            _blinkClock = 0f;
        }

        public void Stretch() => StartSquash(_ctx.View.stretch);

        public void Squash() => StartSquash(_ctx.View.squash);

        void StartSquash(float from)
        {
            _squashFrom = from;
            _squashAge = 0f;
        }

        public void Sync(RunController run, float deltaSeconds)
        {
            bool visible = run.State != RunState.Idle && run.State != RunState.Dead;
            _body.Show(visible);
            if (!visible) return;

            var v = _ctx.View;
            _squashAge += deltaSeconds;
            float k = v.squashSeconds > 0f ? Mathf.Clamp01(_squashAge / v.squashSeconds) : 1f;
            float sy = Mathf.Lerp(_squashFrom, 1f, k);
            float sx = 1f / sy;

            float x = (float)run.RenderX, y = (float)run.RenderY;
            if (run.Sim.Grounded) y += v.bob * Mathf.Abs(Mathf.Sin(Mathf.PI * (float)run.RenderX));

            if (run.State == RunState.Running) _blinkClock += deltaSeconds;
            if (_blinkClock >= v.blinkSeconds + v.blinkHoldSeconds) _blinkClock = 0f;
            Blinking = _blinkClock >= v.blinkSeconds;
            if (Blinking) _body.SetSprite(_blink, _blinkTint);
            else _body.SetSprite(_open, _openTint);

            // Squash keeps the feet (the sprite's pivot) on the floor, so the centre moves with the height.
            float w = ViewLayout.PipBand * sx, h = ViewLayout.PipBand * sy;
            Centre = new Vector2(x, y + (0.5f - _body.Pivot.y) * h);
            Scale = new Vector2(sx, sy);
            _body.Place(Centre, new Vector2(w, h));
        }
    }
}
