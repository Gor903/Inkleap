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
        public readonly Transform Transform;
        public readonly SpriteRenderer Renderer;

        readonly bool _tiled;
        Sprite _sprite;
        Color _tint;
        Vector2 _spriteSize;
        Vector2 _pivot;
        bool _shown = true;

        public Color Tint => _tint;

        public SpritePart(ViewContext ctx, Transform parent, string key, int order, bool tiled = false)
        {
            var go = new GameObject(key);
            Transform = go.transform;
            Transform.SetParent(parent, false);
            Renderer = go.AddComponent<SpriteRenderer>();
            if (ctx.Material != null) Renderer.sharedMaterial = ctx.Material;
            Renderer.sortingOrder = order;
            _tiled = tiled;
            if (tiled)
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
            if (_tiled)
            {
                Renderer.size = size;
                Transform.localScale = Vector3.one;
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
