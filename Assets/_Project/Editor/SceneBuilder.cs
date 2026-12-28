using System;
using System.Collections.Generic;
using System.IO;
using Inkleap.Core;
using Inkleap.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using L = Inkleap.Editor.UiLayout;
using Object = UnityEngine.Object;

namespace Inkleap.Editor
{
    // Rebuilds Main.unity from code, so the scene is never hand-wired and every run gives the same scene.
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Main.unity";
        const string FontDir = "Assets/_Project/Fonts/";
        const string LevelDir = "Assets/_Project/Levels/";
        const string MusicDir = "Assets/_Project/Audio/Music/";
        const string SfxDir = "Assets/_Project/Audio/Sfx/";
        const string PlayerSettingsPath = "ProjectSettings/ProjectSettings.asset";
        const int LevelCount = 10;
        const float CameraDepth = -10f;
        static readonly string[] OwnedRoots = { "Main Camera", "App", "UI", "EventSystem" };

        sealed class Fonts
        {
            public Font Display, Serif, SansBold, Sans;
        }

        static SpriteLibrary _library;
        static Fonts _fonts;

        [MenuItem("Inkleap/Build Main Scene")]
        public static void Build()
        {
            // Opening a scene unloads unused assets, so the assets are loaded after it or they arrive destroyed.
            Scene scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string before = File.Exists(ScenePath) ? SceneDump.Of(scene) : null;
            Populate();
            // Unity hands out new file IDs on every rebuild, so an unchanged scene is left as it is on disk.
            if (before != SceneDump.Of(scene))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("Could not save " + ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            LockLandscape();
            AssetDatabase.SaveAssets();
        }

        // The release settings own the orientation, so a scene rebuild never undoes them.
        static void LockLandscape()
        {
            ReleaseTool.ApplyOrientation();
            // The setters change the loaded settings only; marking them dirty is what gets them written by SaveAssets.
            EditorUtility.SetDirty(AssetDatabase.LoadAllAssetsAtPath(PlayerSettingsPath)[0]);
        }

        // Fills the open scene; whatever an earlier run built is removed first, so a rerun never stacks a second copy.
        public static void Populate()
        {
            Scene scene = SceneManager.GetActiveScene();
            foreach (GameObject root in scene.GetRootGameObjects())
                if (Array.IndexOf(OwnedRoots, root.name) >= 0) Object.DestroyImmediate(root);

            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(GameConfigBuilder.ConfigPath);
            if (config == null)
            {
                GameConfigBuilder.EnsureAsset();
                config = AssetDatabase.LoadAssetAtPath<GameConfig>(GameConfigBuilder.ConfigPath);
            }
            _library = SpriteLibraryBuilder.EnsureAssets();
            _fonts = new Fonts
            {
                Display = LoadFont("NotoSerifDisplay-Black.ttf"),
                Serif = LoadFont("NotoSerifDisplay-Regular.ttf"),
                SansBold = LoadFont("NotoSans-Bold.ttf"),
                Sans = LoadFont("NotoSans-Medium.ttf"),
            };

            Camera camera = BuildCamera();
            var canvas = BuildCanvas(out RectTransform safe);
            var menu = BuildMenu(safe);
            var levelSelect = BuildLevelSelect(safe);
            var trails = BuildTrails(safe);
            var settings = BuildSettings(safe);
            var hud = BuildHud(safe);
            var pause = BuildPause(safe);
            var results = BuildResults(safe);
            BuildEventSystem();

            var app = new GameObject("App");
            var router = app.AddComponent<ScreenRouter>();
            Set(router, "menu", menu.gameObject);
            Set(router, "levelSelect", levelSelect.gameObject);
            Set(router, "hud", hud.gameObject);
            Set(router, "pause", pause.gameObject);
            Set(router, "results", results.gameObject);
            Set(router, "trails", trails.gameObject);
            Set(router, "settings", settings.gameObject);
            var sfx = app.AddComponent<SfxPool>();

            var controller = app.AddComponent<AppController>();
            Set(controller, "config", config);
            Set(controller, "sprites", _library);
            Set(controller, "worldCamera", camera);
            var levels = new Object[LevelCount];
            var songs = new Object[LevelCount];
            for (int i = 0; i < LevelCount; i++)
            {
                levels[i] = Load<TextAsset>(LevelDir + $"L{i + 1:00}.json");
                songs[i] = Load<AudioClip>(MusicDir + $"L{i + 1:00}.ogg");
            }
            SetArray(controller, "levelFiles", levels);
            SetArray(controller, "songs", songs);
            Set(controller, "leapSound", Load<AudioClip>(SfxDir + "leap.ogg"));
            Set(controller, "landSound", Load<AudioClip>(SfxDir + "land.ogg"));
            Set(controller, "splashSound", Load<AudioClip>(SfxDir + "splash.ogg"));
            Set(controller, "stampSound", Load<AudioClip>(SfxDir + "stamp.ogg"));
            Set(controller, "sfx", sfx);
            Set(controller, "router", router);
            Set(controller, "menu", menu);
            Set(controller, "levelSelect", levelSelect);
            Set(controller, "hud", hud);
            Set(controller, "pause", pause);
            Set(controller, "results", results);
            Set(controller, "trails", trails);
            Set(controller, "settings", settings);

            // The menu opens first; the router switches the rest on.
            foreach (var screen in new Component[] { levelSelect, trails, settings, hud, pause, results })
                screen.gameObject.SetActive(false);
            canvas.transform.SetAsLastSibling();
            EditorSceneManager.MarkSceneDirty(scene);
        }

        // Entry point for -executeMethod; a nonzero exit tells the caller the scene was not built.
        public static void CIBuild()
        {
            try
            {
                Build();
                Debug.Log("[Inkleap] SCENE OK");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        static Camera BuildCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Palette.Paper;
            // A 2D unlit page needs neither HDR nor MSAA, and LDR targets are cheaper on phones.
            camera.allowHDR = false;
            camera.allowMSAA = false;
            go.transform.position = new Vector3(0f, 0f, CameraDepth);
            go.AddComponent<AudioListener>();
            go.AddComponent<CameraRig>();
            return camera;
        }

        static Canvas BuildCanvas(out RectTransform safe)
        {
            var go = new GameObject("UI", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(L.Width, L.Height);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = L.MatchWidthOrHeight;
            go.AddComponent<GraphicRaycaster>();
            safe = Stretch("SafeArea", go.transform);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            return canvas;
        }

        static void BuildEventSystem()
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            // With no actions assigned the module picks the default UI actions itself when it enables.
            go.AddComponent<InputSystemUIInputModule>();
        }

        static MenuScreen BuildMenu(Transform parent)
        {
            RectTransform screen = Stretch("Menu", parent);
            RectTransform mountains = Stretch("Mountains", screen);
            mountains.anchorMin = new Vector2(0f, 1f - L.Menu.MountainsBottom / L.Height);
            mountains.anchorMax = new Vector2(1f, 1f - L.Menu.MountainsTop / L.Height);
            Decor(mountains, "menu_hills", false);
            Decor(Place("Moon", screen, L.Menu.Moon), SpriteKeys.EnsoMoon, true);
            RectTransform ground = Stretch("Ground", screen);
            float groundTop = 1f - (L.Menu.GroundY - L.Menu.GroundHeight / 2f) / L.Height;
            ground.anchorMin = new Vector2(0f, groundTop - L.Menu.GroundHeight / L.Height);
            ground.anchorMax = new Vector2(1f, groundTop);
            Decor(ground, SpriteKeys.GroundStroke, false);
            for (int i = 0; i < 3; i++)
                Decor(Place("Thorn" + i, screen, L.Menu.Thorn.Offset(i * L.Menu.ThornStep, 0)), SpriteKeys.Thorn0, true);
            var trailDots = new List<Object>();
            var trailAges = new List<float>();
            MenuTrail(screen, trailDots, trailAges);
            Decor(Place("Pip", screen, L.Menu.Pip), SpriteKeys.Pip, true);

            var title = Label("Title", Place("Title", screen, L.Menu.Title), _fonts.Display, L.Menu.TitleSize, Palette.Ink, Strings.Title);
            var tagline = Label("Tagline", Place("Tagline", screen, L.Menu.Tagline), _fonts.Serif, L.Menu.TaglineSize, Palette.Ink2, Strings.Tagline);
            Button play = Pill("PlayButton", screen, L.Menu.Play, Strings.Play, L.Menu.PlaySize);
            var playLabel = Label("PlayLabel", Place("PlayLabel", screen, L.Menu.PlayLabel), _fonts.SansBold, L.Menu.PlayLabelSize, Palette.Ink, "");
            Button levels = Stroke("LevelsButton", screen, L.Menu.Levels, Strings.Levels, L.Menu.ItemSize);
            Button trailsButton = Stroke("TrailsButton", screen, L.Menu.Levels.Offset(0, L.Menu.ItemStep), Strings.Trails, L.Menu.ItemSize);
            Button settingsButton = Stroke("SettingsButton", screen, L.Menu.Levels.Offset(0, 2 * L.Menu.ItemStep), Strings.Settings, L.Menu.ItemSize);
            var total = Label("BlossomTotal", Place("BlossomTotal", screen, L.Menu.Total), _fonts.SansBold, L.Menu.TotalSize, Palette.Ink, "");
            StoreButton removeAds = Store(TextButton(Place("RemoveAdsButton", screen, L.Menu.RemoveAds), null, L.Menu.RemoveAdsSize,
                Palette.Ink2, Strings.RemoveAdsLabel(null), _fonts.Sans));
            for (int i = 0; i < 3; i++)
                Decor(Place("Blossom" + i, screen, L.Menu.Blossom.Offset(i * L.Menu.BlossomStep, 0)), SpriteKeys.Blossom, true);

            var menu = screen.gameObject.AddComponent<MenuScreen>();
            Set(menu, "title", title);
            Set(menu, "tagline", tagline);
            Set(menu, "playButton", play);
            Set(menu, "playLabel", playLabel);
            Set(menu, "levelsButton", levels);
            Set(menu, "trailsButton", trailsButton);
            Set(menu, "settingsButton", settingsButton);
            Set(menu, "blossomTotal", total);
            Set(menu, "removeAds", removeAds);
            SetArray(menu, "trailDots", trailDots.ToArray());
            SetFloats(menu, "trailAges", trailAges.ToArray());
            menu.TintTrail(Palette.TrailTint(0));
            return menu;
        }

        // Oldest sample first as the concept draws it, so the newer ink lies on top; bristles thin out with the run's own rule.
        static void MenuTrail(Transform screen, List<Object> dots, List<float> ages)
        {
            int n = L.Menu.TrailSamples;
            for (int i = 0; i < n; i++)
            {
                float age = (float)(n - 1 - i) / n;
                float radius = ViewMath.TrailInkRadius(L.Menu.TrailRadius, age);
                float size = ViewMath.TrailBristleDiameter(radius) / ViewLayout.TrailDotFill;
                float x = L.Menu.TrailStart.x + i * L.Menu.TrailStep;
                float y = L.Menu.TrailStart.y - L.Menu.TrailRise * Mathf.Sin(Mathf.PI * i / L.Menu.TrailArc);
                for (int b = 0; b < ViewLayout.TrailBristles.Length; b++)
                {
                    if (!ViewMath.TrailBristleShown(age, ViewMath.Noise(i, b))) continue;
                    var box = new Box(x, y + ViewLayout.TrailBristles[b] * radius, size, size);
                    dots.Add(Decor(Place("Trail" + i + "_" + b, screen, box), SpriteKeys.TrailDot, true));
                    ages.Add(age);
                }
            }
        }

        static LevelSelectScreen BuildLevelSelect(Transform parent)
        {
            RectTransform screen = Stretch("LevelSelect", parent);
            Button back = IconButton("BackButton", screen, L.LevelSelect.Back, "icon_back");
            Label("Title", Place("Title", screen, L.LevelSelect.Title), _fonts.Display, L.LevelSelect.TitleSize, Palette.Ink, Strings.Levels);
            var total = Label("Total", Place("Total", screen, L.LevelSelect.Total), _fonts.SansBold, L.LevelSelect.TotalSize, Palette.Ink, "");
            Label("Footer", Place("Footer", screen, L.LevelSelect.Footer), _fonts.Serif, L.LevelSelect.FooterSize, Palette.Ink2, Strings.LevelsFooter);

            var points = L.LevelSelect.Nodes;
            for (int i = 0; i + 1 < points.Length; i++) PathSegment(screen, i, points[i], points[i + 1]);

            var nodes = new Object[points.Length];
            for (int i = 0; i < points.Length; i++)
                nodes[i] = BuildNode(screen, i, new Box(points[i].x, points[i].y, L.LevelSelect.NodeSize, L.LevelSelect.NodeSize));

            RectTransform pip = Place("Pip", screen, new Box(points[0].x, points[0].y, L.LevelSelect.NodeSize, L.LevelSelect.NodeSize));
            Decor(Local("Drop", pip, L.LevelSelect.Pip), SpriteKeys.Pip, true);

            var select = screen.gameObject.AddComponent<LevelSelectScreen>();
            Set(select, "backButton", back);
            Set(select, "totalLabel", total);
            SetArray(select, "nodes", nodes);
            Set(select, "pipMarker", pip);
            SetArt(select);
            return select;
        }

        static void PathSegment(Transform parent, int index, Vector2 from, Vector2 to)
        {
            Vector2 mid = (from + to) / 2f;
            Vector2 d = to - from;
            RectTransform rect = Place("Path" + index, parent, new Box(mid.x, mid.y, d.magnitude, L.LevelSelect.PathThickness));
            // Mockup y runs down the page, so the angle is taken against the flipped difference.
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg);
            Decor(rect, "path", false);
        }

        static LevelNode BuildNode(Transform parent, int index, Box box)
        {
            RectTransform rect = Place("Node" + (index + 1), parent, box);
            var ring = rect.gameObject.AddComponent<Image>();
            ring.sprite = Sprite("node");
            ring.preserveAspect = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = ring;
            NeutralDisabled(button);
            var number = Label("Number", Stretch("Number", rect), _fonts.Display, L.LevelSelect.NumberSize, Palette.Ink, (index + 1).ToString());
            var nameLabel = Label("Name", Local("Name", rect, L.LevelSelect.Name), _fonts.SansBold, L.LevelSelect.NameSize, Palette.Ink, "");
            var status = Label("Status", Local("Status", rect, L.LevelSelect.Status), _fonts.Sans, L.LevelSelect.StatusSize, Palette.Ink, "");
            var blossoms = new Object[LevelBuilder.BlossomsPerLevel];
            for (int i = 0; i < blossoms.Length; i++)
                blossoms[i] = Decor(Local("Blossom" + i, rect, L.LevelSelect.Blossom.Offset(i * L.LevelSelect.BlossomStep, 0)), SpriteKeys.Blossom, true);
            RectTransform seal = Local("Seal", rect, L.LevelSelect.Seal);
            seal.localRotation = Quaternion.Euler(0f, 0f, L.SealTilt);
            Decor(seal, "seal_clear", true);

            var node = rect.gameObject.AddComponent<LevelNode>();
            Set(node, "button", button);
            Set(node, "ring", ring);
            Set(node, "number", number);
            Set(node, "nameLabel", nameLabel);
            Set(node, "status", status);
            SetArray(node, "blossoms", blossoms);
            Set(node, "seal", seal.gameObject);
            return node;
        }

        static TrailsScreen BuildTrails(Transform parent)
        {
            RectTransform screen = Stretch("Trails", parent);
            Button back = IconButton("BackButton", screen, L.LevelSelect.Back, "icon_back");
            Label("Title", Place("Title", screen, L.LevelSelect.Title), _fonts.Display, L.LevelSelect.TitleSize, Palette.Ink, Strings.Trails);
            var total = Label("Total", Place("Total", screen, L.LevelSelect.Total), _fonts.SansBold, L.LevelSelect.TotalSize, Palette.Ink, "");
            var cards = new Object[TrailCatalog.All.Count];
            for (int i = 0; i < cards.Length; i++) cards[i] = BuildTrailCard(screen, i);

            var trails = screen.gameObject.AddComponent<TrailsScreen>();
            Set(trails, "backButton", back);
            Set(trails, "totalLabel", total);
            SetArray(trails, "cards", cards);
            return trails;
        }

        static TrailCard BuildTrailCard(Transform parent, int index)
        {
            RectTransform rect = Place("Trail" + index, parent, L.Trails.Card.Offset(index * L.Trails.CardStep, 0));
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = Sprite("card");
            image.type = Image.Type.Sliced;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            NeutralDisabled(button);
            var swatch = Decor(Local("Swatch", rect, L.Trails.Swatch), "btn_stroke", false);
            var nameLabel = Label("Name", Local("Name", rect, L.Trails.Name), _fonts.SansBold, L.Trails.NameSize, Palette.Ink, TrailCatalog.All[index].Name);
            var status = Label("Status", Local("Status", rect, L.Trails.Status), _fonts.Sans, L.Trails.StatusSize, Palette.Ink2, "");
            RectTransform lockIcon = Local("Lock", rect, L.Trails.Lock);
            Decor(lockIcon, "icon_lock", true);
            RectTransform check = Local("Selected", rect, L.Trails.Check);
            Decor(check, "icon_check", true);

            var card = rect.gameObject.AddComponent<TrailCard>();
            Set(card, "button", button);
            Set(card, "swatch", swatch);
            Set(card, "nameLabel", nameLabel);
            Set(card, "status", status);
            Set(card, "selectedMark", check.gameObject);
            Set(card, "lockIcon", lockIcon.gameObject);
            return card;
        }

        static SettingsScreen BuildSettings(Transform parent)
        {
            RectTransform screen = Stretch("Settings", parent);
            Button back = IconButton("BackButton", screen, L.LevelSelect.Back, "icon_back");
            Label("Title", Place("Title", screen, L.LevelSelect.Title.Offset(L.LevelSelect.Title.W / 4f, 0)), _fonts.Display, L.LevelSelect.TitleSize, Palette.Ink, Strings.Settings);

            Slider music = SettingsSlider(screen, 0, Strings.Music);
            Slider sfx = SettingsSlider(screen, 1, Strings.Sfx);
            SettingsLabel(screen, 2, Strings.Haptics);
            Button haptics = Stroke("HapticsButton", screen, Row(2, L.Settings.Toggle), Strings.On, L.Settings.LabelSize);
            SettingsLabel(screen, 3, Strings.Calibration);
            Stepper calibration = BuildStepper(screen, Row(3, L.Settings.Stepper));
            Button restore = Stroke("RestoreButton", screen, L.Settings.Restore, Strings.RestorePurchase, L.Settings.LabelSize);
            Button privacy = Stroke("PrivacyButton", screen, L.Settings.Privacy, Strings.Privacy, L.Settings.LabelSize);
            Button adChoices = Stroke("AdChoicesButton", screen, L.Settings.AdChoices, Strings.AdChoices, L.Settings.LabelSize);
            StoreButton removeAds = Store(Stroke("RemoveAdsButton", screen, L.Settings.RemoveAds, Strings.RemoveAdsLabel(null), L.Settings.LabelSize));
            var message = Label("Message", Place("Message", screen, L.Settings.Message), _fonts.Sans, L.Settings.MessageSize, Palette.Ink2, "");

            var settings = screen.gameObject.AddComponent<SettingsScreen>();
            Set(settings, "backButton", back);
            Set(settings, "musicSlider", music);
            Set(settings, "sfxSlider", sfx);
            Set(settings, "hapticsButton", haptics);
            Set(settings, "hapticsLabel", haptics.GetComponentInChildren<Text>());
            Set(settings, "calibration", calibration);
            Set(settings, "restoreButton", restore);
            Set(settings, "privacyButton", privacy);
            Set(settings, "adChoicesButton", adChoices);
            Set(settings, "removeAds", removeAds);
            Set(settings, "message", message);
            return settings;
        }

        static Box Row(int row, Vector2 size) =>
            new Box(L.Settings.ControlX, L.Settings.FirstRowY + row * L.Settings.RowStep, size.x, size.y);

        static void SettingsLabel(Transform parent, int row, string text)
        {
            var box = new Box(L.Settings.LabelX, L.Settings.FirstRowY + row * L.Settings.RowStep, L.Settings.Label.x, L.Settings.Label.y);
            Label("Label" + row, Place("Label" + row, parent, box), _fonts.SansBold, L.Settings.LabelSize, Palette.Ink, text);
        }

        static Slider SettingsSlider(Transform parent, int row, string text)
        {
            SettingsLabel(parent, row, text);
            RectTransform rect = Place("Slider" + row, parent, Row(row, L.Settings.Slider));
            Decor(Stretch("Background", rect), "progress_bg", false);
            RectTransform fillArea = Stretch("FillArea", rect);
            RectTransform fill = Stretch("Fill", fillArea);
            Decor(fill, "progress_fill", false);
            RectTransform handleArea = Stretch("HandleArea", rect);
            RectTransform handle = Stretch("Handle", handleArea);
            handle.sizeDelta = new Vector2(L.Settings.Handle.x, 0f);
            handle.anchorMin = new Vector2(0f, 0f);
            handle.anchorMax = new Vector2(0f, 1f);
            var knob = Decor(handle, SpriteKeys.Pip, true);
            knob.raycastTarget = true;
            var slider = rect.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = knob;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
        }

        static Stepper BuildStepper(Transform parent, Box box)
        {
            RectTransform rect = Place("Stepper", parent, box);
            var size = L.Stepper.Button;
            Button minus = Stroke(Local("Minus", rect, new Box(-L.Stepper.ButtonOffset, 0, size.x, size.y)), "-", L.Stepper.SignSize, _fonts.SansBold);
            Button plus = Stroke(Local("Plus", rect, new Box(L.Stepper.ButtonOffset, 0, size.x, size.y)), "+", L.Stepper.SignSize, _fonts.SansBold);
            var value = Label("Value", Local("Value", rect, new Box(0, 0, L.Stepper.Value.x, L.Stepper.Value.y)), _fonts.SansBold, L.Stepper.ValueSize, Palette.Ink, "");
            var stepper = rect.gameObject.AddComponent<Stepper>();
            Set(stepper, "minus", minus);
            Set(stepper, "plus", plus);
            Set(stepper, "value", value);
            return stepper;
        }

        static Hud BuildHud(Transform parent)
        {
            RectTransform screen = Stretch("Hud", parent);
            Button pauseButton = IconButton("PauseButton", screen, L.Hud.Pause, "icon_pause");
            RectTransform bar = Place("Progress", screen, L.Hud.Bar);
            Decor(bar, "progress_bg", false);
            var fill = Decor(Stretch("Fill", bar), "progress_fill", false);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 0f;
            RectTransform best = Stretch("Best", bar);
            best.anchorMin = new Vector2(0f, 0.5f);
            best.anchorMax = new Vector2(0f, 0.5f);
            best.sizeDelta = L.Hud.BestMarker;
            Decor(best, "best_marker", false);
            var percent = Label("Percent", Place("Percent", screen, L.Hud.Percent), _fonts.SansBold, L.Hud.PercentSize, Palette.Ink, "");
            var tryLabel = Label("Try", Place("Try", screen, L.Hud.Try), _fonts.Sans, L.Hud.TrySize, Palette.Ink2, "");
            tryLabel.alignment = TextAnchor.MiddleLeft;
            var blossoms = new Object[LevelBuilder.BlossomsPerLevel];
            for (int i = 0; i < blossoms.Length; i++)
                blossoms[i] = Decor(Place("Blossom" + i, screen, L.Hud.Blossom.Offset(i * L.Hud.BlossomStep, 0)), "blossom_empty", true);
            var banner = Label("TryBanner", Place("TryBanner", screen, L.Hud.TryBanner), _fonts.Display, L.Hud.TryBannerSize, Palette.Ink, "");
            RectTransform captionBox = Place("Caption", screen, L.Hud.Caption);
            var captionBack = captionBox.gameObject.AddComponent<Image>();
            captionBack.sprite = Sprite("card");
            captionBack.type = Image.Type.Sliced;
            captionBack.color = new Color(1f, 1f, 1f, L.CaptionAlpha);
            captionBack.raycastTarget = false;
            var caption = Label("Text", Stretch("Text", captionBox), _fonts.Display, L.Hud.CaptionSize, Palette.Ink, "");

            RectTransform offerRect = Stretch("ContinueOffer", screen);
            Button accept = Pill("AcceptButton", offerRect, L.Hud.Continue, Strings.Continue, L.Hud.ContinueSize);
            var offer = offerRect.gameObject.AddComponent<ContinueOfferScreen>();
            Set(offer, "acceptButton", accept);
            offerRect.gameObject.SetActive(false);

            var hud = screen.gameObject.AddComponent<Hud>();
            Set(hud, "pauseButton", pauseButton);
            Set(hud, "fill", fill);
            Set(hud, "bestMarker", best);
            Set(hud, "percentLabel", percent);
            Set(hud, "tryLabel", tryLabel);
            Set(hud, "tryBanner", banner);
            Set(hud, "caption", caption);
            Set(hud, "captionBox", captionBox.gameObject);
            SetArray(hud, "blossoms", blossoms);
            Set(hud, "continueOffer", offer);
            SetArt(hud);
            return hud;
        }

        static PauseScreen BuildPause(Transform parent)
        {
            RectTransform screen = Overlay("Pause", parent);
            Card(screen, L.Card.Pause);
            Label("Title", Place("Title", screen, L.Card.PauseTitle), _fonts.Display, L.Card.TitleSize, Palette.Ink, Strings.Paused);
            Button resume = Pill("ResumeButton", screen, L.Card.Resume, Strings.Resume, L.Card.PillSize);
            Button restart = Stroke("RestartButton", screen, L.Card.Restart, Strings.Restart, L.Card.StrokeSize);
            Button levels = Stroke("LevelsButton", screen, L.Card.Levels, Strings.Levels, L.Card.StrokeSize);
            Label("CalibrationLabel", Place("CalibrationLabel", screen, L.Card.CalibrationLabel), _fonts.Sans, L.Card.SmallSize, Palette.Ink2, Strings.Calibration);
            Stepper calibration = BuildStepper(screen, L.Card.Stepper);

            var pause = screen.gameObject.AddComponent<PauseScreen>();
            Set(pause, "resumeButton", resume);
            Set(pause, "restartButton", restart);
            Set(pause, "levelsButton", levels);
            Set(pause, "calibration", calibration);
            return pause;
        }

        static ResultsScreen BuildResults(Transform parent)
        {
            RectTransform screen = Overlay("Results", parent);
            Card(screen, L.Card.Results);
            var nameLabel = Label("Name", Place("Name", screen, L.Card.ResultsName), _fonts.Display, L.Card.TitleSize, Palette.Ink, "");
            var line = Label("Line", Place("Line", screen, L.Card.ResultsLine), _fonts.SansBold, L.Card.LineSize, Palette.Ink, "");
            var blossoms = new Object[LevelBuilder.BlossomsPerLevel];
            for (int i = 0; i < blossoms.Length; i++)
                blossoms[i] = Decor(Place("Blossom" + i, screen, L.Card.ResultsBlossom.Offset(i * L.Card.ResultsBlossomStep, 0)), "blossom_empty", true);
            var assisted = Label("Assisted", Place("Assisted", screen, L.Card.Assisted), _fonts.Sans, L.Card.SmallSize, Palette.Ink3, Strings.Assisted);
            Button retry = Stroke("RetryButton", screen, L.Card.Retry, Strings.Retry, L.Card.StrokeSize);
            Button next = Pill("NextButton", screen, L.Card.Next, Strings.Next, L.Card.PillSize);
            Button menuButton = IconButton("MenuButton", screen, L.Card.Menu, "icon_home");
            RectTransform seal = Place("Seal", screen, L.Card.Seal);
            seal.localRotation = Quaternion.Euler(0f, 0f, L.SealTilt);
            Decor(seal, "seal_clear", true);

            var results = screen.gameObject.AddComponent<ResultsScreen>();
            Set(results, "nameLabel", nameLabel);
            Set(results, "lineLabel", line);
            Set(results, "assistedLabel", assisted);
            Set(results, "seal", seal.gameObject);
            SetArray(results, "blossoms", blossoms);
            Set(results, "retryButton", retry);
            Set(results, "nextButton", next);
            Set(results, "menuButton", menuButton);
            SetArt(results);
            return results;
        }

        static void SetArt(Object target)
        {
            Set(target, "art.nodeOpen", Sprite("node"));
            Set(target, "art.nodeLocked", Sprite("node_locked"));
            Set(target, "art.blossomOn", Sprite(SpriteKeys.Blossom));
            Set(target, "art.blossomOff", Sprite("blossom_empty"));
        }

        // A paper wash over the run, which also swallows taps meant for the HUD below it.
        static RectTransform Overlay(string name, Transform parent)
        {
            RectTransform screen = Stretch(name, parent);
            var dim = screen.gameObject.AddComponent<Image>();
            dim.color = new Color(Palette.Paper.r, Palette.Paper.g, Palette.Paper.b, L.DimAlpha);
            return screen;
        }

        static void Card(Transform parent, Box box)
        {
            var image = Place("Card", parent, box).gameObject.AddComponent<Image>();
            image.sprite = Sprite("card");
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
        }

        static Button Pill(string name, Transform parent, Box box, string text, int size) =>
            TextButton(Place(name, parent, box), "btn_red", size, Palette.Paper, text);

        static Button Stroke(string name, Transform parent, Box box, string text, int size) =>
            Stroke(Place(name, parent, box), text, size);

        static Button Stroke(RectTransform rect, string text, int size, Font font = null)
        {
            Button button = TextButton(rect, null, size, Palette.Ink, text, font);
            Vector2 s = rect.sizeDelta;
            RectTransform under = Local("Underline", rect, new Box(0, s.y / 2f, s.x * L.UnderlineWidth, L.UnderlineHeight));
            Decor(under, "btn_stroke", false);
            return button;
        }

        static Button TextButton(RectTransform rect, string spriteKey, int size, Color color, string text, Font font = null)
        {
            var image = rect.gameObject.AddComponent<Image>();
            if (spriteKey != null)
            {
                image.sprite = Sprite(spriteKey);
            }
            else
            {
                // An invisible hit area: the stroke under the word is the button's look.
                image.color = Color.clear;
            }
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Label("Label", Stretch("Label", rect), font ? font : _fonts.Display, size, color, text);
            return button;
        }

        static StoreButton Store(Button button)
        {
            var store = button.gameObject.AddComponent<StoreButton>();
            Set(store, "button", button);
            Set(store, "label", button.GetComponentInChildren<Text>());
            return store;
        }

        static Button IconButton(string name, Transform parent, Box box, string spriteKey)
        {
            RectTransform rect = Place(name, parent, box);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = Sprite(spriteKey);
            image.preserveAspect = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            return button;
        }

        // A locked node or card keeps its own drawing instead of the grey of a disabled button.
        static void NeutralDisabled(Button button)
        {
            ColorBlock colors = button.colors;
            colors.disabledColor = Color.white;
            button.colors = colors;
        }

        static Image Decor(RectTransform rect, string key, bool keepAspect)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = Sprite(key);
            if (image.sprite == null) image.color = Palette.Fallback(key);
            image.preserveAspect = keepAspect;
            image.raycastTarget = false;
            return image;
        }

        static Text Label(string name, RectTransform rect, Font font, int size, Color color, string text)
        {
            var label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.text = text;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            return label;
        }

        // Only real art is baked in; a missing key leaves the image plain rather than pointing at an unsaved runtime sprite.
        static Sprite Sprite(string key) => _library.Has(key) ? _library.Get(key, out _) : null;

        static RectTransform Stretch(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        // On the page: anchored at the box centre as a fraction of the mockup, sized in reference pixels.
        static RectTransform Place(string name, Transform parent, Box box)
        {
            RectTransform rect = Stretch(name, parent);
            var at = new Vector2(box.X / L.Width, 1f - box.Y / L.Height);
            rect.anchorMin = at;
            rect.anchorMax = at;
            rect.sizeDelta = new Vector2(box.W, box.H);
            rect.anchoredPosition = Vector2.zero;
            return rect;
        }

        // Inside a parent: offset from its centre, y down as in the mockups.
        static RectTransform Local(string name, Transform parent, Box box)
        {
            RectTransform rect = Stretch(name, parent);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(box.W, box.H);
            rect.anchoredPosition = new Vector2(box.X, -box.Y);
            return rect;
        }

        static Font LoadFont(string file) => Load<Font>(FontDir + file);

        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException("Missing " + path);
            return asset;
        }

        static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null) throw new InvalidOperationException(target.GetType().Name + " has no serialized field " + field);
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetFloats(Object target, string field, float[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null) throw new InvalidOperationException(target.GetType().Name + " has no serialized field " + field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).floatValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetArray(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null) throw new InvalidOperationException(target.GetType().Name + " has no serialized field " + field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
