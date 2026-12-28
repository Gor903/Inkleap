using System.IO;
using Inkleap.Core;
using Inkleap.Game;
using NUnit.Framework;

namespace Inkleap.Tests.Game
{
    public class SaveServiceTests
    {
        const int LevelCount = 10;

        string dir;
        string path;

        [SetUp]
        public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "inkleap-" + System.Guid.NewGuid().ToString("N"));
            path = Path.Combine(dir, "save.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        SaveService Open() => new SaveService(path, LevelCount);

        [Test]
        public void NoFile_NewGame_NotCorrupt()
        {
            SaveService service = Open();
            Assert.AreEqual(LevelCount, service.Data.levels.Length);
            Assert.IsFalse(service.Data.adsRemoved);
            Assert.IsFalse(service.LoadedCorrupt);
        }

        [Test]
        public void RoundTrip_ProgressAndSettings_SurviveANewService()
        {
            SaveService first = Open();
            first.Data.levels[2].cleared = true;
            first.Data.levels[2].blossomMask = 5;
            first.Data.levels[2].tries = 3;
            first.Data.adsRemoved = true;
            first.Data.musicVolume = 0.25f;
            first.Data.haptics = false;
            first.Data.calibrationMs = -40;
            Assert.IsTrue(first.Save());

            SaveData loaded = Open().Data;
            Assert.IsTrue(loaded.levels[2].cleared);
            Assert.AreEqual(5, loaded.levels[2].blossomMask);
            Assert.AreEqual(3, loaded.levels[2].tries);
            Assert.IsTrue(loaded.adsRemoved);
            Assert.AreEqual(0.25f, loaded.musicVolume, 1e-6f);
            Assert.IsFalse(loaded.haptics);
            Assert.AreEqual(-40, loaded.calibrationMs);
        }

        [Test]
        public void CorruptFile_FallsBackToDefaults_MarksCorrupt_NextSaveRecovers()
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(path, "{not json");

            SaveService service = Open();
            Assert.IsTrue(service.LoadedCorrupt);
            Assert.AreEqual(LevelCount, service.Data.levels.Length);
            Assert.IsFalse(service.Data.levels[0].cleared);

            Assert.IsTrue(service.Save());
            Assert.IsFalse(Open().LoadedCorrupt);
        }

        [Test]
        public void EmptyFile_IsCorrupt()
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(path, "");
            Assert.IsTrue(Open().LoadedCorrupt);
        }

        [Test]
        public void OutOfRangeValues_AreNormalised()
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(path, "{\"version\":1,\"calibrationMs\":900,\"musicVolume\":4}");

            SaveData data = Open().Data;
            Assert.AreEqual(SaveRules.MaxCalibrationMs, data.calibrationMs);
            Assert.AreEqual(1f, data.musicVolume, 1e-6f);
            Assert.AreEqual(LevelCount, data.levels.Length);
        }

        [Test]
        public void Save_LeavesNoTmpFile()
        {
            SaveService service = Open();
            Assert.IsTrue(service.Save());
            Assert.IsTrue(File.Exists(path));
            Assert.IsFalse(File.Exists(path + ".tmp"));
        }

        [Test]
        public void OnlyTmpFileLeft_LoadsIt()
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(path + ".tmp", "{\"version\":1,\"calibrationMs\":30}");

            SaveService service = Open();
            Assert.AreEqual(30, service.Data.calibrationMs);
            Assert.IsFalse(service.LoadedCorrupt);
        }

        [Test]
        public void Save_OverExistingFile_RoundTrips()
        {
            SaveService service = Open();
            Assert.IsTrue(service.Save());
            service.Data.calibrationMs = 20;
            Assert.IsTrue(service.Save());

            Assert.AreEqual(20, Open().Data.calibrationMs);
            Assert.IsFalse(File.Exists(path + ".tmp"));
        }
    }
}
