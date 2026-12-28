using UnityEngine;

namespace Inkleap.Game
{
    // Paper, its vignette and the moon fixed to the screen, three mountain bands and a mist band scrolling at the parallax factors.
    public sealed class ParallaxBackdrop : MonoBehaviour
    {
        ViewContext _ctx;
        SpritePart _paper, _vignette, _moon, _mist;
        SpritePart[] _layers;
        float[] _tiles;
        float _mistTile;

        public int LayerCount => _layers.Length;
        public SpritePart Layer(int i) => _layers[i];
        public SpritePart Mist => _mist;

        public void Setup(ViewContext ctx)
        {
            _ctx = ctx;
            _paper = new SpritePart(ctx, transform, SpriteKeys.Paper, ViewLayout.OrderPaper);
            _vignette = new SpritePart(ctx, transform, SpriteKeys.Vignette, ViewLayout.OrderVignette);
            _moon = new SpritePart(ctx, transform, SpriteKeys.EnsoMoon, ViewLayout.OrderMoon);
            int n = SpriteKeys.Mountains.Length;
            _layers = new SpritePart[n];
            _tiles = new float[n];
            for (int i = 0; i < n; i++)
            {
                _layers[i] = new SpritePart(ctx, transform, SpriteKeys.Mountains[i], ViewLayout.OrderMountains + i, SpritePart.Tiling.X);
                _tiles[i] = TileWidth(_layers[i], ViewLayout.MountainHeights[i]);
            }
            _mist = new SpritePart(ctx, transform, SpriteKeys.Mist, ViewLayout.OrderMist, SpritePart.Tiling.X);
            _mistTile = TileWidth(_mist, ViewLayout.MistHeight);
        }

        // A tile's width once the sprite is drawn at the band's height; the fallback square tiles one view across.
        float TileWidth(SpritePart part, float height)
        {
            var sprite = part.Renderer.sprite;
            if (sprite == SpriteLibrary.White) return _ctx.View.viewBeats;
            Vector2 size = sprite.bounds.size;
            return size.y > 0f ? size.x * height / size.y : _ctx.View.viewBeats;
        }

        public void Sync(double cameraX, double lift, float aspect)
        {
            var v = _ctx.View;
            float h = ViewMath.ViewHeight(v, aspect);
            float cx = (float)cameraX + v.viewBeats / 2f;
            float cy = ViewMath.CentreY(v, aspect, lift);
            _paper.Place(new Vector2(cx, cy), new Vector2(v.viewBeats + 1f, h + 1f));
            _vignette.Place(new Vector2(cx, cy), new Vector2(v.viewBeats, h));

            float moon = h * ViewLayout.MoonSize;
            _moon.Place(new Vector2((float)cameraX + v.viewBeats * ViewLayout.MoonX, cy + h / 2f - h * ViewLayout.MoonY),
                new Vector2(moon, moon));

            for (int i = 0; i < _layers.Length; i++)
            {
                float f = i < v.parallax.Length ? v.parallax[i] : 1f;
                Band(_layers[i], _tiles[i], f, cameraX, cx, ViewLayout.MountainBottom, ViewLayout.MountainHeights[i]);
            }
            float mistFactor = v.parallax.Length > 0 ? v.parallax[v.parallax.Length - 1] : 1f;
            Band(_mist, _mistTile, mistFactor, cameraX, cx, ViewLayout.MistCentre - ViewLayout.MistHeight / 2f, ViewLayout.MistHeight);
        }

        // Shifting by the parallax phase inside one tile keeps the repeat seamless while the band covers the view.
        void Band(SpritePart part, float tile, float factor, double cameraX, float cx, float bottom, float height)
        {
            double travel = cameraX * factor;
            float phase = (float)(travel - System.Math.Floor(travel / tile) * tile);
            float width = _ctx.View.viewBeats + 2f * tile;
            part.Place(new Vector2(cx - phase + tile / 2f, bottom + height / 2f), new Vector2(width, height));
        }
    }
}
