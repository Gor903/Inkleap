using System;
using System.Collections.Generic;
using UnityEngine;

namespace Inkleap.Game
{
    // Sprites by name, so views never reference art directly and run on a palette-tinted white square until the art lands.
    [CreateAssetMenu(menuName = "Inkleap/Sprite Library")]
    public sealed class SpriteLibrary : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string key;
            public Sprite sprite;
        }

        [SerializeField] List<Entry> entries = new List<Entry>();
        [SerializeField] Material material;

        public Material Material
        {
            get => material;
            set => material = value;
        }

        Dictionary<string, Sprite> _map;
        static Sprite _white;

        public void Set(string key, Sprite sprite)
        {
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].key == key)
                {
                    entries[i] = new Entry { key = key, sprite = sprite };
                    _map = null;
                    return;
                }
            entries.Add(new Entry { key = key, sprite = sprite });
            _map = null;
        }

        public bool Has(string key) => Map().TryGetValue(key, out Sprite s) && s != null;

        // Real art is drawn untinted; a missing key gets the white square in its palette colour.
        public Sprite Get(string key, out Color tint)
        {
            if (Map().TryGetValue(key, out Sprite sprite) && sprite != null)
            {
                tint = Color.white;
                return sprite;
            }
            tint = Palette.Fallback(key);
            return White;
        }

        Dictionary<string, Sprite> Map()
        {
            if (_map != null) return _map;
            _map = new Dictionary<string, Sprite>(entries.Count);
            foreach (var e in entries)
                if (!string.IsNullOrEmpty(e.key)) _map[e.key] = e.sprite;
            return _map;
        }

        void OnValidate() => _map = null;

        // One unit square at one pixel per unit, full-rect so tiled renderers can repeat it.
        public static Sprite White
        {
            get
            {
                if (_white != null) return _white;
                // Hidden flags keep an unload of unused assets from taking it away mid-run.
                var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false)
                {
                    name = "InkleapWhite",
                    filterMode = FilterMode.Point,
                    hideFlags = HideFlags.HideAndDontSave,
                };
                tex.SetPixel(0, 0, Color.white);
                tex.Apply();
                _white = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
                _white.name = "InkleapWhite";
                _white.hideFlags = HideFlags.HideAndDontSave;
                return _white;
            }
        }
    }
}
