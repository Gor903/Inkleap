using Inkleap.Core;
using UnityEngine;

namespace Inkleap.Game
{
    // What every view needs to make its sprites: the art, the shared material, the tuning and where to parent them.
    public sealed class ViewContext
    {
        public SpriteLibrary Sprites { get; }
        public Material Material { get; }
        public ViewTuning View { get; }
        public PhysicsConfig Physics { get; }
        public RunTiming Timing { get; }
        public Transform Parent { get; }

        public ViewContext(SpriteLibrary sprites, Material material, GameConfig config, Transform parent)
        {
            Sprites = sprites;
            Material = material;
            View = config.view;
            Physics = config.physics;
            Timing = config.timing;
            Parent = parent;
        }
    }

    // One SpriteRenderer on its own child, placed and sized in beats whatever the source sprite's pixel size and pivot.
    public sealed class SpritePart
    {
        // Which way the sprite repeats; a strip tiled one way is scaled to fill the other, so it is one tile across it. Sliced keeps the sprite's border at its drawn size.
        public enum Tiling { None, X, Y, XY, Sliced }

        public readonly Transform Transform;
        public readonly SpriteRenderer Renderer;

        readonly Tiling _tiling;
        Sprite _sprite;
        Color _tint;
        Vector2 _spriteSize;
        Vector2 _pivot;
        bool _shown = true;

        public Color Tint => _tint;
        public Vector2 Pivot => _pivot;

        // A sliced sprite drawn at this scale keeps its border this many times its own width, for a softer edge.
        public float SliceScale { get; set; } = 1f;

        public SpritePart(ViewContext ctx, Transform parent, string key, int order, Tiling tiling = Tiling.None)
        {
            var go = new GameObject(key);
            Transform = go.transform;
            Transform.SetParent(parent, false);
            Renderer = go.AddComponent<SpriteRenderer>();
            if (ctx.Material != null) Renderer.sharedMaterial = ctx.Material;
            Renderer.sortingOrder = order;
            _tiling = tiling;
            if (tiling == Tiling.Sliced) Renderer.drawMode = SpriteDrawMode.Sliced;
            else if (tiling != Tiling.None)
            {
                Renderer.drawMode = SpriteDrawMode.Tiled;
                Renderer.tileMode = SpriteTileMode.Continuous;
            }
            Sprite sprite = ctx.Sprites != null ? ctx.Sprites.Get(key, out Color tint) : Fallback(key, out tint);
            SetSprite(sprite, tint);
        }

        static Sprite Fallback(string key, out Color tint)
        {
            tint = Palette.Fallback(key);
            return SpriteLibrary.White;
        }

        public void SetSprite(Sprite sprite, Color tint)
        {
            if (_sprite == sprite && _tint == tint) return;
            _sprite = sprite;
            _tint = tint;
            Renderer.sprite = sprite;
            Renderer.color = tint;
            Vector2 px = sprite.rect.size;
            _spriteSize = sprite.bounds.size;
            _pivot = new Vector2(sprite.pivot.x / px.x, sprite.pivot.y / px.y);
        }

        public void Place(Vector2 centre, Vector2 size)
        {
            Vector2 offset = new Vector2((0.5f - _pivot.x) * size.x, (0.5f - _pivot.y) * size.y);
            Transform.localPosition = centre - offset;
            if (_tiling == Tiling.Sliced)
            {
                Renderer.size = size / SliceScale;
                Transform.localScale = new Vector3(SliceScale, SliceScale, 1f);
            }
            else if (_tiling == Tiling.XY)
            {
                Renderer.size = size;
                Transform.localScale = Vector3.one;
            }
            else if (_tiling == Tiling.X)
            {
                float s = size.y / _spriteSize.y;
                Renderer.size = new Vector2(size.x / s, _spriteSize.y);
                Transform.localScale = new Vector3(s, s, 1f);
            }
            else if (_tiling == Tiling.Y)
            {
                float s = size.x / _spriteSize.x;
                Renderer.size = new Vector2(_spriteSize.x, size.y / s);
                Transform.localScale = new Vector3(s, s, 1f);
            }
            else
            {
                Transform.localScale = new Vector3(size.x / _spriteSize.x, size.y / _spriteSize.y, 1f);
            }
        }

        public void Place(float left, float bottom, float right, float top) =>
            Place(new Vector2((left + right) / 2f, (bottom + top) / 2f), new Vector2(right - left, top - bottom));

        public void Alpha(float alpha)
        {
            Color c = _tint;
            c.a *= alpha;
            Renderer.color = c;
        }

        public void Colour(Color colour) => Renderer.color = colour;

        public void Show(bool on)
        {
            if (_shown == on) return;
            _shown = on;
            Renderer.enabled = on;
        }
    }
}
