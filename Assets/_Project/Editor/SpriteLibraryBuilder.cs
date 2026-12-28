using System;
using System.IO;
using Inkleap.Game;
using UnityEditor;
using UnityEngine;

namespace Inkleap.Editor
{
    // Fills the sprite library from the art manifest and gives it a saved unlit material, so a player build never needs Shader.Find.
    public static class SpriteLibraryBuilder
    {
        public const string LibraryPath = "Assets/_Project/Config/SpriteLibrary.asset";
        public const string MaterialPath = "Assets/_Project/Config/SpriteUnlit.mat";
        public const string UnlitShader = "Universal Render Pipeline/2D/Sprite-Unlit-Default";

        [Serializable]
        class Manifest
        {
            public ArtImportRules.Entry[] sprites;
        }

        public static SpriteLibrary EnsureAssets()
        {
            Material material = EnsureMaterial();
            var library = AssetDatabase.LoadAssetAtPath<SpriteLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<SpriteLibrary>();
                Directory.CreateDirectory(Path.GetDirectoryName(LibraryPath));
                AssetDatabase.CreateAsset(library, LibraryPath);
            }

            // Emptied first so a sprite dropped from the manifest does not linger.
            var serialized = new SerializedObject(library);
            serialized.FindProperty("entries").arraySize = 0;
            serialized.FindProperty("material").objectReferenceValue = material;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(ArtImportRules.ManifestPath));
            foreach (var e in manifest.sprites)
            {
                string path = ArtImportRules.ArtDir + e.path;
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null) throw new InvalidOperationException("No sprite imported at " + path);
                library.Set(e.name, sprite);
            }
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            return library;
        }

        static Material EnsureMaterial()
        {
            var shader = Shader.Find(UnlitShader);
            if (shader == null) throw new InvalidOperationException("Shader not found: " + UnlitShader);
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material != null)
            {
                if (material.shader != shader) material.shader = shader;
                return material;
            }
            material = new Material(shader) { name = "SpriteUnlit" };
            Directory.CreateDirectory(Path.GetDirectoryName(MaterialPath));
            AssetDatabase.CreateAsset(material, MaterialPath);
            return material;
        }
    }
}
