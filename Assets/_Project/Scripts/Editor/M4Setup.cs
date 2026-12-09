using ScrapSwarm.Core;
using ScrapSwarm.Data;
using ScrapSwarm.Gameplay;
using ScrapSwarm.Progression;
using ScrapSwarm.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static ScrapSwarm.Editor.SetupUtils;

namespace ScrapSwarm.Editor
{
    /// <summary>
    /// Milestone M4 setup: the Scrap Titan (prefab and data) added to the wave profile, the boss bar and warning on
    /// the HUD, the countdown / pause / end screens, the GameFlow in the Game scene, and a minimal main menu.
    /// Like the earlier setups, it keeps anything that already exists; delete an asset to regenerate it.
    /// </summary>
    public static class M4Setup
    {
        private const string EnemyLayer = "Enemy";
        private const int SortTelegraph = 9;
        private const int SortBoss = 11; // over regular enemies (10)

        // ---------- Source art ----------
        private const string Art = "Assets/_Project/Art/Kenney/";
        private const string TitanSprite = Art + "SpaceShooterExtension/Ships/spaceShips_007.png";
        private const string TitleFontPath = Art + "Fonts/Kenney Future SDF.asset";
        private const string BodyFontPath = Art + "Fonts/Kenney Future Narrow SDF.asset";
        private const string UnlitSpriteMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        // ---------- Assets ----------
        private const string DataFolder = "Assets/_Project/Data/";
        private const string PrefabFolder = "Assets/_Project/Prefabs/";
        private const string DroneDataPath = DataFolder + "Enemies/Drone.asset";
        private const string TitanDataPath = DataFolder + "Enemies/ScrapTitan.asset";
        private const string WaveProfilePath = DataFolder + "Waves/MainRun.asset";
        private const string TitanPrefabPath = PrefabFolder + "Enemies/ScrapTitan.prefab";
        private const string HudPrefabPath = PrefabFolder + "UI/HUD.prefab";
        private const string FlowScreensPrefabPath = PrefabFolder + "UI/FlowScreens.prefab";
        private const string ScenesFolder = "Assets/_Project/Scenes/";
        private const string GameScenePath = ScenesFolder + SceneNames.Game + ".unity";
        private const string MainMenuScenePath = ScenesFolder + SceneNames.MainMenu + ".unity";

        private static readonly Color Overlay = new Color(0f, 0f, 0f, 0.78f);
        private static readonly Color BossRed = new Color(0.95f, 0.22f, 0.2f);
        private static readonly Color WarningYellow = new Color(1f, 0.82f, 0.2f);
        private static readonly Color TextDim = new Color(0.70f, 0.76f, 0.86f);

        private static TMP_FontAsset titleFont;
        private static TMP_FontAsset bodyFont;

        [MenuItem("Scrap Swarm/Setup/6. Build M4 (boss, game states, end screens, main menu)")]
        private static void BuildM4()
        {
            if (!Ready() || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TitleFontPath);
            bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFontPath);

            // Boss
            EnemyData drone = AssetDatabase.LoadAssetAtPath<EnemyData>(DroneDataPath);
            Enemy titanPrefab = GetOrCreatePrefab<Enemy>(TitanPrefabPath, () => BuildTitan(drone));
            EnemyData titan = GetOrCreateAsset<EnemyData>(TitanDataPath, data => FillTitan(data, titanPrefab));
            AddBossToWaves(titan);

            // UI
            EditPrefab(HudPrefabPath, AddBossHud);
            GameObject flowScreens = GetOrCreatePrefab<Canvas>(FlowScreensPrefabPath, BuildFlowScreens).gameObject;

            // Scenes: the menu first, then the Game scene, which is left open.
            Scene menuScene = EditorSceneManager.OpenScene(MainMenuScenePath);
            BuildMainMenu(menuScene);
            EditorSceneManager.SaveScene(menuScene);

            Scene gameScene = EditorSceneManager.OpenScene(GameScenePath);
            WireGameScene(gameScene, flowScreens);
            EditorSceneManager.SaveScene(gameScene);

            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] M4 done. Press Play in the Game scene. Editor keys: F1 = jump to 4:50, F2 = boss -10 % HP.");
        }

        private static bool Ready()
        {
            string missing = "";
            if (AssetDatabase.LoadAssetAtPath<WaveProfile>(WaveProfilePath) == null)
            {
                missing += "\n• The M3 wave profile (run Setup → 5. Build M3 first)";
            }

            if (AssetDatabase.LoadAssetAtPath<EnemyData>(DroneDataPath) == null)
            {
                missing += "\n• The Drone data (run Setup → 3. Build M1 first)";
            }

            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TitleFontPath) == null)
            {
                missing += "\n• The Kenney Future SDF font asset";
            }

            if (missing.Length == 0)
            {
                return true;
            }

            EditorUtility.DisplayDialog("Scrap Swarm setup", "Missing:" + missing, "OK");
            return false;
        }

        // ---------- Boss ----------

        private static GameObject BuildTitan(EnemyData minion)
        {
            int layer = LayerMask.NameToLayer(EnemyLayer);
            var go = new GameObject("ScrapTitan") { layer = layer };

            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.mass = 50f; // the player (mass 3) can't shove it around

            var collider = go.AddComponent<CircleCollider2D>();
            collider.radius = 1.5f;

            // The sprite is 1.72 units wide; at 2.4× the Titan is about 4 units across, clearly the biggest thing on screen.
            SpriteRenderer visual = CreateSpriteChild(go.transform, "Visual", TitanSprite, SortBoss, layer);
            visual.transform.localScale = Vector3.one * 2.4f;

            // The charge telegraph: a wide, faint red lane showing exactly where the Titan will go.
            var lineGo = new GameObject("ChargeLine") { layer = layer };
            lineGo.transform.SetParent(go.transform, false);
            var line = lineGo.AddComponent<LineRenderer>();
            line.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(UnlitSpriteMaterial);
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.widthMultiplier = 1.6f;
            line.startColor = new Color(1f, 0.2f, 0.2f, 0.4f);
            line.endColor = new Color(1f, 0.2f, 0.2f, 0.05f);
            line.sortingOrder = SortTelegraph;
            line.enabled = false;

            var titan = go.AddComponent<TitanBoss>();
            SetField(titan, "spriteRenderer", visual);
            SetField(titan, "chargeLine", line);
            SetField(titan, "minion", minion);
            SetFloat(titan, "hitPunchScale", 1.05f);  // a big punch on a big sprite looks like a jump
            SetFloat(titan, "knockbackTaken", 0.05f); // hits barely move it
            return go;
        }

        private static void FillTitan(EnemyData data, Enemy prefab)
        {
            // Spec 4.7: 2500 HP, speed 1.2, contact damage 25. A large scrap drop as a last reward before Victory.
            data.id = "scrap_titan";
            data.displayName = "Scrap Titan";
            data.prefab = prefab;
            data.maxHp = 2500f;
            data.moveSpeed = 1.2f;
            data.contactDamage = 25f;
            data.drop = ScrapSize.Large;
            data.rareDrop = ScrapSize.Large;
            data.rareDropChance = 0f;
        }

        private static void AddBossToWaves(EnemyData titan)
        {
            var waves = AssetDatabase.LoadAssetAtPath<WaveProfile>(WaveProfilePath);
            if (waves.boss != null)
            {
                return;
            }

            waves.boss = titan;
            waves.bossTime = 300f;
            waves.bossWarningTime = 3f;
            EditorUtility.SetDirty(waves);
            Debug.Log("[Setup] Updated " + WaveProfilePath + " (boss at 5:00)");
        }

        // ---------- HUD: boss bar and warning ----------

        private static bool AddBossHud(GameObject hud)
        {
            bool changed = false;

            if (hud.transform.Find("BossBar") == null)
            {
                BuildBossBar(hud.transform);
                changed = true;
            }

            if (hud.transform.Find("BossWarning") == null)
            {
                BuildBossWarning(hud.transform);
                changed = true;
            }

            return changed;
        }

        private static void BuildBossBar(Transform hud)
        {
            // Top centre, under the run timer.
            RectTransform root = CreateRect("BossBar", hud);
            Place(root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -105f), new Vector2(900f, 80f));

            RectTransform content = CreateRect("Content", root);
            Stretch(content);

            TextMeshProUGUI nameLabel = CreateText("Name", content, "SCRAP TITAN", titleFont, 34f, TextMain, TextAlignmentOptions.Left);
            Place(nameLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(600f, 44f));

            TextMeshProUGUI phaseLabel = CreateText("Phase", content, "PHASE 1", bodyFont, 30f, TextDim, TextAlignmentOptions.Right);
            Place(phaseLabel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(300f, 44f));

            Image back = CreateImage("Back", content, new Color(0f, 0f, 0f, 0.65f));
            Place(back.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(900f, 28f));
            back.raycastTarget = false;

            Image fill = CreateImage("Fill", back.rectTransform, BossRed);
            fill.rectTransform.pivot = new Vector2(0f, 0.5f); // scale from the left edge
            Stretch(fill.rectTransform, 4f);
            fill.raycastTarget = false;

            // Ticks where the phases change, so the player can see the next one coming.
            AddTick(back.rectTransform, 0.66f);
            AddTick(back.rectTransform, 0.33f);

            var view = root.gameObject.AddComponent<BossHealthBarView>();
            SetField(view, "content", content.gameObject);
            SetField(view, "fill", fill.rectTransform);
            SetField(view, "nameLabel", nameLabel);
            SetField(view, "phaseLabel", phaseLabel);
        }

        private static void AddTick(RectTransform bar, float fraction)
        {
            Image tick = CreateImage("PhaseTick", bar, new Color(1f, 1f, 1f, 0.75f));
            tick.rectTransform.anchorMin = new Vector2(fraction, 0f);
            tick.rectTransform.anchorMax = new Vector2(fraction, 1f);
            tick.rectTransform.sizeDelta = new Vector2(4f, 8f);
            tick.raycastTarget = false;
        }

        private static void BuildBossWarning(Transform hud)
        {
            RectTransform root = CreateRect("BossWarning", hud);
            Place(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 230f), new Vector2(1200f, 130f));

            Image strip = CreateImage("Content", root, new Color(0.35f, 0.03f, 0.03f, 0.8f));
            Stretch(strip.rectTransform);
            strip.raycastTarget = false;
            var group = strip.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            TextMeshProUGUI label = CreateText("Label", strip.transform, "TITAN APPROACHING", titleFont, 64f, WarningYellow, TextAlignmentOptions.Center);
            Stretch(label.rectTransform);

            // No bundled font has the ⚠ glyph, so the warning sign is built from UI: a yellow diamond with a "!".
            AddWarningSign(strip.transform, -510f);
            AddWarningSign(strip.transform, 510f);

            SetField(root.gameObject.AddComponent<BossWarningView>(), "content", group);
        }

        private static void AddWarningSign(Transform parent, float x)
        {
            Image diamond = CreateImage("WarningSign", parent, WarningYellow);
            Place(diamond.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(70f, 70f));
            diamond.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            diamond.raycastTarget = false;

            TextMeshProUGUI mark = CreateText("Mark", diamond.transform, "!", titleFont, 60f, new Color(0.15f, 0.05f, 0.05f), TextAlignmentOptions.Center);
            Stretch(mark.rectTransform);
            mark.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -45f); // upright again
        }

        // ---------- Countdown, pause and end screens ----------

        private static GameObject BuildFlowScreens()
        {
            GameObject root = CreateCanvas("FlowScreens", 20); // above the HUD (0) and the level-up screen (10)

            // Pause button, top right. No keyboard/gamepad navigation: those pause with Escape / Start.
            Button pauseButton = CreateButton(root.transform, "PauseButton", Vector2.zero, Vector2.zero, titleFont, out TextMeshProUGUI pauseLabel);
            Place((RectTransform)pauseButton.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(110f, 110f));
            pauseButton.navigation = new Navigation { mode = Navigation.Mode.None };
            pauseLabel.text = "II";
            pauseLabel.fontSize = 48f;

            TextMeshProUGUI countdown = CreateText("Countdown", root.transform, "3", titleFont, 220f, TextMain, TextAlignmentOptions.Center);
            Place(countdown.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(800f, 300f));
            countdown.textWrappingMode = TextWrappingModes.NoWrap;

            // Pause panel
            Image pausePanel = CreateImage("PausePanel", root.transform, Overlay);
            Stretch(pausePanel.rectTransform);
            TextMeshProUGUI pauseTitle = CreateText("Title", pausePanel.transform, "PAUSED", titleFont, 110f, TextMain, TextAlignmentOptions.Center);
            Place(pauseTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(1000f, 140f));
            Button resume = MenuButton(pausePanel.transform, "ResumeButton", "Resume", new Vector2(0f, 30f));
            Button quit = MenuButton(pausePanel.transform, "QuitButton", "Quit to menu", new Vector2(0f, -100f));

            // End panel (Victory / Defeat)
            Image endPanel = CreateImage("EndPanel", root.transform, Overlay);
            Stretch(endPanel.rectTransform);
            TextMeshProUGUI endTitle = CreateText("Title", endPanel.transform, "VICTORY", titleFont, 130f, TextMain, TextAlignmentOptions.Center);
            Place(endTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(1200f, 160f));
            TextMeshProUGUI stats = CreateText("Stats", endPanel.transform, "Time survived   5:00", bodyFont, 48f, TextMain, TextAlignmentOptions.Center);
            Place(stats.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(1000f, 320f));
            stats.lineSpacing = 20f;
            Button retry = MenuButton(endPanel.transform, "RetryButton", "Retry", new Vector2(-260f, -270f));
            Button menu = MenuButton(endPanel.transform, "MenuButton", "Menu", new Vector2(260f, -270f));

            var countdownView = root.AddComponent<CountdownView>();
            SetField(countdownView, "label", countdown);

            var pause = root.AddComponent<PauseScreen>();
            SetField(pause, "panel", pausePanel.gameObject);
            SetField(pause, "pauseButton", pauseButton);
            SetField(pause, "resumeButton", resume);
            SetField(pause, "quitButton", quit);

            var end = root.AddComponent<RunEndScreen>();
            SetField(end, "panel", endPanel.gameObject);
            SetField(end, "title", endTitle);
            SetField(end, "stats", stats);
            SetField(end, "retryButton", retry);
            SetField(end, "menuButton", menu);
            return root;
        }

        private static Button MenuButton(Transform parent, string name, string text, Vector2 position)
        {
            Button button = CreateButton(parent, name, position, new Vector2(460f, 104f), titleFont, out TextMeshProUGUI label);
            label.text = text;
            label.fontSize = 42f;
            return button;
        }

        /// <summary>A screen-space canvas set up like the HUD: 1920×1080 reference, match 0.5 (spec 2).</summary>
        private static GameObject CreateCanvas(string name, int sortingOrder)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))
            {
                layer = LayerMask.NameToLayer("UI")
            };

            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return root;
        }

        // ---------- Main menu ----------

        private static void BuildMainMenu(Scene scene)
        {
            if (FindRoot(scene, "MainMenu") == null)
            {
                GameObject root = CreateCanvas("MainMenu", 0);
                SceneManager.MoveGameObjectToScene(root, scene);

                TextMeshProUGUI title = CreateText("Title", root.transform, "SCRAP SWARM", titleFont, 150f, TextMain, TextAlignmentOptions.Center);
                Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(1600f, 190f));
                title.textWrappingMode = TextWrappingModes.NoWrap;

                TextMeshProUGUI tagline = CreateText("Tagline", root.transform, "Survive five minutes. Vent the heat. Take down the Titan.",
                    bodyFont, 40f, TextDim, TextAlignmentOptions.Center);
                Place(tagline.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 130f), new Vector2(1600f, 60f));

                Button play = MenuButton(root.transform, "PlayButton", "Play", new Vector2(0f, -60f));
                Button quit = MenuButton(root.transform, "QuitButton", "Quit", new Vector2(0f, -190f));

                var screen = root.AddComponent<MainMenuScreen>();
                SetField(screen, "playButton", play);
                SetField(screen, "quitButton", quit);
            }

            AddEventSystem(scene);
        }

        private static void AddEventSystem(Scene scene)
        {
            if (FindRoot(scene, "EventSystem") != null)
            {
                return;
            }

            // The Input System's UI module: the legacy StandaloneInputModule needs the disabled Input Manager.
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            SceneManager.MoveGameObjectToScene(eventSystem, scene);
        }

        // ---------- Game scene ----------

        private static void WireGameScene(Scene scene, GameObject flowScreensPrefab)
        {
            // M1's temporary "reload on death" object; the GameFlow's Dead and GameOver states replace it.
            GameObject oldRunFlow = FindRoot(scene, "Run Flow");
            if (oldRunFlow != null)
            {
                Object.DestroyImmediate(oldRunFlow);
                Debug.Log("[Setup] Removed the M1 'Run Flow' object (replaced by Game Flow).");
            }

            GameObject screens = FindRoot(scene, "FlowScreens");
            if (screens == null)
            {
                screens = (GameObject)PrefabUtility.InstantiatePrefab(flowScreensPrefab, scene);
            }

            if (FindRoot(scene, "Game Flow") != null)
            {
                return;
            }

            GameObject waves = FindRoot(scene, "Wave Director");
            GameObject progression = FindRoot(scene, "Run Progression");
            if (waves == null || progression == null)
            {
                Debug.LogError("[Setup] The Game scene needs 'Wave Director' (M3) and 'Run Progression' (M2). Run those setups first.");
                return;
            }

            var flow = new GameObject("Game Flow").AddComponent<GameFlow>();
            SceneManager.MoveGameObjectToScene(flow.gameObject, scene);
            SetField(flow, "waves", waves.GetComponent<WaveDirector>());
            SetField(flow, "progression", progression.GetComponent<RunProgression>());
            SetField(flow, "countdown", screens.GetComponent<CountdownView>());
            SetField(flow, "pauseScreen", screens.GetComponent<PauseScreen>());
            SetField(flow, "endScreen", screens.GetComponent<RunEndScreen>());
        }
    }
}
