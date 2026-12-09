using ScrapSwarm.Core;
using ScrapSwarm.Data;
using ScrapSwarm.Gameplay;
using ScrapSwarm.Progression;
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
    /// Milestone M2 setup: TMP font assets, the Scatter weapon, the first four passive upgrades and the
    /// upgrade catalog, scrap pickups, the XP bar and level-up screen, and the Game scene wiring.
    /// Like M1, it keeps anything that already exists; delete an asset to regenerate it.
    /// </summary>
    public static class M2Setup
    {
        // ---------- Source art ----------
        private const string Art = "Assets/_Project/Art/Kenney/";
        private const string PowerUps = Art + "SpaceShooterRemastered/Power-ups/";
        private const string PelletSprite = Art + "SpaceShooterRemastered/Lasers/laserGreen13.png";
        private const string FontFolder = Art + "Fonts/";
        private const string TitleFontName = "Kenney Future";
        private const string BodyFontName = "Kenney Future Narrow";

        // ---------- Existing (M1) assets ----------
        private const string BlasterDataPath = "Assets/_Project/Data/Weapons/Blaster.asset";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string HudPrefabPath = "Assets/_Project/Prefabs/UI/HUD.prefab";
        private const string GameScenePath = "Assets/_Project/Scenes/" + SceneNames.Game + ".unity";

        // ---------- New assets ----------
        private const string DataFolder = "Assets/_Project/Data/";
        private const string PrefabFolder = "Assets/_Project/Prefabs/";
        private const string ScatterDataPath = DataFolder + "Weapons/Scatter.asset";
        private const string CatalogPath = DataFolder + "UpgradeCatalog.asset";
        private const string PelletPrefabPath = PrefabFolder + "Projectiles/PlayerPellet.prefab";
        private const string BlasterWeaponPrefabPath = PrefabFolder + "Player/BlasterWeapon.prefab";
        private const string ScatterWeaponPrefabPath = PrefabFolder + "Player/ScatterWeapon.prefab";
        private const string LevelUpPrefabPath = PrefabFolder + "UI/LevelUpScreen.prefab";

        private const int SortScrap = 5; // under enemies (10), so scrap never hides a threat

        // ---------- UI colours ----------
        private static readonly Color CardNormal = new Color(0.10f, 0.12f, 0.18f, 0.96f);
        private static readonly Color CardHighlighted = new Color(0.20f, 0.26f, 0.38f, 1f);
        private static readonly Color CardPressed = new Color(0.28f, 0.36f, 0.52f, 1f);
        private static readonly Color TextMain = new Color(0.92f, 0.95f, 1f);
        private static readonly Color TextDim = new Color(0.70f, 0.76f, 0.86f);

        private static TMP_FontAsset titleFont;
        private static TMP_FontAsset bodyFont;

        [MenuItem("Scrap Swarm/Setup/4. Build M2 (upgrades, scrap, level-up screen)")]
        private static void BuildM2()
        {
            if (!TmpEssentialsImported() || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Scene gameScene = EditorSceneManager.OpenScene(GameScenePath);

            titleFont = GetOrCreateFontAsset(TitleFontName);
            bodyFont = GetOrCreateFontAsset(BodyFontName);

            // Weapons: the Blaster gets a weapon prefab too, so every weapon is added the same way.
            WeaponData blaster = AssetDatabase.LoadAssetAtPath<WeaponData>(BlasterDataPath);
            Weapon blasterWeapon = GetOrCreatePrefab<Weapon>(BlasterWeaponPrefabPath, () => BuildWeapon<BlasterWeapon>("Blaster", blaster));
            if (blaster.weaponPrefab == null)
            {
                blaster.weaponPrefab = blasterWeapon;
                EditorUtility.SetDirty(blaster);
            }

            Projectile pellet = GetOrCreatePrefab<Projectile>(PelletPrefabPath, BuildPellet);
            WeaponData scatter = GetOrCreateAsset<WeaponData>(ScatterDataPath, data => FillScatter(data, pellet));
            Weapon scatterWeapon = GetOrCreatePrefab<Weapon>(ScatterWeaponPrefabPath, () => BuildWeapon<ScatterWeapon>("Scatter", scatter));
            if (scatter.weaponPrefab == null)
            {
                scatter.weaponPrefab = scatterWeapon; // set after creation: the prefab needs the data and the data the prefab
                EditorUtility.SetDirty(scatter);
            }

            // Passives (spec 4.5). The other four (Heat Sink, Coolant Pump, Rapid Cycler, Nano Repair) come in M3 with heat.
            UpgradeData[] passives =
            {
                GetOrCreateUpgrade("ReinforcedHull", "reinforced_hull", "Reinforced Hull", "+15 max HP and heal 15.",
                    "powerupBlue_shield.png", Rarity.Common, StatType.MaxHp, 15f, false),
                GetOrCreateUpgrade("Thrusters", "thrusters", "Thrusters", "+8% move speed.",
                    "powerupYellow_bolt.png", Rarity.Common, StatType.MoveSpeed, 0.08f, true),
                GetOrCreateUpgrade("MagnetCoil", "magnet_coil", "Magnet Coil", "+0.6 magnet radius.",
                    "powerupGreen_star.png", Rarity.Common, StatType.MagnetRadius, 0.6f, false),
                GetOrCreateUpgrade("Overcharge", "overcharge", "Overcharge", "+10% damage.",
                    "powerupRed_star.png", Rarity.Rare, StatType.Damage, 0.10f, true),
            };

            UpgradeCatalog catalog = GetOrCreateAsset<UpgradeCatalog>(CatalogPath, data =>
            {
                data.passives = passives;
                data.weapons = new[] { blaster, scatter };
                data.coinsIcon = LoadSprite(PowerUps + "star_gold.png");
                data.healIcon = LoadSprite(PowerUps + "pill_red.png");
            });

            ScrapPickup[] scrapPrefabs =
            {
                GetOrCreatePrefab<ScrapPickup>(PrefabFolder + "Pickups/ScrapSmall.prefab", () => BuildScrap("ScrapSmall", "things_bronze.png", 1.0f)),
                GetOrCreatePrefab<ScrapPickup>(PrefabFolder + "Pickups/ScrapMedium.prefab", () => BuildScrap("ScrapMedium", "things_silver.png", 1.3f)),
                GetOrCreatePrefab<ScrapPickup>(PrefabFolder + "Pickups/ScrapLarge.prefab", () => BuildScrap("ScrapLarge", "things_gold.png", 1.7f)),
            };

            EditPrefab(PlayerPrefabPath, AddLoadoutToPlayer);
            EditPrefab(HudPrefabPath, AddXpBarToHud);
            LevelUpScreen levelUpPrefab = GetOrCreatePrefab<LevelUpScreen>(LevelUpPrefabPath, BuildLevelUpScreen);

            WireGameScene(gameScene, catalog, scrapPrefabs, levelUpPrefab);

            EditorSceneManager.SaveScene(gameScene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] M2 done. Press Play in the Game scene.");
        }

        // ---------- Checks ----------

        private static bool TmpEssentialsImported()
        {
            // TMP's shaders and default settings come from "TMP Essential Resources", which is imported into the project.
            if (Resources.Load<TMP_Settings>("TMP Settings") != null)
            {
                return true;
            }

            EditorUtility.DisplayDialog("Scrap Swarm setup",
                "Import TextMeshPro's essentials first:\nWindow → TextMeshPro → Import TMP Essential Resources.", "OK");
            return false;
        }

        // ---------- Fonts ----------

        private static TMP_FontAsset GetOrCreateFontAsset(string fontName)
        {
            string assetPath = FontFolder + fontName + " SDF.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            // Use TMP's own "Create → TextMeshPro → Font Asset → SDF" command: it sets up the atlas and material correctly.
            // It saves next to the source font as "<font name> SDF.asset".
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<Font>(FontFolder + fontName + ".ttf");
            EditorApplication.ExecuteMenuItem("Assets/Create/TextMeshPro/Font Asset/SDF");

            var created = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (created == null)
            {
                Debug.LogError("[Setup] Could not create " + assetPath + ". Create it by hand: right-click the .ttf → Create → TextMeshPro → Font Asset → SDF.");
            }
            else
            {
                Debug.Log("[Setup] Created " + assetPath);
            }

            return created;
        }

        // ---------- Weapons ----------

        private static GameObject BuildWeapon<T>(string name, WeaponData data) where T : Weapon
        {
            var go = new GameObject(name) { layer = LayerMask.NameToLayer("Player") };
            var weapon = go.AddComponent<T>();
            SetField(weapon, "data", data);
            return go;
        }

        private static GameObject BuildPellet()
        {
            var go = new GameObject("PlayerPellet") { layer = LayerMask.NameToLayer("PlayerProjectile") };

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = LoadSprite(PelletSprite);
            renderer.sortingOrder = 15;

            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;

            var collider = go.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.1f;

            go.AddComponent<Projectile>();
            return go;
        }

        private static void FillScatter(WeaponData data, Projectile pellet)
        {
            data.id = "scatter";
            data.displayName = "Scatter";
            data.description = "Fires a cone of pellets at the nearest enemy. More pellets each level.";
            data.icon = LoadSprite(PelletSprite);
            data.rarity = Rarity.Rare;
            data.projectilePrefab = pellet;

            // Spec 4.4: 3–7 pellets (one more per level), 6 damage each, 1 shot/s, 8 heat per shot.
            // Range, pellet speed, cone width and knockback aren't in the spec; these are first-pass values.
            data.levels = new WeaponLevelStats[5];
            for (int i = 0; i < data.levels.Length; i++)
            {
                data.levels[i] = new WeaponLevelStats
                {
                    damage = 6f,
                    shotsPerSecond = 1f,
                    range = 6f,
                    projectileSpeed = 12f,
                    heatPerShot = 8f,
                    knockback = 2f,
                    projectileCount = 3 + i,
                    spreadAngle = 40f,
                };
            }
        }

        // ---------- Passives ----------

        private static UpgradeData GetOrCreateUpgrade(string fileName, string id, string displayName, string description,
            string iconFile, Rarity rarity, StatType stat, float amountPerLevel, bool isPercent)
        {
            return GetOrCreateAsset<UpgradeData>(DataFolder + "Upgrades/" + fileName + ".asset", data =>
            {
                data.id = id;
                data.displayName = displayName;
                data.description = description;
                data.icon = LoadSprite(PowerUps + iconFile);
                data.rarity = rarity;
                data.maxLevel = 5;
                data.stat = stat;
                data.amountPerLevel = amountPerLevel;
                data.isPercent = isPercent;
            });
        }

        // ---------- Scrap ----------

        private static GameObject BuildScrap(string name, string spriteFile, float scale)
        {
            var go = new GameObject(name);
            go.transform.localScale = Vector3.one * scale;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = LoadSprite(PowerUps + spriteFile);
            renderer.sortingOrder = SortScrap;
            go.AddComponent<ScrapPickup>();
            return go;
        }

        // ---------- Prefab edits ----------

        private static bool AddLoadoutToPlayer(GameObject player)
        {
            if (player.GetComponent<PlayerLoadout>() != null)
            {
                return false;
            }

            player.AddComponent<PlayerLoadout>();
            return true;
        }

        private static bool AddXpBarToHud(GameObject hud)
        {
            if (hud.transform.Find("XpBar") != null)
            {
                return false;
            }

            // Under the health bar (which sits at 40, -40 and is 32 tall).
            Image back = CreateImage("XpBar", hud.transform, new Color(0f, 0f, 0f, 0.6f));
            Place(back.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -80f), new Vector2(480f, 16f));
            back.raycastTarget = false;

            Image fill = CreateImage("Fill", back.rectTransform, new Color(0.35f, 0.75f, 1f));
            fill.rectTransform.pivot = new Vector2(0f, 0.5f); // scale from the left edge
            Stretch(fill.rectTransform, 3f);
            fill.rectTransform.localScale = new Vector3(0f, 1f, 1f);
            fill.raycastTarget = false;

            TextMeshProUGUI level = CreateText("Level", hud.transform, "Lv 1", titleFont, 40f, TextMain, TextAlignmentOptions.Left);
            Place(level.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(540f, -34f), new Vector2(240f, 60f));

            var view = back.gameObject.AddComponent<XpBarView>();
            SetField(view, "fill", fill.rectTransform);
            SetField(view, "levelLabel", level);
            return true;
        }

        // ---------- Level-up screen ----------

        private static GameObject BuildLevelUpScreen()
        {
            var root = new GameObject("LevelUpScreen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))
            {
                layer = LayerMask.NameToLayer("UI")
            };

            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10; // above the HUD

            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // A full-screen dark panel: dims the game and blocks clicks to anything behind it.
            Image panel = CreateImage("Panel", root.transform, new Color(0f, 0f, 0f, 0.75f));
            Stretch(panel.rectTransform);

            TextMeshProUGUI title = CreateText("Title", panel.transform, "LEVEL UP", titleFont, 84f, TextMain, TextAlignmentOptions.Center);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(1200f, 110f));

            var cards = new LevelUpCardView[UpgradeRoller.OptionCount];
            for (int i = 0; i < cards.Length; i++)
            {
                float x = (i - 1) * 470f; // -470, 0, 470
                cards[i] = BuildCard(panel.transform, i, new Vector2(x, 10f));
            }

            Button reroll = BuildButton(panel.transform, "RerollButton", new Vector2(0f, 90f), new Vector2(360f, 84f), out TextMeshProUGUI rerollLabel);
            RectTransform rerollRect = (RectTransform)reroll.transform;
            Place(rerollRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(360f, 84f));
            rerollLabel.text = "Reroll";

            var screen = root.AddComponent<LevelUpScreen>();
            SetField(screen, "panel", panel.gameObject);
            SetArray(screen, "cards", cards);
            SetField(screen, "rerollButton", reroll);
            SetField(screen, "rerollLabel", rerollLabel);
            return root;
        }

        private static LevelUpCardView BuildCard(Transform parent, int index, Vector2 position)
        {
            Button button = BuildButton(parent, "Card" + (index + 1), position, new Vector2(420f, 580f), out _);
            Transform card = button.transform;
            Object.DestroyImmediate(card.Find("Label").gameObject); // cards use their own text layout

            Image stripe = CreateImage("RarityStripe", card, Color.white);
            Place(stripe.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(420f, 14f));
            stripe.raycastTarget = false;

            Image icon = CreateImage("Icon", card, Color.white);
            Place(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(150f, 150f));
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            TextMeshProUGUI title = CreateText("Title", card, "Upgrade", titleFont, 40f, TextMain, TextAlignmentOptions.Center);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -220f), new Vector2(390f, 60f));

            TextMeshProUGUI level = CreateText("Level", card, "Lv 1 → 2", bodyFont, 32f, TextDim, TextAlignmentOptions.Center);
            Place(level.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -285f), new Vector2(390f, 44f));

            TextMeshProUGUI description = CreateText("Description", card, "What it does.", bodyFont, 30f, TextMain, TextAlignmentOptions.Top);
            Place(description.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -345f), new Vector2(370f, 200f));

            var view = button.gameObject.AddComponent<LevelUpCardView>();
            SetField(view, "button", button);
            SetField(view, "icon", icon);
            SetField(view, "rarityStripe", stripe);
            SetField(view, "title", title);
            SetField(view, "level", level);
            SetField(view, "description", description);
            return view;
        }

        /// <summary>A button whose background colour changes when highlighted (mouse or gamepad) and pressed.</summary>
        private static Button BuildButton(Transform parent, string name, Vector2 position, Vector2 size, out TextMeshProUGUI label)
        {
            // White image + colour tint: the tint colours below become the button's actual colours.
            Image background = CreateImage(name, parent, Color.white);
            Place(background.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);

            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            ColorBlock colors = button.colors;
            colors.normalColor = CardNormal;
            colors.highlightedColor = CardHighlighted;
            colors.selectedColor = CardHighlighted;
            colors.pressedColor = CardPressed;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            label = CreateText("Label", background.transform, "", titleFont, 36f, TextMain, TextAlignmentOptions.Center);
            Stretch(label.rectTransform);
            return button;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, string text, TMP_FontAsset font,
            float size, Color color, TextAlignmentOptions alignment)
        {
            var label = CreateRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null)
            {
                label.font = font;
            }

            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            return label;
        }

        // ---------- Game scene ----------

        private static void WireGameScene(Scene scene, UpgradeCatalog catalog, ScrapPickup[] scrapPrefabs, LevelUpScreen levelUpPrefab)
        {
            GameObject player = FindRoot(scene, "Player");
            var loadout = player.GetComponent<PlayerLoadout>();
            if (loadout == null)
            {
                Debug.LogError("[Setup] The Player in the Game scene has no PlayerLoadout. Is it still an instance of Player.prefab?");
                return;
            }

            if (FindRoot(scene, "Scrap System") == null)
            {
                var scrap = new GameObject("Scrap System").AddComponent<ScrapSystem>();
                SetField(scrap, "player", loadout);
                SetArray(scrap, "prefabs", scrapPrefabs);
            }

            GameObject screenGo = FindRoot(scene, "LevelUpScreen");
            if (screenGo == null)
            {
                screenGo = (GameObject)PrefabUtility.InstantiatePrefab(levelUpPrefab.gameObject, scene);
            }

            if (FindRoot(scene, "Run Progression") == null)
            {
                var progression = new GameObject("Run Progression").AddComponent<RunProgression>();
                SetField(progression, "loadout", loadout);
                SetField(progression, "playerHealth", player.GetComponent<PlayerHealth>());
                SetField(progression, "catalog", catalog);
                SetField(progression, "screen", screenGo.GetComponent<LevelUpScreen>());
            }
        }
    }
}
