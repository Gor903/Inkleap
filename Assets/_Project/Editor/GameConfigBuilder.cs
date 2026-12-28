using System.IO;
using Inkleap.Game;
using UnityEditor;
using UnityEngine;

namespace Inkleap.Editor
{
    // Creates the config asset on first run and resets its values on every later one, keeping the asset's GUID so scene references hold.
    public static class GameConfigBuilder
    {
        public const string ConfigPath = "Assets/_Project/Config/GameConfig.asset";

        public static void EnsureAsset()
        {
            var fresh = ScriptableObject.CreateInstance<GameConfig>();
            var existing = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            if (existing == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
                AssetDatabase.CreateAsset(fresh, ConfigPath);
            }
            else
            {
                EditorUtility.CopySerialized(fresh, existing);
                Object.DestroyImmediate(fresh);
                EditorUtility.SetDirty(existing);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
