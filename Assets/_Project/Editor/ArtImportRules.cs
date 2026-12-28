using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Inkleap.Editor
{
    // Sprites are imported from tools/art's manifest so pivots, tiling and 9-slice borders live next to the drawing code that decides them.
    public sealed class ArtImportRules : AssetPostprocessor
    {
        public const string ArtDir = "Assets/_Project/Art/";
        public const string ManifestPath = ArtDir + "art-manifest.json";
        const int MaxTextureSize = 2048;

        [Serializable]
        public class Entry
        {
            public string name;
            public string path;
            public int width;
            public int height;
            public float[] pivot;
            public string tile;
            public int[] border;
        }

        [Serializable]
        class Manifest
        {
            public int ppu;
            public Entry[] sprites;
        }

        static Manifest _cache;
        static DateTime _cacheTime;

        static Manifest Load()
        {
            var full = Path.GetFullPath(ManifestPath);
            if (!File.Exists(full)) return null;
            var stamp = File.GetLastWriteTimeUtc(full);
            if (_cache == null || stamp != _cacheTime)
            {
                _cache = JsonUtility.FromJson<Manifest>(File.ReadAllText(full));
                _cacheTime = stamp;
            }
            return _cache;
        }

        public override uint GetVersion() => 1;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtDir)) return;
            var manifest = Load();
            if (manifest == null) return;
            var rel = assetPath.Substring(ArtDir.Length);
            foreach (var e in manifest.sprites)
                if (e.path == rel) { Apply((TextureImporter)assetImporter, e, manifest.ppu); return; }
        }

        static void Apply(TextureImporter importer, Entry e, int ppu)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = MaxTextureSize;
            importer.wrapModeU = e.tile.Contains("x") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.wrapModeV = e.tile.Contains("y") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.spriteBorder = new Vector4(e.border[0], e.border[1], e.border[2], e.border[3]);

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(e.pivot[0], e.pivot[1]);
            bool sliced = e.border[0] + e.border[1] + e.border[2] + e.border[3] > 0;
            settings.spriteMeshType = e.tile != "" || sliced ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            importer.SetTextureSettings(settings);
        }
    }
}
