using System;
using UnityEngine;

namespace Inkleap.Game
{
    // The few sprites a screen swaps at runtime; everything static is baked into the scene by the builder.
    [Serializable]
    public sealed class UiArt
    {
        [SerializeField] Sprite nodeOpen;
        [SerializeField] Sprite nodeLocked;
        [SerializeField] Sprite blossomOn;
        [SerializeField] Sprite blossomOff;

        public Sprite NodeOpen => nodeOpen;
        public Sprite NodeLocked => nodeLocked;
        public Sprite BlossomOn => blossomOn;
        public Sprite BlossomOff => blossomOff;

        public Sprite Blossom(bool on) => on ? blossomOn : blossomOff;
    }
}
