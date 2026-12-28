using System;
using Inkleap.Core;
using UnityEngine;

namespace Inkleap.Game
{
    // A pooled drawing of one level element; Bind places it once, Sync animates it from the run beat.
    public abstract class ElementView
    {
        protected readonly ViewContext Ctx;
        public readonly GameObject Root;
        bool _active;

        protected ElementView(ViewContext ctx, string name)
        {
            Ctx = ctx;
            Root = new GameObject(name);
            Root.transform.SetParent(ctx.Parent, false);
            Root.SetActive(false);
        }

        protected Transform T => Root.transform;

        public abstract void Bind(in Element e, int aux);

        public virtual void Sync(double beat, int blossomMask) { }

        public void SetActive(bool on)
        {
            if (_active == on) return;
            _active = on;
            Root.SetActive(on);
        }

        public static ElementView Create(ElementKind kind, ViewContext ctx)
        {
            switch (kind)
            {
                case ElementKind.Thorn: return new ThornView(ctx);
                case ElementKind.Gap: return new GapView(ctx);
                case ElementKind.Block: return new BlockView(ctx);
                case ElementKind.Ceil: return new CeilView(ctx);
                case ElementKind.Plank: return new PlankView(ctx);
                case ElementKind.Lotus: return new LotusView(ctx);
                case ElementKind.Wind: return new WindView(ctx);
                case ElementKind.Stamp: return new StampView(ctx);
                case ElementKind.Fog: return new FogView(ctx);
                case ElementKind.Blossom: return new BlossomView(ctx);
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }

    // Solid ground between two gaps: the brush stroke on top, the wash below and the beat ticks.
    public sealed class GroundView
    {
        public readonly GameObject Root;
        readonly SpritePart _stroke, _wash, _ticks;
        bool _active;

        public GroundView(ViewContext ctx)
        {
            Root = new GameObject("ground");
            Root.transform.SetParent(ctx.Parent, false);
            _wash = new SpritePart(ctx, Root.transform, SpriteKeys.GroundWash, ViewLayout.OrderGround, true);
            _stroke = new SpritePart(ctx, Root.transform, SpriteKeys.GroundStroke, ViewLayout.OrderGround + 1, true);
            _ticks = new SpritePart(ctx, Root.transform, SpriteKeys.Ticks, ViewLayout.OrderGround + 1, true);
            Root.SetActive(false);
        }

        public void Bind(BeatSpan span)
        {
            float a = (float)span.A, b = (float)span.B;
            _wash.Place(a, -ViewLayout.GroundWashDepth, b, 0f);
            _stroke.Place(a, -ViewLayout.GroundStroke / 2f, b, ViewLayout.GroundStroke / 2f);
            _ticks.Place(a, ViewLayout.TickTop - ViewLayout.TickHeight, b, ViewLayout.TickTop);
        }

        public void SetActive(bool on)
        {
            if (_active == on) return;
            _active = on;
            Root.SetActive(on);
        }
    }

    public sealed class ThornView : ElementView
    {
        readonly SpritePart _thorn;

        public ThornView(ViewContext ctx) : base(ctx, "thorn")
        {
            _thorn = new SpritePart(ctx, T, SpriteKeys.Thorn, ViewLayout.OrderElement);
        }

        public override void Bind(in Element e, int aux)
        {
            float x = (float)e.X, y = (float)e.A - ViewLayout.ThornSink;
            _thorn.Place(x, y, x + (float)Ctx.Physics.ThornWidth, y + ViewLayout.ThornHeight);
        }
    }

    public sealed class GapView : ElementView
    {
        readonly SpritePart _wash, _left, _right;

        public GapView(ViewContext ctx) : base(ctx, "gap")
        {
            _wash = new SpritePart(ctx, T, SpriteKeys.GapWash, ViewLayout.OrderGap, true);
            _left = new SpritePart(ctx, T, SpriteKeys.GapEdgeL, ViewLayout.OrderGap + 1);
            _right = new SpritePart(ctx, T, SpriteKeys.GapEdgeR, ViewLayout.OrderGap + 1);
        }

        public override void Bind(in Element e, int aux)
        {
            float a = (float)e.X, b = (float)(e.X + e.A), w = ViewLayout.GapEdgeWidth;
            _wash.Place(a, -ViewLayout.GapDepth, b, 0f);
            _left.Place(a - w / 2f, -ViewLayout.GapDepth, a + w / 2f, 0f);
            _right.Place(b - w / 2f, -ViewLayout.GapDepth, b + w / 2f, 0f);
        }
    }

    public sealed class BlockView : ElementView
    {
        readonly SpritePart _stone;

        public BlockView(ViewContext ctx) : base(ctx, "block")
        {
            _stone = new SpritePart(ctx, T, SpriteKeys.Stone, ViewLayout.OrderElement, true);
        }

        public override void Bind(in Element e, int aux) => _stone.Place((float)e.X, 0f, (float)(e.X + e.A), (float)e.B);
    }

    public sealed class CeilView : ElementView
    {
        readonly SpritePart _beam, _thorns;

        public CeilView(ViewContext ctx) : base(ctx, "ceil")
        {
            _thorns = new SpritePart(ctx, T, SpriteKeys.ThornHang, ViewLayout.OrderElement, true);
            _beam = new SpritePart(ctx, T, SpriteKeys.Beam, ViewLayout.OrderElement + 1, true);
        }

        public override void Bind(in Element e, int aux)
        {
            float a = (float)e.X, b = (float)(e.X + e.A), y = (float)e.B, beam = y + ViewLayout.BeamAbove;
            _beam.Place(a, beam - ViewLayout.BeamThickness / 2f, b, beam + ViewLayout.BeamThickness / 2f);
            _thorns.Place(a, beam - ViewLayout.HangHeight, b, beam);
        }
    }

    // Solid, then a shake for plankSeconds before its fall beat, then a drop that fades over plankFall.
    public sealed class PlankView : ElementView
    {
        const double NeverFalls = 1e8;

        readonly SpritePart _plank;
        readonly Sprite _whole, _cracked;
        readonly Color _wholeTint, _crackedTint;
        double _fall;
        float _a, _b;

        public PlankView(ViewContext ctx) : base(ctx, "plank")
        {
            _plank = new SpritePart(ctx, T, SpriteKeys.Plank, ViewLayout.OrderElement);
            _whole = Lookup(ctx, SpriteKeys.Plank, out _wholeTint);
            _cracked = Lookup(ctx, SpriteKeys.PlankCracked, out _crackedTint);
        }

        static Sprite Lookup(ViewContext ctx, string key, out Color tint)
        {
            if (ctx.Sprites != null) return ctx.Sprites.Get(key, out tint);
            tint = Palette.Fallback(key);
            return SpriteLibrary.White;
        }

        public override void Bind(in Element e, int aux)
        {
            _fall = e.B;
            _a = (float)e.X + ViewLayout.PlankInset;
            _b = (float)(e.X + e.A) - ViewLayout.PlankInset;
        }

        public override void Sync(double beat, int blossomMask)
        {
            var v = Ctx.View;
            PlankPhase phase = ViewMath.Plank(_fall, beat, v, out double k);
            if (phase == PlankPhase.Gone)
            {
                _plank.Show(false);
                return;
            }
            _plank.Show(true);
            bool cracked = phase != PlankPhase.Solid || (_fall < NeverFalls && _fall - beat < v.plankCrackBeats);
            if (cracked) _plank.SetSprite(_cracked, _crackedTint);
            else _plank.SetSprite(_whole, _wholeTint);
            float dy = 0f, alpha = 1f;
            if (phase == PlankPhase.Shake) dy = Mathf.Sin((float)beat * v.plankShakeRate) * v.plankShakeAmount;
            else if (phase == PlankPhase.Drop)
            {
                dy = -(float)(k * k) * v.plankDropDepth;
                alpha = 1f - (float)k;
            }
            float h = ViewLayout.PlankThickness / 2f;
            _plank.Place(_a, dy - h, _b, dy + h);
            _plank.Alpha(alpha);
        }
    }

    public sealed class LotusView : ElementView
    {
        readonly SpritePart _lotus;

        public LotusView(ViewContext ctx) : base(ctx, "lotus")
        {
            _lotus = new SpritePart(ctx, T, SpriteKeys.Lotus, ViewLayout.OrderElement);
        }

        public override void Bind(in Element e, int aux)
        {
            float x = (float)e.X, half = ViewLayout.LotusWidth / 2f;
            _lotus.Place(x - half, -ViewLayout.LotusSink, x + half, ViewLayout.LotusHeight - ViewLayout.LotusSink);
        }
    }

    // A kite marks where the wind starts; gust strokes inside the zone wobble with the beat.
    public sealed class WindView : ElementView
    {
        readonly SpritePart _kite;
        readonly SpritePart[] _gusts;
        readonly Vector2[] _at;
        readonly float[] _phase;
        float _kiteX;

        public WindView(ViewContext ctx) : base(ctx, "wind")
        {
            _kite = new SpritePart(ctx, T, SpriteKeys.Kite, ViewLayout.OrderElement);
            int n = Mathf.Max(0, ctx.View.gustCount);
            _gusts = new SpritePart[n];
            _at = new Vector2[n];
            _phase = new float[n];
            for (int k = 0; k < n; k++)
                _gusts[k] = new SpritePart(ctx, T, SpriteKeys.Gusts[k % SpriteKeys.Gusts.Length], ViewLayout.OrderElement - 1);
        }

        public override void Bind(in Element e, int aux)
        {
            int seed = (int)Math.Round(e.X * 7);
            float lo = (float)e.X + ViewLayout.GustStart;
            float hi = Mathf.Max(lo, (float)(e.X + e.A) - ViewLayout.GustEndRoom);
            for (int k = 0; k < _gusts.Length; k++)
            {
                _at[k] = new Vector2(Mathf.Lerp(lo, hi, ViewMath.Noise(seed, 2 * k)),
                    Mathf.Lerp(ViewLayout.GustLow, ViewLayout.GustHigh, ViewMath.Noise(seed, 2 * k + 1)));
                _phase[k] = k;
            }
            _kiteX = (float)e.X + ViewLayout.KiteOffset;
        }

        public override void Sync(double beat, int blossomMask)
        {
            var v = Ctx.View;
            float t = (float)beat;
            for (int k = 0; k < _gusts.Length; k++)
            {
                Vector2 c = _at[k];
                c.x += ViewLayout.GustLength / 2f;
                c.y += v.gustWobble * Mathf.Sin(_phase[k] + t * v.gustRate);
                _gusts[k].Place(c, new Vector2(ViewLayout.GustLength, ViewLayout.GustHeight));
            }
            float ky = ViewLayout.KiteHeight + v.kiteBob * Mathf.Sin(t * v.kiteRate);
            _kite.Place(new Vector2(_kiteX, ky), new Vector2(ViewLayout.KiteWidth, ViewLayout.KiteTall));
        }
    }

    // The seal falls eased onto its press beat, holds low for the press, then rises; its shadow darkens as it nears.
    public sealed class StampView : ElementView
    {
        readonly SpritePart _stamp, _shadow;
        double _down;
        float _a, _b;

        public StampView(ViewContext ctx) : base(ctx, "stamp")
        {
            _shadow = new SpritePart(ctx, T, SpriteKeys.StampShadow, ViewLayout.OrderElement - 1);
            _stamp = new SpritePart(ctx, T, SpriteKeys.Stamp, ViewLayout.OrderElement + 1);
        }

        public override void Bind(in Element e, int aux)
        {
            _down = e.B;
            _a = (float)e.X;
            _b = (float)(e.X + e.A);
            float pad = ViewLayout.StampShadowPad, h = ViewLayout.StampShadowHeight / 2f;
            _shadow.Place(_a - pad, -h, _b + pad, h);
        }

        public override void Sync(double beat, int blossomMask)
        {
            var v = Ctx.View;
            float bottom = (float)ViewMath.StampBottom(_down, beat, v, Ctx.Physics.StampPress);
            _stamp.Place(_a, bottom, _b, bottom + ViewLayout.StampBody);
            _shadow.Alpha(ViewMath.StampShadowAlpha(_down, beat, v));
        }
    }

    // A wash that hides what is inside it; ripples on the ground give away each thorn and gap underneath.
    public sealed class FogView : ElementView
    {
        readonly SpritePart _fog, _left, _right;
        SpritePart[] _rings = new SpritePart[0];
        float[] _rippleX = new float[0];
        int _ripples;

        public FogView(ViewContext ctx) : base(ctx, "fog")
        {
            _fog = new SpritePart(ctx, T, SpriteKeys.Fog, ViewLayout.OrderFog);
            _left = new SpritePart(ctx, T, SpriteKeys.FogEdge, ViewLayout.OrderFog);
            _right = new SpritePart(ctx, T, SpriteKeys.FogEdge, ViewLayout.OrderFog);
        }

        public int RippleCapacity => _rippleX.Length;

        // Called at load time only: ripple rings are made up front so a later bind never allocates.
        public void EnsureRipples(int obstacles)
        {
            if (obstacles <= _rippleX.Length) return;
            var rings = new SpritePart[obstacles * ViewLayout.RippleRings];
            Array.Copy(_rings, rings, _rings.Length);
            for (int i = _rings.Length; i < rings.Length; i++)
                rings[i] = new SpritePart(Ctx, T, SpriteKeys.Ripple, ViewLayout.OrderFog + 1);
            _rings = rings;
            _rippleX = new float[obstacles];
        }

        // Thorns and gaps under the fog, by the x each ripple centres on; xs may be null to only count them.
        public static int ObstaclesInside(in Element fog, Element[] all, double thornWidth, float[] xs)
        {
            int n = 0;
            double a = fog.X + ViewLayout.FogInset, b = fog.X + fog.A;
            for (int i = 0; i < all.Length; i++)
            {
                var f = all[i];
                if (f.Kind != ElementKind.Thorn && f.Kind != ElementKind.Gap) continue;
                if (f.X < a || f.X > b) continue;
                if (xs != null && n < xs.Length) xs[n] = (float)(f.X + (f.Kind == ElementKind.Thorn ? thornWidth : f.A) / 2);
                n++;
            }
            return n;
        }

        // The level's elements, set by the world view on load so a bind can find what the fog hides.
        public Element[] Level { get; set; }

        public override void Bind(in Element e, int aux)
        {
            float a = (float)e.X + ViewLayout.FogInset, b = (float)(e.X + e.A) - ViewLayout.FogOutset;
            float w = ViewLayout.FogEdgeWidth;
            _fog.Place(a, ViewLayout.FogBottom, b, ViewLayout.FogTop);
            _left.Place(a - w, ViewLayout.FogBottom, a, ViewLayout.FogTop);
            // Reversed bounds mirror the edge sprite for the right side.
            _right.Place(b + w, ViewLayout.FogBottom, b, ViewLayout.FogTop);
            _ripples = Level != null ? Math.Min(ObstaclesInside(e, Level, Ctx.Physics.ThornWidth, _rippleX), _rippleX.Length) : 0;
            for (int i = 0; i < _rings.Length; i++) _rings[i].Show(i < _ripples * ViewLayout.RippleRings);
        }

        public override void Sync(double beat, int blossomMask)
        {
            if (_ripples == 0) return;
            var v = Ctx.View;
            double ph = beat * v.rippleRate;
            float phase = (float)(ph - Math.Floor(ph));
            for (int i = 0; i < _ripples; i++)
                for (int k = 0; k < ViewLayout.RippleRings; k++)
                {
                    float r = ViewLayout.RippleBase + ViewLayout.RippleStep * k + v.rippleGrow * phase;
                    var ring = _rings[i * ViewLayout.RippleRings + k];
                    ring.Place(new Vector2(_rippleX[i], 0f), new Vector2(2f * r, 2f * r * ViewLayout.RippleSquash));
                    ring.Alpha(1f - (float)k / ViewLayout.RippleRings);
                }
        }
    }

    // Bobs where it floats until Pip picks it up; aux is its bit in the simulation's blossom mask.
    public sealed class BlossomView : ElementView
    {
        readonly SpritePart _blossom;
        Vector2 _at;
        int _bit;

        public BlossomView(ViewContext ctx) : base(ctx, "blossom")
        {
            _blossom = new SpritePart(ctx, T, SpriteKeys.Blossom, ViewLayout.OrderElement + 2);
        }

        public override void Bind(in Element e, int aux)
        {
            _at = new Vector2((float)e.X, (float)e.A);
            _bit = 1 << aux;
        }

        public override void Sync(double beat, int blossomMask)
        {
            bool taken = (blossomMask & _bit) != 0;
            _blossom.Show(!taken);
            if (taken) return;
            var v = Ctx.View;
            Vector2 c = _at;
            c.y += v.blossomBob * Mathf.Sin((float)beat * v.blossomRate);
            _blossom.Place(c, new Vector2(ViewLayout.BlossomSize, ViewLayout.BlossomSize));
        }
    }
}
