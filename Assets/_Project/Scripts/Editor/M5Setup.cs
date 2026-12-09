using ScrapSwarm.Core;
using ScrapSwarm.Data;
using ScrapSwarm.Gameplay;
using ScrapSwarm.Progression;
using ScrapSwarm.Save;
using ScrapSwarm.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static ScrapSwarm.Editor.SetupUtils;

namespace ScrapSwarm.Editor
{
    /// <summary>
    /// Milestone M5 setup: the 5 shop items and their catalog, the Settings panel (shared by the main menu and the
    /// pause menu), the full main menu with Shop and Stats, the HUD coin and FPS counters, and the run-start
    /// shop bonuses in the Game scene. Also adds Scrap Swarm → Save menu items for testing.
    /// Like the earlier setups, it keeps anything that already exists, except the M4 placeholder main menu,
    /// which it replaces.
    /// </summary>
    public static class M5Setup
    {
        // ---------- Source art ----------
        private const string Art = "Assets/_Project/Art/Kenney/";
        private const string PowerUps = Art + "SpaceShooterRemastered/Power-ups/";
        private const string CoinSprite = PowerUps + "things_gold.png";
        private const string KnobSprite = Art + "ParticlePack/circle_01.png";
        private const string TitleFontPath = Art + "Fonts/Kenney Future SDF.asset";
        private const string BodyFontPath = Art + "Fonts/Kenney Future Narrow SDF.asset";

        // ---------- Assets ----------
        private const string ShopFolder = "Assets/_Project/Data/Shop/";
        private const string ShopCatalogPath = ShopFolder + "ShopCatalog.asset";
        private const string PrefabFolder = "Assets/_Project/Prefabs/UI/";
        private const string SettingsPrefabPath = PrefabFolder + "SettingsPanel.prefab";
        private const string HudPrefabPath = PrefabFolder + "HUD.prefab";
        private const string FlowScreensPrefabPath = PrefabFolder + "FlowScreens.prefab";
        private const string ScenesFolder = "Assets/_Project/Scenes/";
        private const string GameScenePath = ScenesFolder + SceneNames.Game + ".unity";
        private const string MainMenuScenePath = ScenesFolder + SceneNames.MainMenu + ".unity";

        private static readonly Color Overlay = new Color(0.02f, 0.03f, 0.06f, 0.94f);
        private static readonly Color RowColor = new Color(0.10f, 0.12f, 0.18f, 0.9f);
        private static readonly Color TextDim = new Color(0.70f, 0.76f, 0.86f);
        private static readonly Color Gold = new Color(1f, 0.82f, 0.25f);
        private static readonly Color Accent = new Color(0.30f, 0.85f, 1f);

        private static TMP_FontAsset titleFont;
        private static TMP_FontAsset bodyFont;

        [MenuItem("Scrap Swarm/Setup/7. Build M5 (save, shop, settings, stats, main menu)")]
        private static void BuildM5()
        {
            if (!Ready() || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TitleFontPath);
            bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFontPath);

            ShopCatalog catalog = BuildShopCatalog();
            SettingsScreen settingsPrefab = GetOrCreatePrefab<SettingsScreen>(SettingsPrefabPath, BuildSettingsPanel);

            EditPrefab(HudPrefabPath, AddCounters);
            EditPrefab(FlowScreensPrefabPath, root => AddSettingsToPause(root, settingsPrefab.gameObject));

            // Opening a scene unloads assets nothing in it uses, which leaves earlier references stale (fake null).
            // So the scene steps load what they need again, by path.
            Scene menuScene = EditorSceneManager.OpenScene(MainMenuScenePath);
            BuildMainMenu(menuScene, LoadCatalog(), LoadSettingsPrefab());
            EditorSceneManager.SaveScene(menuScene);

            Scene gameScene = EditorSceneManager.OpenScene(GameScenePath);
            WireGameScene(gameScene, LoadCatalog());
            EditorSceneManager.SaveScene(gameScene);

            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] M5 done. Start from the MainMenu scene to try the shop; Scrap Swarm → Save → Add 1000 coins helps testing.");
        }

        private static ShopCatalog LoadCatalog() => AssetDatabase.LoadAssetAtPath<ShopCatalog>(ShopCatalogPath);

        private static GameObject LoadSettingsPrefab() => AssetDatabase.LoadAssetAtPath<GameObject>(SettingsPrefabPath);

        private static bool Ready()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(FlowScreensPrefabPath) != null &&
                AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TitleFontPath) != null)
            {
                return true;
            }

            EditorUtility.DisplayDialog("Scrap Swarm setup", "Missing the M4 screens or the fonts. Run Setup → 6. Build M4 first.", "OK");
            return false;
        }

        // ---------- Shop data ----------

        private static ShopCatalog BuildShopCatalog()
        {
            // Spec 4.9. Percent amounts are fractions (0.05 = +5 %).
            ShopItemData[] items =
            {
                ShopItem("HullPlating", "hull_plating", "Hull Plating", "+5% starting max HP per level.",
                    "shield_gold.png", ShopEffect.Stat, StatType.MaxHp, true, 0.05f, 5),
                ShopItem("WeaponCalibration", "weapon_calibration", "Weapon Calibration", "+4% damage per level.",
                    "powerupRed_bolt.png", ShopEffect.Stat, StatType.Damage, true, 0.04f, 5),
                ShopItem("SalvageMagnet", "salvage_magnet", "Salvage Magnet", "+0.3 starting magnet radius per level.",
                    "bold_silver.png", ShopEffect.Stat, StatType.MagnetRadius, false, 0.3f, 5),
                ShopItem("CryoCore", "cryo_core", "Cryo Core", "+5% passive cooling per level.",
                    "powerupBlue_bolt.png", ShopEffect.Stat, StatType.Cooling, true, 0.05f, 5),
                ShopItem("RerollChip", "reroll_chip", "Reroll Chip", "+1 level-up reroll per run (max 3).",
                    "powerupYellow_star.png", ShopEffect.Rerolls, StatType.MaxHp, false, 1f, 3),
            };

            return GetOrCreateAsset<ShopCatalog>(ShopCatalogPath, catalog => catalog.items = items);
        }

        private static ShopItemData ShopItem(string fileName, string id, string displayName, string description, string icon,
            ShopEffect effect, StatType stat, bool isPercent, float amount, int maxLevel)
        {
            return GetOrCreateAsset<ShopItemData>(ShopFolder + fileName + ".asset", item =>
            {
                item.id = id;
                item.displayName = displayName;
                item.description = description;
                item.icon = LoadSprite(PowerUps + icon);
                item.effect = effect;
                item.stat = stat;
                item.isPercent = isPercent;
                item.amountPerLevel = amount;
                item.maxLevel = maxLevel;
            });
        }

        // ---------- Settings panel (a prefab nested in the main menu and the pause screen) ----------

        private static GameObject BuildSettingsPanel()
        {
            RectTransform root = CreateRect("SettingsPanel", null);
            Stretch(root);

            Image panel = CreateImage("Panel", root, Overlay);
            Stretch(panel.rectTransform);
            Title(panel.transform, "SETTINGS", 330f);

            Slider music = SliderRow(panel.transform, "MusicRow", "Music", 170f);
            Slider sfx = SliderRow(panel.transform, "SfxRow", "Sound effects", 60f);
            Toggle vibration = ToggleRow(panel.transform, "VibrationRow", "Vibration", -50f);
            Toggle fps = ToggleRow(panel.transform, "FpsRow", "Show FPS", -160f);
            Button back = MenuButton(panel.transform, "BackButton", "Back", new Vector2(0f, -330f));

            var screen = root.gameObject.AddComponent<SettingsScreen>();
            SetField(screen, "panel", panel.gameObject);
            SetField(screen, "musicSlider", music);
            SetField(screen, "sfxSlider", sfx);
            SetField(screen, "vibrationToggle", vibration);
            SetField(screen, "fpsToggle", fps);
            SetField(screen, "vibrationRow", vibration.transform.parent.gameObject);
            SetField(screen, "backButton", back);
            return root.gameObject;
        }

        private static RectTransform Row(Transform parent, string name, string label, float y)
        {
            RectTransform row = CreateRect(name, parent);
            Place(row, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(1100f, 90f));

            TextMeshProUGUI text = CreateText("Label", row, label, titleFont, 44f, TextMain, TextAlignmentOptions.Left);
            Place(text.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(460f, 80f));
            return row;
        }

        private static Slider SliderRow(Transform parent, string name, string label, float y)
        {
            RectTransform row = Row(parent, name, label, y);

            RectTransform root = CreateRect("Slider", row);
            Place(root, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(600f, 36f));

            Image background = CreateImage("Background", root, new Color(0f, 0f, 0f, 0.6f));
            Stretch(background.rectTransform);

            // The Slider moves the fill's and handle's anchors itself; these areas just inset them from the ends.
            RectTransform fillArea = CreateRect("Fill Area", root);
            Stretch(fillArea, 6f);
            Image fill = CreateImage("Fill", fillArea, Accent);
            Stretch(fill.rectTransform); // full height; the Slider sets the horizontal anchors from the value

            RectTransform handleArea = CreateRect("Handle Slide Area", root);
            Stretch(handleArea);
            handleArea.offsetMin = new Vector2(24f, 0f);
            handleArea.offsetMax = new Vector2(-24f, 0f);
            Image handle = CreateImage("Handle", handleArea, Color.white, LoadSprite(KnobSprite));
            handle.rectTransform.sizeDelta = new Vector2(56f, 30f);

            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.8f;
            return slider;
        }

        private static Toggle ToggleRow(Transform parent, string name, string label, float y)
        {
            RectTransform row = Row(parent, name, label, y);

            // White box + colour tint, like the buttons, so it highlights the same way under mouse and gamepad.
            Image box = CreateImage("Toggle", row, Color.white);
            Place(box.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(72f, 72f));

            Image check = CreateImage("Check", box.transform, Accent);
            Stretch(check.rectTransform, 14f);
            check.raycastTarget = false;

            var toggle = box.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box;
            toggle.graphic = check;
            ColorBlock colors = toggle.colors;
            colors.normalColor = ButtonNormal;
            colors.highlightedColor = ButtonHighlighted;
            colors.selectedColor = ButtonHighlighted;
            colors.pressedColor = ButtonPressed;
            toggle.colors = colors;
            return toggle;
        }

        // ---------- HUD: coin counter and FPS counter ----------

        private static bool AddCounters(GameObject hud)
        {
            bool changed = false;

            if (hud.transform.Find("RunCoins") == null)
            {
                // Top right, left of the pause button.
                TextMeshProUGUI coins = CreateText("RunCoins", hud.transform, "0", titleFont, 44f, Gold, TextAlignmentOptions.Right);
                Place(coins.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-160f, -40f), new Vector2(220f, 60f));
                coins.textWrappingMode = TextWrappingModes.NoWrap;
                SetField(coins.gameObject.AddComponent<RunCoinsView>(), "label", coins);

                Image icon = CreateImage("RunCoinsIcon", hud.transform, Color.white, LoadSprite(CoinSprite));
                Place(icon.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-388f, -45f), new Vector2(50f, 50f));
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                changed = true;
            }

            if (hud.transform.Find("Fps") == null)
            {
                TextMeshProUGUI fps = CreateText("Fps", hud.transform, "60 FPS", bodyFont, 30f, TextDim, TextAlignmentOptions.Left);
                Place(fps.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -110f), new Vector2(300f, 44f));
                SetField(fps.gameObject.AddComponent<FpsCounterView>(), "label", fps);
                changed = true;
            }

            return changed;
        }

        // ---------- Pause menu: Settings button and panel ----------

        private static bool AddSettingsToPause(GameObject root, GameObject settingsPrefab)
        {
            Transform pausePanel = root.transform.Find("PausePanel");
            if (pausePanel == null || pausePanel.Find("SettingsButton") != null)
            {
                return false;
            }

            // Make room: Resume, Settings, Quit to menu.
            ((RectTransform)pausePanel.Find("ResumeButton")).anchoredPosition = new Vector2(0f, 60f);
            ((RectTransform)pausePanel.Find("QuitButton")).anchoredPosition = new Vector2(0f, -200f);
            Button settingsButton = MenuButton(pausePanel, "SettingsButton", "Settings", new Vector2(0f, -70f));
            settingsButton.transform.SetSiblingIndex(pausePanel.Find("ResumeButton").GetSiblingIndex() + 1); // tab order

            // Last child, so it draws over the pause panel.
            SettingsScreen settings = InstantiateSettings(settingsPrefab, root.transform);

            var pause = root.GetComponent<PauseScreen>();
            SetField(pause, "settingsButton", settingsButton);
            SetField(pause, "settings", settings);
            return true;
        }

        // ---------- Main menu ----------

        private static void BuildMainMenu(Scene scene, ShopCatalog catalog, GameObject settingsPrefab)
        {
            GameObject existing = FindRoot(scene, "MainMenu");
            if (existing != null)
            {
                if (existing.transform.Find("ShopButton") != null)
                {
                    return; // already the M5 menu
                }

                Object.DestroyImmediate(existing);
                Debug.Log("[Setup] Replaced the M4 placeholder main menu.");
            }

            var root = new GameObject("MainMenu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))
            {
                layer = LayerMask.NameToLayer("UI")
            };
            SceneManager.MoveGameObjectToScene(root, scene);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            TextMeshProUGUI title = CreateText("Title", root.transform, "SCRAP SWARM", titleFont, 150f, TextMain, TextAlignmentOptions.Center);
            Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 340f), new Vector2(1600f, 190f));
            title.textWrappingMode = TextWrappingModes.NoWrap;

            TextMeshProUGUI tagline = CreateText("Tagline", root.transform, "Survive five minutes. Vent the heat. Take down the Titan.",
                bodyFont, 40f, TextDim, TextAlignmentOptions.Center);
            Place(tagline.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 225f), new Vector2(1600f, 60f));

            TextMeshProUGUI coins = CreateText("Coins", root.transform, "0 coins", titleFont, 48f, Gold, TextAlignmentOptions.Right);
            Place(coins.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(600f, 70f));

            Button play = MenuButton(root.transform, "PlayButton", "Play", new Vector2(0f, 90f));
            Button shopButton = MenuButton(root.transform, "ShopButton", "Shop", new Vector2(0f, -30f));
            Button settingsButton = MenuButton(root.transform, "SettingsButton", "Settings", new Vector2(0f, -150f));
            Button statsButton = MenuButton(root.transform, "StatsButton", "Stats", new Vector2(0f, -270f));
            Button quit = MenuButton(root.transform, "QuitButton", "Quit", new Vector2(0f, -390f));

            // Sub-screens come after the buttons, so they draw over the menu and block clicks to it.
            ShopScreen shop = BuildShopPanel(root.transform, catalog);
            StatsScreen stats = BuildStatsPanel(root.transform);
            SettingsScreen settings = InstantiateSettings(settingsPrefab, root.transform);

            var menu = root.AddComponent<MainMenuScreen>();
            SetField(menu, "playButton", play);
            SetField(menu, "shopButton", shopButton);
            SetField(menu, "settingsButton", settingsButton);
            SetField(menu, "statsButton", statsButton);
            SetField(menu, "quitButton", quit);
            SetField(menu, "coinsLabel", coins);
            SetField(menu, "shop", shop);
            SetField(menu, "settings", settings);
            SetField(menu, "stats", stats);
        }

        private static ShopScreen BuildShopPanel(Transform parent, ShopCatalog catalog)
        {
            RectTransform root = CreateRect("ShopScreen", parent);
            Stretch(root);
            Image panel = CreateImage("Panel", root, Overlay);
            Stretch(panel.rectTransform);
            Title(panel.transform, "SHOP", 450f);

            TextMeshProUGUI coins = CreateText("Coins", panel.transform, "0 coins", titleFont, 48f, Gold, TextAlignmentOptions.Center);
            Place(coins.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 375f), new Vector2(800f, 60f));

            var rows = new ShopItemRow[catalog.items.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i] = BuildShopRow(panel.transform, i, 240f - i * 145f);
            }

            Button back = MenuButton(panel.transform, "BackButton", "Back", new Vector2(0f, -470f));

            var screen = root.gameObject.AddComponent<ShopScreen>();
            SetField(screen, "panel", panel.gameObject);
            SetField(screen, "catalog", catalog);
            SetArray(screen, "rows", rows);
            SetField(screen, "coinsLabel", coins);
            SetField(screen, "backButton", back);
            return screen;
        }

        private static ShopItemRow BuildShopRow(Transform parent, int index, float y)
        {
            Image row = CreateImage("Row" + (index + 1), parent, RowColor);
            Place(row.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(1400f, 130f));
            Transform t = row.transform;

            Image icon = CreateImage("Icon", t, Color.white);
            Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(90f, 90f));
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            TextMeshProUGUI title = CreateText("Title", t, "Item", titleFont, 40f, TextMain, TextAlignmentOptions.Left);
            Place(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(150f, 5f), new Vector2(620f, 55f));

            TextMeshProUGUI description = CreateText("Description", t, "Effect", bodyFont, 30f, TextDim, TextAlignmentOptions.Left);
            Place(description.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 1f), new Vector2(150f, 0f), new Vector2(620f, 50f));

            // Up to 5 level pips; the row hides the ones above the item's max level.
            var pips = new Image[5];
            for (int i = 0; i < pips.Length; i++)
            {
                pips[i] = CreateImage("Pip" + (i + 1), t, Color.white);
                Place(pips[i].rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(800f + i * 44f, 0f), new Vector2(32f, 32f));
                pips[i].raycastTarget = false;
            }

            TextMeshProUGUI cost = CreateText("Cost", t, "50", titleFont, 40f, Gold, TextAlignmentOptions.Right);
            Place(cost.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-250f, 0f), new Vector2(180f, 60f));

            Button buy = CreateButton(t, "BuyButton", Vector2.zero, Vector2.zero, titleFont, out TextMeshProUGUI buyLabel);
            Place((RectTransform)buy.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-25f, 0f), new Vector2(200f, 90f));
            buyLabel.text = "Buy";

            var view = row.gameObject.AddComponent<ShopItemRow>();
            SetField(view, "icon", icon);
            SetField(view, "title", title);
            SetField(view, "description", description);
            SetArray(view, "pips", pips);
            SetField(view, "costLabel", cost);
            SetField(view, "buyButton", buy);
            return view;
        }

        private static StatsScreen BuildStatsPanel(Transform parent)
        {
            RectTransform root = CreateRect("StatsScreen", parent);
            Stretch(root);
            Image panel = CreateImage("Panel", root, Overlay);
            Stretch(panel.rectTransform);
            Title(panel.transform, "STATS", 300f);

            TextMeshProUGUI body = CreateText("Body", panel.transform, "Runs   0", bodyFont, 52f, TextMain, TextAlignmentOptions.Center);
            Place(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1000f, 360f));
            body.lineSpacing = 20f;

            Button back = MenuButton(panel.transform, "BackButton", "Back", new Vector2(0f, -300f));

            var screen = root.gameObject.AddComponent<StatsScreen>();
            SetField(screen, "panel", panel.gameObject);
            SetField(screen, "body", body);
            SetField(screen, "backButton", back);
            return screen;
        }

        // ---------- Game scene ----------

        private static void WireGameScene(Scene scene, ShopCatalog catalog)
        {
            if (FindRoot(scene, "Shop Upgrades") != null)
            {
                return;
            }

            GameObject player = FindRoot(scene, "Player");
            GameObject progression = FindRoot(scene, "Run Progression");
            if (player == null || progression == null)
            {
                Debug.LogError("[Setup] The Game scene needs 'Player' and 'Run Progression'. Run the earlier setups first.");
                return;
            }

            var applier = new GameObject("Shop Upgrades").AddComponent<ShopUpgradesApplier>();
            SceneManager.MoveGameObjectToScene(applier.gameObject, scene);
            SetField(applier, "catalog", catalog);
            SetField(applier, "loadout", player.GetComponent<PlayerLoadout>());
            SetField(applier, "progression", progression.GetComponent<RunProgression>());
        }

        // ---------- Shared bits ----------

        /// <summary>A linked instance of SettingsPanel.prefab as the last child of <paramref name="parent"/>, filling it.</summary>
        private static SettingsScreen InstantiateSettings(GameObject settingsPrefab, Transform parent)
        {
            // InstantiatePrefab returns the instance's root GameObject.
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab, parent);
            Stretch((RectTransform)instance.transform);
            instance.transform.SetAsLastSibling();
            return instance.GetComponent<SettingsScreen>();
        }

        private static void Title(Transform parent, string text, float y)
        {
            TextMeshProUGUI title = CreateText("Title", parent, text, titleFont, 100f, TextMain, TextAlignmentOptions.Center);
            Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(1200f, 130f));
        }

        private static Button MenuButton(Transform parent, string name, string text, Vector2 position)
        {
            Button button = CreateButton(parent, name, position, new Vector2(460f, 100f), titleFont, out TextMeshProUGUI label);
            label.text = text;
            label.fontSize = 42f;
            return button;
        }

        // ---------- Save menu (for testing) ----------

        [MenuItem("Scrap Swarm/Save/Open save folder")]
        private static void OpenSaveFolder() => EditorUtility.OpenWithDefaultApp(Application.persistentDataPath);

        [MenuItem("Scrap Swarm/Save/Add 1000 coins")]
        private static void AddCoins()
        {
            var system = new SaveSystem(Application.persistentDataPath);
            SaveData data = system.Load();
            data.coins += 1000;
            system.Save(data);
            Debug.Log("[Save] Coins: " + data.coins);
        }

        [MenuItem("Scrap Swarm/Save/Delete save")]
        private static void DeleteSave()
        {
            if (EditorUtility.DisplayDialog("Delete save", "Delete coins, shop levels, settings and stats?\n" +
                    Application.persistentDataPath, "Delete", "Cancel"))
            {
                new SaveSystem(Application.persistentDataPath).Delete();
                Debug.Log("[Save] Save deleted.");
            }
        }

        // The game holds the save in memory while playing and writes it back, so file edits only make sense outside Play mode.
        [MenuItem("Scrap Swarm/Save/Add 1000 coins", true)]
        [MenuItem("Scrap Swarm/Save/Delete save", true)]
        private static bool NotPlaying() => !EditorApplication.isPlaying;
    }
}
