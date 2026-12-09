using System;
using ScrapSwarm.Core;
using ScrapSwarm.Data;
using ScrapSwarm.Gameplay;
using ScrapSwarm.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ScrapSwarm.Editor
{
    /// <summary>
    /// Milestone M1 setup: creates the data assets and prefabs, then wires the Game scene.
    /// Everything is built through the Editor API instead of hand-written YAML, so it's repeatable.
    /// Safe to run again: anything that already exists is kept, never overwritten.
    /// To regenerate an asset or scene object, delete it and run the menu item again.
    /// </summary>
    public static class M1Setup
    {
        // ---------- Layers (created by hand in Project Settings → Tags and Layers) ----------
        private const string PlayerLayer = "Player";
        private const string EnemyLayer = "Enemy";
        private const string PlayerProjectileLayer = "PlayerProjectile";

        // ---------- Sorting orders (higher draws on top) ----------
        private const int SortBackground = -100;
        private const int SortArenaBorder = -50;
        private const int SortEnemies = 10;
        private const int SortProjectiles = 15;
        private const int SortPlayer = 20;

        // ---------- Source art ----------
        private const string Art = "Assets/_Project/Art/Kenney/";
        private const string PlayerSprite = Art + "SpaceShooterRemastered/playerShip1_blue.png";
        private const string DroneSprite = Art + "SpaceShooterRemastered/Enemies/enemyBlack1.png";
        private const string BoltSprite = Art + "SpaceShooterRemastered/Lasers/laserBlue01.png";
        private const string BackgroundSprite = Art + "SpaceShooterRemastered/Backgrounds/darkPurple.png";
        private const string StickBaseSprite = Art + "ParticlePack/circle_05.png";
        private const string StickKnobSprite = Art + "ParticlePack/circle_01.png";
        private const string UnlitSpriteMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        // ---------- Generated assets ----------
        private const string BlasterDataPath = "Assets/_Project/Data/Weapons/Blaster.asset";
        private const string DroneDataPath = "Assets/_Project/Data/Enemies/Drone.asset";
        private const string BoltPrefabPath = "Assets/_Project/Prefabs/Projectiles/PlayerBolt.prefab";
        private const string DronePrefabPath = "Assets/_Project/Prefabs/Enemies/Drone.prefab";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string HudPrefabPath = "Assets/_Project/Prefabs/UI/HUD.prefab";
        private const string GameScenePath = "Assets/_Project/Scenes/" + SceneNames.Game + ".unity";

        [MenuItem("Scrap Swarm/Setup/3. Build M1 (data, prefabs, Game scene)")]
        private static void BuildM1()
        {
            if (!LayersExist() || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            // Open Game first: prefabs are built from temporary scene objects, and these should land in Game.
            Scene gameScene = EditorSceneManager.OpenScene(GameScenePath);

            Projectile boltPrefab = GetOrCreatePrefab<Projectile>(BoltPrefabPath, BuildBolt);
            WeaponData blaster = GetOrCreateAsset<WeaponData>(BlasterDataPath, data => FillBlaster(data, boltPrefab));
            Enemy dronePrefab = GetOrCreatePrefab<Enemy>(DronePrefabPath, BuildDrone);
            EnemyData drone = GetOrCreateAsset<EnemyData>(DroneDataPath, data => FillDrone(data, dronePrefab));
            PlayerController playerPrefab = GetOrCreatePrefab<PlayerController>(PlayerPrefabPath, () => BuildPlayer(blaster));
            // Keyed on the root Canvas: the HealthBarView sits on a child.
            Canvas hudPrefab = GetOrCreatePrefab<Canvas>(HudPrefabPath, BuildHud);

            WireGameScene(gameScene, playerPrefab, drone, hudPrefab);

            EditorSceneManager.SaveScene(gameScene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] M1 done. Press Play in the Game scene.");
        }

        // ---------- Checks ----------

        private static bool LayersExist()
        {
            string missing = "";
            foreach (string layer in new[] { PlayerLayer, EnemyLayer, PlayerProjectileLayer })
            {
                if (LayerMask.NameToLayer(layer) < 0)
                {
                    missing += "\n• " + layer;
                }
            }

            if (missing.Length == 0)
            {
                return true;
            }

            EditorUtility.DisplayDialog("Scrap Swarm setup",
                "Add these layers first (Project Settings → Tags and Layers):" + missing, "OK");
            return false;
        }

        // ---------- Prefabs ----------

        private static GameObject BuildBolt()
        {
            var go = new GameObject("PlayerBolt") { layer = LayerMask.NameToLayer(PlayerProjectileLayer) };

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = LoadSprite(BoltSprite);
            renderer.sortingOrder = SortProjectiles;

            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic; // moves by velocity, never pushed

            var collider = go.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.12f;

            go.AddComponent<Projectile>();
            return go;
        }

        private static GameObject BuildDrone()
        {
            int layer = LayerMask.NameToLayer(EnemyLayer);
            var go = new GameObject("Drone") { layer = layer };

            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.mass = 1f;

            var collider = go.AddComponent<CircleCollider2D>();
            collider.radius = 0.35f;

            SpriteRenderer visual = CreateSpriteChild(go.transform, "Visual", DroneSprite, SortEnemies, layer);
            visual.transform.localScale = Vector3.one * 0.8f;

            var enemy = go.AddComponent<Enemy>();
            SetField(enemy, "spriteRenderer", visual);
            return go;
        }

        private static GameObject BuildPlayer(WeaponData blaster)
        {
            int layer = LayerMask.NameToLayer(PlayerLayer);
            var go = new GameObject("Player") { layer = layer, tag = "Player" };

            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.mass = 3f; // heavier than a drone, so a crowd leans on the ship rather than flinging it
            body.interpolation = RigidbodyInterpolation2D.Interpolate; // smooth camera follow between physics steps

            var collider = go.AddComponent<CircleCollider2D>();
            collider.radius = 0.35f;

            SpriteRenderer visual = CreateSpriteChild(go.transform, "Visual", PlayerSprite, SortPlayer, layer);

            var controller = go.AddComponent<PlayerController>();
            SetField(controller, "visual", visual.transform);

            var health = go.AddComponent<PlayerHealth>();
            SetField(health, "spriteRenderer", visual);

            // Weapons are children, so turning the player off also stops them firing.
            var weaponGo = new GameObject("Blaster") { layer = layer };
            weaponGo.transform.SetParent(go.transform, false);
            var weapon = weaponGo.AddComponent<BlasterWeapon>();
            SetField(weapon, "data", blaster);

            return go;
        }

        private static GameObject BuildHud()
        {
            var canvasGo = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))
            {
                layer = LayerMask.NameToLayer("UI")
            };

            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // Health bar, top left.
            Image barBack = CreateImage("HealthBar", canvasGo.transform, new Color(0f, 0f, 0f, 0.6f));
            RectTransform barRect = barBack.rectTransform;
            barRect.anchorMin = barRect.anchorMax = new Vector2(0f, 1f);
            barRect.pivot = new Vector2(0f, 1f);
            barRect.anchoredPosition = new Vector2(40f, -40f);
            barRect.sizeDelta = new Vector2(480f, 32f);
            barBack.raycastTarget = false;

            Image barFill = CreateImage("Fill", barRect, new Color(0.9f, 0.25f, 0.25f));
            RectTransform fillRect = barFill.rectTransform;
            fillRect.pivot = new Vector2(0f, 0.5f); // scale from the left edge
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(4f, 4f);
            fillRect.offsetMax = new Vector2(-4f, -4f);
            barFill.raycastTarget = false;

            var healthBar = barBack.gameObject.AddComponent<HealthBarView>();
            SetField(healthBar, "fill", fillRect);

            // Touch stick, bottom left. Hidden at runtime on devices without a touchscreen.
            RectTransform touchRoot = CreateRect("TouchControls", canvasGo.transform);
            touchRoot.anchorMin = Vector2.zero;
            touchRoot.anchorMax = Vector2.one;
            touchRoot.offsetMin = Vector2.zero;
            touchRoot.offsetMax = Vector2.zero;
            touchRoot.gameObject.AddComponent<TouchControlsVisibility>();

            Image stickBase = CreateImage("StickBase", touchRoot, new Color(1f, 1f, 1f, 0.35f), LoadSprite(StickBaseSprite));
            RectTransform baseRect = stickBase.rectTransform;
            baseRect.anchorMin = baseRect.anchorMax = Vector2.zero;
            baseRect.anchoredPosition = new Vector2(260f, 260f);
            baseRect.sizeDelta = new Vector2(300f, 300f);
            stickBase.raycastTarget = false;

            Image knob = CreateImage("StickKnob", baseRect, new Color(1f, 1f, 1f, 0.75f), LoadSprite(StickKnobSprite));
            knob.rectTransform.sizeDelta = new Vector2(140f, 140f);

            // The stick feeds a virtual gamepad's left stick, which ShipControls already reads.
            var stick = knob.gameObject.AddComponent<OnScreenStick>();
            stick.movementRange = 110f;
            // Set through the serialized field: the controlPath property would create a virtual device in edit mode.
            SetString(stick, "m_ControlPath", "<Gamepad>/leftStick");

            return canvasGo;
        }

        // ---------- Data ----------

        private static void FillBlaster(WeaponData data, Projectile bolt)
        {
            data.id = "blaster";
            data.displayName = "Blaster";
            data.description = "Fires a bolt at the nearest enemy.";
            data.icon = LoadSprite(BoltSprite);
            data.projectilePrefab = bolt;

            // Level 1 matches the spec (10 dmg, 2 shots/s, range 8, heat 4). Later levels are a first balancing pass.
            data.levels = new[]
            {
                BlasterLevel(10f, 2.0f, 8.0f),
                BlasterLevel(13f, 2.2f, 8.5f),
                BlasterLevel(16f, 2.4f, 9.0f),
                BlasterLevel(20f, 2.7f, 9.5f),
                BlasterLevel(25f, 3.0f, 10f),
            };
        }

        private static WeaponLevelStats BlasterLevel(float damage, float shotsPerSecond, float range)
        {
            return new WeaponLevelStats
            {
                damage = damage,
                shotsPerSecond = shotsPerSecond,
                range = range,
                projectileSpeed = 14f,
                heatPerShot = 4f,
                knockback = 3f,
            };
        }

        private static void FillDrone(EnemyData data, Enemy prefab)
        {
            data.id = "drone";
            data.displayName = "Drone";
            data.prefab = prefab;
            data.maxHp = 20f;
            data.moveSpeed = 2.5f;
            data.contactDamage = 10f;
        }

        // ---------- Game scene ----------

        private static void WireGameScene(Scene scene, PlayerController playerPrefab, EnemyData drone, Canvas hudPrefab)
        {
            if (FindRoot(scene, "Arena") == null)
            {
                BuildArena();
            }

            if (FindRoot(scene, "Global Light 2D") == null)
            {
                BuildGlobalLight();
            }

            GameObject player = FindRoot(scene, "Player");
            if (player == null)
            {
                player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab.gameObject, scene);
            }

            GameObject mainCameraGo = FindRoot(scene, "Main Camera");
            Camera mainCamera = mainCameraGo.GetComponent<Camera>();
            if (mainCameraGo.GetComponent<CinemachineBrain>() == null)
            {
                mainCameraGo.AddComponent<CinemachineBrain>(); // drives the Unity camera from the active CinemachineCamera
            }

            if (FindRoot(scene, "Follow Camera") == null)
            {
                BuildFollowCamera(player.transform);
            }

            if (FindRoot(scene, "Enemy Spawner") == null)
            {
                var spawner = new GameObject("Enemy Spawner").AddComponent<EnemySpawner>();
                SetField(spawner, "player", player.transform);
                SetField(spawner, "viewCamera", mainCamera);
                SetField(spawner, "enemy", drone);
            }

            if (FindRoot(scene, "HUD") == null)
            {
                PrefabUtility.InstantiatePrefab(hudPrefab.gameObject, scene);
            }

            if (FindRoot(scene, "EventSystem") == null)
            {
                // Needed for any UI input, including the on-screen stick. Uses the Input System's UI module.
                var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }

            if (FindRoot(scene, "Run Flow") == null)
            {
                new GameObject("Run Flow").AddComponent<RestartOnPlayerDeath>();
            }
        }

        private static void BuildArena()
        {
            var arena = new GameObject("Arena");

            // The tiled background is larger than the arena so the camera never shows empty space past the edge.
            SpriteRenderer background = CreateSpriteChild(arena.transform, "Background", BackgroundSprite, SortBackground, 0);
            background.drawMode = SpriteDrawMode.Tiled; // needs a Full Rect sprite mesh (see KenneySpriteImporter)
            background.size = new Vector2(Arena.Size + 30f, Arena.Size + 30f);

            var borderGo = new GameObject("Border");
            borderGo.transform.SetParent(arena.transform, false);
            var border = borderGo.AddComponent<LineRenderer>();
            border.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(UnlitSpriteMaterial);
            border.useWorldSpace = true;
            border.loop = true;
            border.widthMultiplier = 0.15f;
            border.startColor = border.endColor = new Color(0.4f, 0.9f, 1f, 0.8f);
            border.sortingOrder = SortArenaBorder;

            float h = Arena.HalfSize;
            border.positionCount = 4;
            border.SetPositions(new[]
            {
                new Vector3(-h, -h, 0f), new Vector3(-h, h, 0f), new Vector3(h, h, 0f), new Vector3(h, -h, 0f),
            });
        }

        private static void BuildGlobalLight()
        {
            // Sprites use the 2D Lit material, so the scene needs a light. One global light gives even, full brightness.
            var light = new GameObject("Global Light 2D").AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            light.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Global;
            light.intensity = 1f;

            SortingLayer[] layers = SortingLayer.layers;
            var layerIds = new int[layers.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                layerIds[i] = layers[i].id;
            }

            light.targetSortingLayers = layerIds;
        }

        private static void BuildFollowCamera(Transform target)
        {
            var go = new GameObject("Follow Camera");
            go.transform.position = new Vector3(0f, 0f, -10f);

            var virtualCamera = go.AddComponent<CinemachineCamera>();
            virtualCamera.Follow = target;
            virtualCamera.Lens.OrthographicSize = 7f; // about 25 × 14 units visible at 16:9

            var composer = go.AddComponent<CinemachinePositionComposer>();
            composer.CameraDistance = 10f;
            composer.Damping = new Vector3(0.4f, 0.4f, 0f);

            // A small dead zone: tiny movements don't move the camera, so it feels steady rather than glued on.
            ScreenComposerSettings composition = composer.Composition;
            composition.DeadZone.Enabled = true;
            composition.DeadZone.Size = new Vector2(0.1f, 0.1f);
            composer.Composition = composition;
        }

        // ---------- Helpers ----------

        private static T GetOrCreatePrefab<T>(string path, Func<GameObject> build) where T : Component
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
            {
                Debug.Log("[Setup] Kept existing " + path);
                return existing.GetComponent<T>();
            }

            GameObject temp = build();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            Debug.Log("[Setup] Created " + path);
            return prefab.GetComponent<T>();
        }

        private static T GetOrCreateAsset<T>(string path, Action<T> fill) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                Debug.Log("[Setup] Kept existing " + path);
                return existing;
            }

            var asset = ScriptableObject.CreateInstance<T>();
            fill(asset);
            AssetDatabase.CreateAsset(asset, path);
            Debug.Log("[Setup] Created " + path);
            return asset;
        }

        private static SpriteRenderer CreateSpriteChild(Transform parent, string name, string spritePath, int sortingOrder, int layer)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = LoadSprite(spritePath);
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = LayerMask.NameToLayer("UI") };
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static Image CreateImage(string name, Transform parent, Color color, Sprite sprite = null)
        {
            var image = CreateRect(name, parent).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            return image;
        }

        private static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                Debug.LogError("[Setup] Sprite not found (is it imported as a Sprite?): " + path);
            }

            return sprite;
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    return root;
                }
            }

            return null;
        }

        // [SerializeField] private fields can only be set from outside through SerializedObject.
        private static void SetField(Object target, string fieldName, Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError("[Setup] No field '" + fieldName + "' on " + target.GetType().Name);
                return;
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetString(Object target, string fieldName, string value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError("[Setup] No field '" + fieldName + "' on " + target.GetType().Name);
                return;
            }

            property.stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
