using UnityEngine;

namespace Inkleap.Game
{
    // Pooled ink effects: droplets flicked on a leap, a ripple on landing, the death burst and blot, and the camera shake.
    public sealed class FxPool : MonoBehaviour
    {
        const int LandRipples = 4;
        const int FlicksInFlight = 4;
        const float FlickSpreadMin = 0.5f;
        const float FlickLiftMin = 0.3f;
        const float BurstSpeedMin = 0.4f;
        const float RippleStart = 0.4f;

        struct Droplet
        {
            public Vector2 Position, Velocity;
            public float Age;
            public bool Alive;
        }

        struct Ring
        {
            public Vector2 Position;
            public float Age;
            public bool Alive;
        }

        ViewContext _ctx;
        SpritePart[] _dropletParts;
        Droplet[] _droplets;
        int _nextDroplet;
        SpritePart[] _ringParts;
        Ring[] _rings;
        int _nextRing;
        SpritePart _blot;
        float _blotAge;
        bool _hasBlot;
        float _shakeLeft;
        int _noise;

        public Vector2 ShakeOffset { get; private set; }
        public bool HasBlot => _hasBlot;
        public Vector2 BlotPosition { get; private set; }
        public int LiveDroplets { get; private set; }

        public void Setup(ViewContext ctx)
        {
            _ctx = ctx;
            var v = ctx.View;
            int n = Mathf.Max(1, v.burstCount + v.flickCount * FlicksInFlight);
            _droplets = new Droplet[n];
            _dropletParts = new SpritePart[n];
            for (int i = 0; i < n; i++)
            {
                _dropletParts[i] = new SpritePart(ctx, transform, SpriteKeys.Droplet, ViewLayout.OrderFx);
                _dropletParts[i].Show(false);
            }
            _rings = new Ring[LandRipples];
            _ringParts = new SpritePart[LandRipples];
            for (int i = 0; i < LandRipples; i++)
            {
                _ringParts[i] = new SpritePart(ctx, transform, SpriteKeys.RingLand, ViewLayout.OrderFx);
                _ringParts[i].Show(false);
            }
            _blot = new SpritePart(ctx, transform, SpriteKeys.Splat, ViewLayout.OrderBlot);
            _blot.Show(false);
        }

        public void Flick(Vector2 feet)
        {
            var v = _ctx.View;
            for (int i = 0; i < v.flickCount; i++)
            {
                float back = Mathf.Lerp(FlickSpreadMin, 1f, Next()) * v.flickSpeed;
                float up = Mathf.Lerp(FlickLiftMin, 1f, Next()) * v.flickSpeed;
                Spawn(feet, new Vector2(-back, up));
            }
        }

        public void Burst(Vector2 centre)
        {
            var v = _ctx.View;
            for (int i = 0; i < v.burstCount; i++)
            {
                float angle = Next() * Mathf.PI * 2f;
                float speed = Mathf.Lerp(BurstSpeedMin, 1f, Next()) * v.burstSpeed;
                Spawn(centre, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed);
            }
        }

        public void Ripple(Vector2 at)
        {
            _rings[_nextRing] = new Ring { Position = at, Age = 0f, Alive = true };
            _nextRing = (_nextRing + 1) % _rings.Length;
        }

        // The splat starts dark and settles to a faint mark that stays until the next death.
        public void Blot(Vector2 at)
        {
            BlotPosition = at;
            _blotAge = 0f;
            _hasBlot = true;
            _blot.Show(true);
            _blot.Place(at, new Vector2(ViewLayout.SplatWidth, ViewLayout.SplatHeight));
        }

        public void Shake() => _shakeLeft = _ctx.View.shakeSeconds;

        public void ClearAll()
        {
            for (int i = 0; i < _droplets.Length; i++)
            {
                _droplets[i].Alive = false;
                _dropletParts[i].Show(false);
            }
            for (int i = 0; i < _rings.Length; i++)
            {
                _rings[i].Alive = false;
                _ringParts[i].Show(false);
            }
            _hasBlot = false;
            _blot.Show(false);
            _shakeLeft = 0f;
            ShakeOffset = Vector2.zero;
            LiveDroplets = 0;
        }

        public void Sync(float deltaSeconds)
        {
            var v = _ctx.View;
            int live = 0;
            for (int i = 0; i < _droplets.Length; i++)
            {
                ref Droplet d = ref _droplets[i];
                if (!d.Alive) continue;
                d.Age += deltaSeconds;
                if (d.Age >= v.dropletSeconds)
                {
                    d.Alive = false;
                    _dropletParts[i].Show(false);
                    continue;
                }
                d.Velocity.y -= v.fxGravity * deltaSeconds;
                d.Position += d.Velocity * deltaSeconds;
                var part = _dropletParts[i];
                part.Place(d.Position, new Vector2(ViewLayout.DropletSize, ViewLayout.DropletSize));
                part.Alpha(1f - d.Age / v.dropletSeconds);
                live++;
            }
            LiveDroplets = live;

            for (int i = 0; i < _rings.Length; i++)
            {
                ref Ring r = ref _rings[i];
                if (!r.Alive) continue;
                r.Age += deltaSeconds;
                if (r.Age >= v.landRippleSeconds)
                {
                    r.Alive = false;
                    _ringParts[i].Show(false);
                    continue;
                }
                float k = r.Age / v.landRippleSeconds;
                float size = ViewLayout.LandRippleSize * Mathf.Lerp(RippleStart, 1f, k);
                var part = _ringParts[i];
                part.Show(true);
                part.Place(r.Position, new Vector2(size, size * ViewLayout.RippleSquash));
                part.Alpha(1f - k);
            }

            if (_hasBlot)
            {
                _blotAge += deltaSeconds;
                float fade = _ctx.Timing.fadeSeconds;
                float k = fade > 0f ? Mathf.Clamp01(_blotAge / fade) : 1f;
                _blot.Alpha(Mathf.Lerp(1f, v.blotAlpha, k));
            }

            if (_shakeLeft > 0f)
            {
                _shakeLeft = Mathf.Max(0f, _shakeLeft - deltaSeconds);
                float amount = v.shakeAmount * (v.shakeSeconds > 0f ? _shakeLeft / v.shakeSeconds : 0f);
                ShakeOffset = new Vector2((Next() * 2f - 1f) * amount, (Next() * 2f - 1f) * amount);
            }
            else ShakeOffset = Vector2.zero;
        }

        void Spawn(Vector2 at, Vector2 velocity)
        {
            int i = _nextDroplet;
            _nextDroplet = (_nextDroplet + 1) % _droplets.Length;
            _droplets[i] = new Droplet { Position = at, Velocity = velocity, Age = 0f, Alive = true };
            _dropletParts[i].Show(true);
            _dropletParts[i].Place(at, new Vector2(ViewLayout.DropletSize, ViewLayout.DropletSize));
        }

        float Next() => ViewMath.Noise(0x1F2E3D, _noise++);
    }
}
