using System.Collections.Generic;
using ScrapSwarm.Core;
using ScrapSwarm.Data;
using ScrapSwarm.Gameplay;
using ScrapSwarm.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static ScrapSwarm.Editor.SetupUtils;

namespace ScrapSwarm.Editor
{
    /// <summary>
    /// Milestone M3 setup: heat and vent on the player, the heat bar, run timer and touch Vent button on the HUD,
    /// Dasher and Gunner, the wave profile and director, Orbit Drones and Arc Mine, and the last four passives.
    /// Like the earlier setups, it keeps anything that already exists; delete an asset to regenerate it.
    /// </summary>
    public static class M3Setup
    {
        // ---------- Layers and sorting ----------
        private const string EnemyLayer = "Enemy";
        private const string PlayerProjectileLayer = "PlayerProjectile";
        private const string EnemyProjectileLayer = "EnemyProjectile";

        private const int SortMine = 6;          // under enemies: a mine is on the floor
        private const int SortTelegraph = 9;     // just under enemies
        private const int SortEnemies = 10;
        private const int SortProjectiles = 15;
        private const int SortBlastRings = 16;
        private const int SortOrbitDrones = 18;  // over enemies, under the player (20)
        private const int SortVentRing = 19;

        // ---------- Source art ----------
        private const string Art = "Assets/_Project/Art/Kenney/";
        private const string Ships = Art + "SpaceShooterRemastered/";
        private const string PowerUps = Ships + "Power-ups/";
        private const string DasherSprite = Ships + "Enemies/enemyRed2.png";
        private const string GunnerSprite = Ships + "Enemies/enemyGreen3.png";
        private const string EnemyBulletSprite = Ships + "Lasers/laserRed08.png";
        private const string OrbitDroneSprite = Ships + "ufoBlue.png";
        private const string MineSprite = Ships + "Parts/turretBase_small.png";
        private const string RingSprite = Art + "ParticlePack/circle_03.png";
        private const string ButtonSprite = Art + "ParticlePack/circle_01.png";
        private const string TitleFontPath = Art + "Fonts/Kenney Future SDF.asset";
        private const string UnlitSpriteMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        // ---------- Existing assets ----------
        private const string DataFolder = "Assets/_Project/Data/";
        private const string PrefabFolder = "Assets/_Project/Prefabs/";
        private const string DroneDataPath = DataFolder + "Enemies/Drone.asset";
        private const string CatalogPath = DataFolder + "UpgradeCatalog.asset";
        private const string PlayerPrefabPath = PrefabFolder + "Player/Player.prefab";
        private const string HudPrefabPath = PrefabFolder + "UI/HUD.prefab";
        private const string GameScenePath = "Assets/_Project/Scenes/" + SceneNames.Game + ".unity";

        // ---------- New assets ----------
        private const string WaveProfilePath = DataFolder + "Waves/MainRun.asset";

        private static readonly Color VentColor = new Color(0.55f, 0.9f, 1f, 0.95f);
        private static readonly Color BlastColor = new Color(1f, 0.6f, 0.2f, 0.9f);
        private static readonly Color TextMain = new Color(0.92f, 0.95f, 1f);

        private static TMP_FontAsset titleFont;

        [MenuItem("Scrap Swarm/Setup/5. Build M3 (heat, vent, enemies, waves, weapons)")]
        private static void BuildM3()
        {
            if (!Ready() || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Scene gameScene = EditorSceneManager.OpenScene(GameScenePath);
            titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TitleFontPath);

            // Enemies
            EnemyBullet bullet = GetOrCreatePrefab<EnemyBullet>(PrefabFolder + "Projectiles/EnemyBullet.prefab", BuildEnemyBullet);
            Enemy dasherPrefab = GetOrCreatePrefab<Enemy>(PrefabFolder + "Enemies/Dasher.prefab", BuildDasher);
            Enemy gunnerPrefab = GetOrCreatePrefab<Enemy>(PrefabFolder + "Enemies/Gunner.prefab", BuildGunner);
            EnemyData drone = AssetDatabase.LoadAssetAtPath<EnemyData>(DroneDataPath);
            EnemyData dasher = GetOrCreateAsset<EnemyData>(DataFolder + "Enemies/Dasher.asset", data =>
                FillEnemy(data, "dasher", "Dasher", dasherPrefab, 35f, 2.0f, 15f, ScrapSize.Small, ScrapSize.Medium, 0.35f));
            EnemyData gunner = GetOrCreateAsset<EnemyData>(DataFolder + "Enemies/Gunner.asset", data =>
                FillEnemy(data, "gunner", "Gunner", gunnerPrefab, 30f, 1.8f, 10f, ScrapSize.Medium, ScrapSize.Large, 0.05f));
            WaveProfile waves = GetOrCreateAsset<WaveProfile>(WaveProfilePath, data => FillWaves(data, drone, dasher, gunner));

            // Weapons
            WeaponData orbitDrones = GetOrCreateAsset<WeaponData>(DataFolder + "Weapons/OrbitDrones.asset", FillOrbitDrones);
            SetWeaponPrefab(orbitDrones, GetOrCreatePrefab<Weapon>(PrefabFolder + "Player/OrbitDronesWeapon.prefab",
                () => BuildOrbitDronesWeapon(orbitDrones)));

            ArcMine minePrefab = GetOrCreatePrefab<ArcMine>(PrefabFolder + "Projectiles/ArcMine.prefab", BuildMine);
            WeaponData arcMine = GetOrCreateAsset<WeaponData>(DataFolder + "Weapons/ArcMine.asset", FillArcMine);
            SetWeaponPrefab(arcMine, GetOrCreatePrefab<Weapon>(PrefabFolder + "Player/ArcMineWeapon.prefab",
                () => BuildArcMineWeapon(arcMine, minePrefab)));

            // Passives (spec 4.5), the four that need heat or regen.
            UpgradeData[] passives =
            {
                GetOrCreateUpgrade("HeatSink", "heat_sink", "Heat Sink", "-10% heat per shot.",
                    "powerupBlue.png", Rarity.Common, StatType.HeatPerShot, -0.10f, true),
                GetOrCreateUpgrade("CoolantPump", "coolant_pump", "Coolant Pump", "+15% passive cooling.",
                    "pill_blue.png", Rarity.Common, StatType.Cooling, 0.15f, true),
                GetOrCreateUpgrade("RapidCycler", "rapid_cycler", "Rapid Cycler", "+10% fire rate. More shots, more heat.",
                    "bolt_gold.png", Rarity.Rare, StatType.FireRate, 0.10f, true),
                GetOrCreateUpgrade("NanoRepair", "nano_repair", "Nano Repair", "Regenerate 0.5 HP per second.",
                    "pill_green.png", Rarity.Epic, StatType.Regen, 0.5f, false),
            };

            AddToCatalog(passives, new[] { orbitDrones, arcMine });

            EditPrefab(PlayerPrefabPath, AddHeatToPlayer);
            EditPrefab(HudPrefabPath, AddHeatHud);

            WireGameScene(gameScene, bullet, waves);

            EditorSceneManager.SaveScene(gameScene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] M3 done. Press Play in the Game scene.");
        }

        // ---------- Checks ----------

        private static bool Ready()
        {
            string missing = "";
            foreach (string layer in new[] { "Player", EnemyLayer, PlayerProjectileLayer, EnemyProjectileLayer })
            {
                if (LayerMask.NameToLayer(layer) < 0)
                {
                    missing += "\n• Layer " + layer;
                }
            }

            if (AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CatalogPath) == null)
            {
                missing += "\n• The M2 assets (run Setup → 4. Build M2 first)";
            }

            if (missing.Length == 0)
            {
                return true;
            }

            EditorUtility.DisplayDialog("Scrap Swarm setup", "Missing:" + missing, "OK");
            return false;
        }

        // ---------- Enemies ----------

        private static GameObject BuildEnemyBullet()
        {
            var go = new GameObject("EnemyBullet") { layer = LayerMask.NameToLayer(EnemyProjectileLayer) };
            go.transform.localScale = Vector3.one * 0.6f;

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = LoadSprite(EnemyBulletSprite);
            renderer.sortingOrder = SortProjectiles;

            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;

            var collider = go.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.2f; // local, so 0.12 units after the 0.6 scale: a little forgiving

            go.AddComponent<EnemyBullet>();
            return go;
        }

        /// <summary>The shared enemy layout from M1's Drone: Dynamic body, circle collider, rotating sprite child.</summary>
        private static GameObject BuildEnemyBase(string name, string spritePath, out SpriteRenderer visual)
        {
            int layer = LayerMask.NameToLayer(EnemyLayer);
            var go = new GameObject(name) { layer = layer };

            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.mass = 1f;

            var collider = go.AddComponent<CircleCollider2D>();
            collider.radius = 0.38f;

            visual = CreateSpriteChild(go.transform, "Visual", spritePath, SortEnemies, layer);
            visual.transform.localScale = Vector3.one * 0.8f;
            return go;
        }

        private static GameObject BuildDasher()
        {
            GameObject go = BuildEnemyBase("Dasher", DasherSprite, out SpriteRenderer visual);

            var lineGo = new GameObject("TelegraphLine") { layer = go.layer };
            lineGo.transform.SetParent(go.transform, false);
            var line = lineGo.AddComponent<LineRenderer>();
            line.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(UnlitSpriteMaterial);
            line.useWorldSpace = true; // positions are set in world space each frame of the telegraph
            line.positionCount = 2;
            line.widthMultiplier = 0.1f;
            line.startColor = new Color(1f, 0.25f, 0.25f, 0.8f);
            line.endColor = new Color(1f, 0.25f, 0.25f, 0.1f); // fades along the dash path
            line.sortingOrder = SortTelegraph;
            line.enabled = false;

            var dasher = go.AddComponent<DasherEnemy>();
            SetField(dasher, "spriteRenderer", visual);
            SetField(dasher, "telegraphLine", line);
            return go;
        }

        private static GameObject BuildGunner()
        {
            GameObject go = BuildEnemyBase("Gunner", GunnerSprite, out SpriteRenderer visual);
            var gunner = go.AddComponent<GunnerEnemy>();
            SetField(gunner, "spriteRenderer", visual);
            return go;
        }

        private static void FillEnemy(EnemyData data, string id, string displayName, Enemy prefab, float hp, float speed,
            float contactDamage, ScrapSize drop, ScrapSize rareDrop, float rareChance)
        {
            data.id = id;
            data.displayName = displayName;
            data.prefab = prefab;
            data.maxHp = hp;
            data.moveSpeed = speed;
            data.contactDamage = contactDamage;
            data.drop = drop;
            data.rareDrop = rareDrop;
            data.rareDropChance = rareChance;
        }

        private static void FillWaves(WaveProfile data, EnemyData drone, EnemyData dasher, EnemyData gunner)
        {
            // About 0.5/s at the start, rising faster later, to about 6/s at 5:00 (spec 4.8).
            data.spawnsPerSecond = new AnimationCurve(
                new Keyframe(0f, 0.5f),
                new Keyframe(60f, 1.2f),
                new Keyframe(150f, 2.6f),
                new Keyframe(240f, 4.5f),
                new Keyframe(300f, 6f));
            for (int i = 0; i < data.spawnsPerSecond.length; i++)
            {
                data.spawnsPerSecond.SmoothTangents(i, 0f);
            }

            data.maxActiveEnemies = 350;

            // Drones only until 0:45, Dashers from 0:45, Gunners from 1:45. Weights are a first balancing pass.
            data.enemies = new[]
            {
                new SpawnEntry { enemy = drone, startTime = 0f, weight = 10f, prewarm = 150 },
                new SpawnEntry { enemy = dasher, startTime = 45f, weight = 4f, prewarm = 40 },
                new SpawnEntry { enemy = gunner, startTime = 105f, weight = 3f, prewarm = 30 },
            };

            // Swarm bursts at 2:30 and 4:00: a ring of 30 drones.
            data.bursts = new[]
            {
                new SwarmBurst { time = 150f, enemy = drone, count = 30 },
                new SwarmBurst { time = 240f, enemy = drone, count = 30 },
            };
        }

        // ---------- Weapons ----------

        private static void SetWeaponPrefab(WeaponData data, Weapon prefab)
        {
            // Set after creation: the weapon prefab needs the data, and the data needs the prefab.
            if (data.weaponPrefab == null)
            {
                data.weaponPrefab = prefab;
                EditorUtility.SetDirty(data);
            }
        }

        private static void FillOrbitDrones(WeaponData data)
        {
            data.id = "orbit_drones";
            data.displayName = "Orbit Drones";
            data.description = "Drones circle your ship and hit what they touch. No heat.";
            data.icon = LoadSprite(OrbitDroneSprite);
            data.rarity = Rarity.Rare;

            // Spec 4.4: 1–4 drones, 8 damage per hit, no heat. Orbit radius (range) and speed are first-pass values.
            int[] counts = { 1, 2, 3, 4, 4 };
            float[] damage = { 8f, 9f, 10f, 11f, 14f };
            data.levels = new WeaponLevelStats[5];
            for (int i = 0; i < data.levels.Length; i++)
            {
                data.levels[i] = new WeaponLevelStats
                {
                    damage = damage[i],
                    range = 1.8f + 0.1f * i,
                    projectileSpeed = 7f + 0.5f * i,
                    knockback = 4f,
                    projectileCount = counts[i],
                };
            }
        }

        private static GameObject BuildOrbitDronesWeapon(WeaponData data)
        {
            var go = new GameObject("OrbitDrones") { layer = LayerMask.NameToLayer("Player") };
            int droneLayer = LayerMask.NameToLayer(PlayerProjectileLayer);

            // All 4 drones are built into the prefab; the weapon switches on as many as its level allows.
            var drones = new OrbitDrone[4];
            for (int i = 0; i < drones.Length; i++)
            {
                var droneGo = new GameObject("Drone" + (i + 1)) { layer = droneLayer };
                droneGo.transform.SetParent(go.transform, false);

                var body = droneGo.AddComponent<Rigidbody2D>();
                body.bodyType = RigidbodyType2D.Kinematic;
                body.interpolation = RigidbodyInterpolation2D.Interpolate; // smooth between physics steps

                var collider = droneGo.AddComponent<CircleCollider2D>();
                collider.isTrigger = true;
                collider.radius = 0.22f;

                SpriteRenderer visual = CreateSpriteChild(droneGo.transform, "Visual", OrbitDroneSprite, SortOrbitDrones, droneLayer);
                visual.transform.localScale = Vector3.one * 0.4f;

                drones[i] = droneGo.AddComponent<OrbitDrone>();
            }

            var weapon = go.AddComponent<OrbitDronesWeapon>();
            SetField(weapon, "data", data);
            SetArray(weapon, "drones", drones);
            return go;
        }

        private static void FillArcMine(WeaponData data)
        {
            data.id = "arc_mine";
            data.displayName = "Arc Mine";
            data.description = "Drops a mine behind you that blasts nearby enemies after 1 s.";
            data.icon = LoadSprite(MineSprite);
            data.rarity = Rarity.Rare;

            // Spec 4.4: 30 damage, radius 1.5, every 2.5 s (0.4 per second). Heat raised from 6 to 10 after play-testing. Later levels are a first pass.
            float[] damage = { 30f, 36f, 42f, 50f, 60f };
            float[] perSecond = { 0.4f, 0.44f, 0.48f, 0.53f, 0.6f };
            float[] radius = { 1.5f, 1.65f, 1.8f, 1.95f, 2.1f };
            data.levels = new WeaponLevelStats[5];
            for (int i = 0; i < data.levels.Length; i++)
            {
                data.levels[i] = new WeaponLevelStats
                {
                    damage = damage[i],
                    shotsPerSecond = perSecond[i],
                    range = radius[i],
                    heatPerShot = 10f,
                    knockback = 6f,
                };
            }
        }

        private static GameObject BuildMine()
        {
            var go = new GameObject("ArcMine");

            SpriteRenderer body = CreateSpriteChild(go.transform, "Body", MineSprite, SortMine, 0);
            body.transform.localScale = Vector3.one * 1.6f;

            ShockwaveRing ring = BuildRing(go.transform, "BlastRing", BlastColor, SortBlastRings);

            var mine = go.AddComponent<ArcMine>();
            SetField(mine, "body", body);
            SetField(mine, "blastRing", ring);
            return go;
        }

        private static GameObject BuildArcMineWeapon(WeaponData data, ArcMine minePrefab)
        {
            var go = new GameObject("ArcMine") { layer = LayerMask.NameToLayer("Player") };
            var weapon = go.AddComponent<ArcMineWeapon>();
            SetField(weapon, "data", data);
            SetField(weapon, "minePrefab", minePrefab);
            return go;
        }

        private static ShockwaveRing BuildRing(Transform parent, string name, Color color, int sortingOrder)
        {
            SpriteRenderer renderer = CreateSpriteChild(parent, name, RingSprite, sortingOrder, 0);
            renderer.color = color;
            return renderer.gameObject.AddComponent<ShockwaveRing>();
        }

        // ---------- Passives and catalog ----------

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

        private static void AddToCatalog(UpgradeData[] passives, WeaponData[] weapons)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CatalogPath);
            var passiveList = new List<UpgradeData>(catalog.passives);
            var weaponList = new List<WeaponData>(catalog.weapons);
            bool changed = false;

            foreach (UpgradeData passive in passives)
            {
                if (!passiveList.Contains(passive))
                {
                    passiveList.Add(passive);
                    changed = true;
                }
            }

            foreach (WeaponData weapon in weapons)
            {
                if (!weaponList.Contains(weapon))
                {
                    weaponList.Add(weapon);
                    changed = true;
                }
            }

            if (changed)
            {
                catalog.passives = passiveList.ToArray();
                catalog.weapons = weaponList.ToArray();
                EditorUtility.SetDirty(catalog);
                Debug.Log("[Setup] Updated " + CatalogPath);
            }
        }

        // ---------- Prefab edits ----------

        private static bool AddHeatToPlayer(GameObject player)
        {
            // Keyed on the VentRing child, not on PlayerHeat: PlayerLoadout [RequireComponent]s PlayerHeat, so Unity can
            // add PlayerHeat in memory when it loads the prefab, and a "PlayerHeat exists" check would then skip the save.
            if (player.transform.Find("VentRing") != null)
            {
                return false;
            }

            var heat = player.GetComponent<PlayerHeat>();
            if (heat == null)
            {
                heat = player.AddComponent<PlayerHeat>();
            }

            ShockwaveRing ring = BuildRing(player.transform, "VentRing", VentColor, SortVentRing);
            SetField(heat, "ventRing", ring);
            return true;
        }

        private static bool AddHeatHud(GameObject hud)
        {
            bool changed = false;

            if (hud.transform.Find("HeatBar") == null)
            {
                BuildHeatBar(hud.transform);
                changed = true;
            }

            if (hud.transform.Find("RunTimer") == null)
            {
                TextMeshProUGUI timer = CreateText("RunTimer", hud.transform, "0:00", titleFont, 56f, TextMain, TextAlignmentOptions.Center);
                Place(timer.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(300f, 70f));
                SetField(timer.gameObject.AddComponent<RunTimerView>(), "label", timer);
                changed = true;
            }

            Transform touch = hud.transform.Find("TouchControls");
            if (touch != null && touch.Find("VentButton") == null)
            {
                BuildVentButton(touch);
                changed = true;
            }

            return changed;
        }

        private static void BuildHeatBar(Transform hud)
        {
            // Bottom centre: the signature mechanic gets the most visible spot, clear of the stick (left) and Vent button (right).
            Image back = CreateImage("HeatBar", hud, new Color(0f, 0f, 0f, 0.6f));
            Place(back.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(640f, 28f));
            back.raycastTarget = false;

            Image fill = CreateImage("Fill", back.rectTransform, new Color(0.30f, 0.85f, 1f));
            fill.rectTransform.pivot = new Vector2(0f, 0.5f); // scale from the left edge
            Stretch(fill.rectTransform, 4f);
            fill.rectTransform.localScale = new Vector3(0f, 1f, 1f);
            fill.raycastTarget = false;

            // A tick at 40 %: the minimum heat for a vent.
            Image tick = CreateImage("VentThreshold", back.rectTransform, new Color(1f, 1f, 1f, 0.7f));
            RectTransform tickRect = tick.rectTransform;
            tickRect.anchorMin = new Vector2(HeatModel.VentMinHeat / HeatModel.MaxHeat, 0f);
            tickRect.anchorMax = new Vector2(HeatModel.VentMinHeat / HeatModel.MaxHeat, 1f);
            tickRect.sizeDelta = new Vector2(4f, 8f);
            tick.raycastTarget = false;

            TextMeshProUGUI label = CreateText("Label", hud, "HEAT", titleFont, 30f, TextMain, TextAlignmentOptions.Center);
            Place(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 72f), new Vector2(640f, 44f));
            label.name = "HeatLabel";

            var view = back.gameObject.AddComponent<HeatBarView>();
            SetField(view, "fill", fill.rectTransform);
            SetField(view, "fillImage", fill);
            SetField(view, "label", label);
        }

        private static void BuildVentButton(Transform touch)
        {
            Image button = CreateImage("VentButton", touch, new Color(1f, 1f, 1f, 0.25f), LoadSprite(ButtonSprite));
            Place(button.rectTransform, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-240f, 240f), new Vector2(240f, 240f));

            TextMeshProUGUI label = CreateText("Label", button.transform, "VENT", titleFont, 40f, new Color(0.1f, 0.1f, 0.15f), TextAlignmentOptions.Center);
            Stretch(label.rectTransform);

            // Presses act as the gamepad's South button, which ShipControls binds to Vent: no extra code path for touch.
            var onScreen = button.gameObject.AddComponent<OnScreenButton>();
            SetString(onScreen, "m_ControlPath", "<Gamepad>/buttonSouth");

            SetField(button.gameObject.AddComponent<VentButtonView>(), "image", button);
        }

        // ---------- Game scene ----------

        private static void WireGameScene(Scene scene, EnemyBullet bullet, WaveProfile waves)
        {
            GameObject spawnerGo = FindRoot(scene, "Enemy Spawner");
            if (spawnerGo == null)
            {
                Debug.LogError("[Setup] No 'Enemy Spawner' in the Game scene. Run Setup → 3. Build M1 first.");
                return;
            }

            var spawner = spawnerGo.GetComponent<EnemySpawner>();
            var serialized = new SerializedObject(spawner);
            if (serialized.FindProperty("bulletPrefab").objectReferenceValue == null)
            {
                SetField(spawner, "bulletPrefab", bullet);
            }

            if (FindRoot(scene, "Wave Director") == null)
            {
                var director = new GameObject("Wave Director").AddComponent<WaveDirector>();
                SetField(director, "spawner", spawner);
                SetField(director, "profile", waves);
            }
        }
    }
}
