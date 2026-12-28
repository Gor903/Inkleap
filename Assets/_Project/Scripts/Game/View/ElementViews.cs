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

        protected static Sprite Lookup(ViewContext ctx, string key, out Color tint)
        {
            if (ctx.Sprites != null) return ctx.Sprites.Get(key, out tint);
            tint = Palette.Fallback(key);
            return SpriteLibrary.White;
        }

        protected static Sprite[] Lookup(ViewContext ctx, string[] keys, out Color[] tints)
        {
            var sprites = new Sprite[keys.Length];
            tints = new Color[keys.Length];
            for (int i = 0; i < keys.Length; i++) sprites[i] = Lookup(ctx, keys[i], out tints[i]);
            return sprites;
        }

        // The same variant for the same element every try.
        protected static int Pick(double x, int count) => (int)(ViewMath.Noise((int)Math.Round(x * 8), 0) * count);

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
        readonly SpritePart _stroke, _wash, _ticks, _leadTicks;
        bool _active;

        public GroundView(ViewContext ctx)
        {
            Root = new GameObject("ground");
            Root.transform.SetParent(ctx.Parent, false);
            _wash = new SpritePart(ctx, Root.transform, SpriteKeys.GroundFill, ViewLayout.OrderGround, SpritePart.Tiling.XY);
            _stroke = new SpritePart(ctx, Root.transform, SpriteKeys.GroundStroke, ViewLayout.OrderGround + 1, SpritePart.Tiling.X);
            _ticks = new SpritePart(ctx, Root.transform, SpriteKeys.GroundTicks, ViewLayout.OrderGround + 1, SpritePart.Tiling.X);
            // Mirrored about its pivot, so it repeats leftward from the first bar line back to the span's start.
            _leadTicks = new SpritePart(ctx, Root.transform, SpriteKeys.GroundTicks, ViewLayout.OrderGround + 1, SpritePart.Tiling.X);
            _leadTicks.Renderer.flipX = true;
            Root.SetActive(false);
        }

        public void Bind(BeatSpan span)
        {
            float a = (float)span.A, b = (float)span.B;
            _wash.Place(a, -ViewLayout.GroundWashDepth, b, 0f);
            float stroke = ViewLayout.GroundStrokeBand / 2f;
            _stroke.Place(a, ViewLayout.GroundStrokeCentre - stroke, b, ViewLayout.GroundStrokeCentre + stroke);
            float origin = (float)ViewMath.TickOrigin(span.A, span.B);
            float bottom = ViewLayout.TickBandTop - ViewLayout.TickBand, top = ViewLayout.TickBandTop;
            _ticks.Place(origin, bottom, b, top);
            _leadTicks.Show(origin > a);
            if (origin > a) _leadTicks.Place(new Vector2(origin + (origin - a) / 2f, (bottom + top) / 2f), new Vector2(origin - a, top - bottom));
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
        readonly Sprite[] _variants;
        readonly Color[] _tints;

        public ThornView(ViewContext ctx) : base(ctx, "thorn")
        {
            _thorn = new SpritePart(ctx, T, SpriteKeys.Thorn0, ViewLayout.OrderElement);
            _variants = Lookup(ctx, SpriteKeys.Thorns, out _tints);
        }

        public override void Bind(in Element e, int aux)
        {
            int pick = Pick(e.X, _variants.Length);
            _thorn.SetSprite(_variants[pick], _tints[pick]);
            float x = (float)e.X, y = (float)e.A - ViewLayout.ThornSink;
            _thorn.Place(x, y, x + (float)Ctx.Physics.ThornWidth, y + ViewLayout.ThornHeight);
        }
    }

    public sealed class GapView : ElementView
    {
        readonly SpritePart _wash, _left, _right;

        public GapView(ViewContext ctx) : base(ctx, "gap")
        {
            _wash = new SpritePart(ctx, T, SpriteKeys.GapWash, ViewLayout.OrderGap);
            _left = new SpritePart(ctx, T, SpriteKeys.GapEdgeL, ViewLayout.OrderGap + 1);
            _right = new SpritePart(ctx, T, SpriteKeys.GapEdgeR, ViewLayout.OrderGap + 1);
        }

        public override void Bind(in Element e, int aux)
        {
            float a = (float)e.X, b = (float)(e.X + e.A), w = ViewLayout.GapEdgeWidth;
            _wash.Place(a, -ViewLayout.GapDepth, b, 0f);
            _left.Place(a - w / 2f, -ViewLayout.GapEdgeDepth, a + w / 2f, 0f);
            _right.Place(b - w / 2f, -ViewLayout.GapEdgeDepth, b + w / 2f, 0f);
        }
    }

    public sealed class BlockView : ElementView
    {
        readonly SpritePart _stone, _cap;

        public BlockView(ViewContext ctx) : base(ctx, "block")
        {
            _stone = new SpritePart(ctx, T, SpriteKeys.StoneTile, ViewLayout.OrderElement, SpritePart.Tiling.XY);
            _cap = new SpritePart(ctx, T, SpriteKeys.StoneCap, ViewLayout.OrderElement + 1, SpritePart.Tiling.X);
        }

        public override void Bind(in Element e, int aux)
        {
            float a = (float)e.X, b = (float)(e.X + e.A), h = (float)e.B, cap = ViewLayout.StoneCapBand / 2f;
            _stone.Place(a, 0f, b, h);
            _cap.Place(a - ViewLayout.StoneCapOverhang, h - cap, b + ViewLayout.StoneCapOverhang, h + cap);
        }
    }

    // A beam with one hanging thorn per half beat; thorns are made at load for the widest ceiling, so a bind never allocates.
    public sealed class CeilView : ElementView
    {
        readonly SpritePart _beam;
        readonly Sprite[] _variants;
        readonly Color[] _tints;
        SpritePart[] _thorns = new SpritePart[0];

        public CeilView(ViewContext ctx) : base(ctx, "ceil")
        {
            _beam = new SpritePart(ctx, T, SpriteKeys.Beam, ViewLayout.OrderElement + 1, SpritePart.Tiling.X);
            _variants = Lookup(ctx, SpriteKeys.ThornsDown, out _tints);
        }

        public int ThornCapacity => _thorns.Length;

        public static int ThornsFor(in Element e, double thornWidth) => (int)Math.Round(e.A / thornWidth);

        public void EnsureThorns(int count)
        {
            if (count <= _thorns.Length) return;
            var thorns = new SpritePart[count];
            Array.Copy(_thorns, thorns, _thorns.Length);
            for (int i = _thorns.Length; i < count; i++)
                thorns[i] = new SpritePart(Ctx, T, SpriteKeys.ThornDown0, ViewLayout.OrderElement);
            _thorns = thorns;
        }

        public override void Bind(in Element e, int aux)
        {
            float a = (float)e.X, b = (float)(e.X + e.A), y = (float)e.B, beam = y + ViewLayout.BeamAbove;
            _beam.Place(a, beam - ViewLayout.BeamBand / 2f, b, beam + ViewLayout.BeamBand / 2f);
            float w = (float)Ctx.Physics.ThornWidth;
            int n = Math.Min(ThornsFor(e, Ctx.Physics.ThornWidth), _thorns.Length);
            for (int k = 0; k < _thorns.Length; k++)
            {
                var thorn = _thorns[k];
                thorn.Show(k < n);
                if (k >= n) continue;
                int pick = Pick(e.X + k, _variants.Length);
                thorn.SetSprite(_variants[pick], _tints[pick]);
                thorn.Place(a + k * w, beam - ViewLayout.HangHeight, a + (k + 1) * w, beam);
            }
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
            _plank = new SpritePart(ctx, T, SpriteKeys.PlankSolid, ViewLayout.OrderElement, SpritePart.Tiling.Sliced);
            _whole = Lookup(ctx, SpriteKeys.PlankSolid, out _wholeTint);
            _cracked = Lookup(ctx, SpriteKeys.PlankCrack, out _crackedTint);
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
        readonly SpritePart _stamp, _rope, _shadow;
        double _down;
        float _a, _b;

        public StampView(ViewContext ctx) : base(ctx, "stamp")
        {
            _shadow = new SpritePart(ctx, T, SpriteKeys.StampShadow, ViewLayout.OrderElement - 1);
            _stamp = new SpritePart(ctx, T, SpriteKeys.StampBody, ViewLayout.OrderElement + 1);
            _rope = new SpritePart(ctx, T, SpriteKeys.StampRope, ViewLayout.OrderElement, SpritePart.Tiling.Y);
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
            float top = bottom + ViewLayout.StampBody, mid = (_a + _b) / 2f, rope = ViewLayout.StampRopeBand / 2f;
            _stamp.Place(_a, bottom, _b, top);
            _rope.Place(mid - rope, top, mid + rope, top + ViewLayout.StampRopeLength);
            _shadow.Alpha(ViewMath.StampShadowAlpha(_down, beat, v));
        }
    }

    // A wash that hides what is inside it; ripples on the ground give away each thorn and gap underneath.
    public sealed class FogView : ElementView
    {
        readonly SpritePart _fog;
        SpritePart[] _rings = new SpritePart[0];
        float[] _rippleX = new float[0];
        int _ripples;

        public FogView(ViewContext ctx) : base(ctx, "fog")
        {
            _fog = new SpritePart(ctx, T, SpriteKeys.Fog, ViewLayout.OrderFog, SpritePart.Tiling.Sliced) { SliceScale = ViewLayout.FogEdgeScale };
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
            float soft = ViewLayout.FogSoftEdge;
            _fog.Place(a - soft, ViewLayout.FogBottom - soft, b + soft, ViewLayout.FogTop + soft);
            _ripples = Level != null ? Math.Min(ObstaclesInside(e, Level, Ctx.Physics.ThornWidth, _rippleX), _rippleX.Length) : 0;
            for (int i = 0; i < _rings.Length; i++) _rings[i].Show(i < _ripples * ViewLayout.RippleRings);
        }

        public override void Sync(double beat, int blossomMask)
        {
            if (_ripples == 0) return;
            var v = Ctx.View;
            double ph = beat * v.rippleRate;
            float phase = (float)(ph - Math.Floor(ph));
            float grow = 1f + v.rippleGrow * phase / ViewLayout.RippleReach;
            var size = new Vector2(ViewLayout.RippleWidth * grow, ViewLayout.RippleTall * grow);
            for (int i = 0; i < _ripples * ViewLayout.RippleRings; i++)
                _rings[i].Place(new Vector2(_rippleX[i / ViewLayout.RippleRings], 0f), size);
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
