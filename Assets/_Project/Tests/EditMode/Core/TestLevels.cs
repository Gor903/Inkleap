using System.IO;
using Inkleap.Core;
using UnityEngine;

namespace Inkleap.Tests.Core
{
    // The committed Levels/LNN.json files, loaded the way the game will load them.
    public static class TestLevels
    {
        public const int Count = 10;

        public static string Path(int num) =>
            System.IO.Path.Combine(Application.dataPath, "_Project", "Levels", $"L{num:00}.json");

        public static LevelDto Dto(int num) => JsonUtility.FromJson<LevelDto>(File.ReadAllText(Path(num)));

        public static LevelData Load(int num) => LevelData.FromDto(Dto(num));
    }
}
