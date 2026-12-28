using Inkleap.Core;
using UnityEngine;

namespace Inkleap.Game
{
    public sealed class WorldView : MonoBehaviour
    {
        public void Setup(SpriteLibrary sprites, Material material, GameConfig config)
        {
        }

        public void Load(LevelData level)
        {
        }

        public void Sync(double cameraX, double beat, int blossomMask)
        {
        }

        public int ActiveCount(ElementKind kind) => 0;

        public int PoolSize(ElementKind kind) => 0;

        public int ActiveGround => 0;
    }
}
