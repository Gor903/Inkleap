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

        public void Set(string key, Sprite sprite)
        {
        }

        public Sprite Get(string key, out Color tint)
        {
            tint = Color.white;
            return null;
        }

        public static Sprite White => null;
    }
}
