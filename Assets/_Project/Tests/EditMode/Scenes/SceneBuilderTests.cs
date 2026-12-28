using System;
using System.IO;
using System.Text;
using Inkleap.Editor;
using Inkleap.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Inkleap.Tests.Scenes
{
    public class SceneBuilderTests
    {
        [Serializable]
        class Manifest
        {
            public ArtImportRules.Entry[] sprites;
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void SpriteLibrary_HoldsEveryManifestSprite_AndASavedUnlitMaterial()
        {
            SpriteLibrary library = SpriteLibraryBuilder.EnsureAssets();
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(ArtImportRules.ManifestPath));
            foreach (var e in manifest.sprites)
                Assert.IsTrue(library.Has(e.name), e.name + " is missing from the library");
            foreach (string key in SpriteKeys.All)
                Assert.IsTrue(library.Has(key), key + " (a run view key) is missing from the library");
            Assert.IsNotNull(library.Material);
            Assert.IsTrue(AssetDatabase.Contains(library.Material), "the material must be an asset so a player build keeps its shader");
            Assert.AreEqual(SpriteLibraryBuilder.UnlitShader, library.Material.shader.name);
        }

        [Test]
        public void SpriteLibrary_RebuildKeepsTheSameAssetsAndEntries()
        {
            SpriteLibraryBuilder.EnsureAssets();
            string libraryGuid = AssetDatabase.AssetPathToGUID(SpriteLibraryBuilder.LibraryPath);
            string materialGuid = AssetDatabase.AssetPathToGUID(SpriteLibraryBuilder.MaterialPath);
            int entries = new SerializedObject(AssetDatabase.LoadAssetAtPath<SpriteLibrary>(SpriteLibraryBuilder.LibraryPath)).FindProperty("entries").arraySize;

            SpriteLibraryBuilder.EnsureAssets();
            Assert.AreEqual(libraryGuid, AssetDatabase.AssetPathToGUID(SpriteLibraryBuilder.LibraryPath));
            Assert.AreEqual(materialGuid, AssetDatabase.AssetPathToGUID(SpriteLibraryBuilder.MaterialPath));
            Assert.AreEqual(entries, new SerializedObject(AssetDatabase.LoadAssetAtPath<SpriteLibrary>(SpriteLibraryBuilder.LibraryPath)).FindProperty("entries").arraySize);
        }

        [Test]
        public void Populate_Twice_GivesTheSameScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneBuilder.Populate();
            string first = Dump(scene);
            SceneBuilder.Populate();
            Assert.AreEqual(first, Dump(scene));
            Assert.AreEqual(1, Object.FindObjectsByType<AppController>(FindObjectsInactive.Include).Length);
            Assert.AreEqual(1, Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include).Length);
        }

        [Test]
        public void Populate_WiresEverySerializedReference()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneBuilder.Populate();
            int checkedFields = 0;
            foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            {
                string ns = behaviour.GetType().Namespace ?? "";
                if (!ns.StartsWith("Inkleap")) continue;
                var it = new SerializedObject(behaviour).GetIterator();
                for (bool enter = true; it.NextVisible(enter); enter = true)
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference || it.name == "m_Script") continue;
                    checkedFields++;
                    Assert.IsNotNull(it.objectReferenceValue, behaviour.GetType().Name + " on " + behaviour.name + " has nothing in " + it.propertyPath);
                }
            }
            Assert.Greater(checkedFields, 50);
        }

        [Test]
        public void MainScene_IsTheOnlyBuildScene_AndOpensOnTheMenu()
        {
            Assert.AreEqual(1, EditorBuildSettings.scenes.Length);
            Assert.AreEqual(SceneBuilder.ScenePath, EditorBuildSettings.scenes[0].path);
            Assert.IsTrue(EditorBuildSettings.scenes[0].enabled);

            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            var app = Object.FindAnyObjectByType<AppController>(FindObjectsInactive.Include);
            Assert.IsNotNull(app);
            Assert.IsTrue(Object.FindAnyObjectByType<MenuScreen>(FindObjectsInactive.Include).gameObject.activeSelf);
            Assert.IsFalse(Object.FindAnyObjectByType<LevelSelectScreen>(FindObjectsInactive.Include).gameObject.activeSelf);
            Assert.IsFalse(Object.FindAnyObjectByType<Hud>(FindObjectsInactive.Include).gameObject.activeSelf);
            Assert.IsFalse(Object.FindAnyObjectByType<ResultsScreen>(FindObjectsInactive.Include).gameObject.activeSelf);
        }

        [Test]
        public void CommittedMainScene_MatchesWhatTheBuilderMakes()
        {
            string onDisk = SceneDump.Of(EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single));
            Scene fresh = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneBuilder.Populate();
            string built = SceneDump.Of(fresh);
            Assert.AreEqual(FirstDifference(onDisk, built), FirstDifference(built, onDisk), "Main.unity is stale; rebuild it with tools/bootstrap.sh setup");
            Assert.AreEqual(onDisk, built);
        }

        // The first line where the two dumps part, so a stale scene names what changed rather than printing the whole dump.
        static string FirstDifference(string a, string b)
        {
            string[] x = a.Split('\n'), y = b.Split('\n');
            for (int i = 0; i < x.Length; i++)
                if (i >= y.Length || x[i] != y[i]) return "line " + i + ": " + x[i];
            return x.Length == y.Length ? "" : "line " + x.Length + ": <end>";
        }

        [Test]
        public void Orientation_IsLandscapeOnly()
        {
            Assert.AreEqual(UIOrientation.LandscapeLeft, PlayerSettings.defaultInterfaceOrientation);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortrait);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortraitUpsideDown);
            Assert.IsTrue(PlayerSettings.allowedAutorotateToLandscapeLeft);
            Assert.IsTrue(PlayerSettings.allowedAutorotateToLandscapeRight);
        }

        static string Dump(Scene scene)
        {
            var sb = new StringBuilder();
            foreach (GameObject root in scene.GetRootGameObjects()) Dump(root.transform, 0, sb);
            return sb.ToString();
        }

        static void Dump(Transform t, int depth, StringBuilder sb)
        {
            sb.Append(' ', depth).Append(t.name).Append(t.gameObject.activeSelf ? " +" : " -");
            foreach (var c in t.GetComponents<Component>()) sb.Append(' ').Append(c.GetType().Name);
            if (t is RectTransform r) sb.Append(' ').Append(r.anchorMin).Append(r.anchorMax).Append(r.sizeDelta);
            sb.Append('\n');
            for (int i = 0; i < t.childCount; i++) Dump(t.GetChild(i), depth + 1, sb);
        }
    }
}
