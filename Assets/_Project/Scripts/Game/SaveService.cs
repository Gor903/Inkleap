using System;
using System.IO;
using Inkleap.Core;
using UnityEngine;

namespace Inkleap.Game
{
    // Reads and writes the one save file; a write goes to a temp file that replaces the old save, and a load falls back to a leftover temp file.
    public sealed class SaveService
    {
        const string TempSuffix = ".tmp";

        readonly int _levelCount;

        public string FilePath { get; }
        public SaveData Data { get; set; }
        public bool LoadedCorrupt { get; private set; }

        public SaveService(string filePath, int levelCount)
        {
            FilePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
            _levelCount = levelCount;
            Load();
        }

        public static string DefaultPath(string fileName) => Path.Combine(Application.persistentDataPath, fileName);

        // A missing file is a new game; an unreadable or empty one is a new game flagged corrupt.
        public void Load()
        {
            LoadedCorrupt = false;
            string json = null;
            try
            {
                string source = File.Exists(FilePath) ? FilePath : FilePath + TempSuffix;
                if (File.Exists(source))
                {
                    json = File.ReadAllText(source);
                    if (string.IsNullOrWhiteSpace(json)) LoadedCorrupt = true;
                }
            }
            catch (Exception)
            {
                LoadedCorrupt = true;
            }

            Data = SaveRules.FromJson(json, _levelCount, Parse);
        }

        SaveData Parse(string json)
        {
            try
            {
                return JsonUtility.FromJson<SaveData>(json);
            }
            catch (Exception)
            {
                LoadedCorrupt = true;
                throw;
            }
        }

        public bool Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                string temp = FilePath + TempSuffix;
                File.WriteAllText(temp, JsonUtility.ToJson(Data));
                if (File.Exists(FilePath)) File.Replace(temp, FilePath, null);
                else File.Move(temp, FilePath);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
