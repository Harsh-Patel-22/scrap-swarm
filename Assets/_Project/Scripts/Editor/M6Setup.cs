using ScrapSwarm.Audio;
using ScrapSwarm.Core;
using ScrapSwarm.Data;
using ScrapSwarm.Gameplay;
using ScrapSwarm.UI;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static ScrapSwarm.Editor.SetupUtils;

namespace ScrapSwarm.Editor
{
    /// <summary>
    /// Milestone M6 setup: the polish pass, built in batches. Each batch adds its step here, and the menu item
    /// runs every step; a step that's already done is skipped, so it's safe to run again after each batch.
    /// Batch 1: screen shake (Cinemachine impulse) and the vibration on hit.
    /// Batch 2: the white hit flash material on every enemy, and pooled damage numbers.
    /// Batch 3: particle materials, the shared particle systems, the ship's thruster trail and explosion sizes.
    /// Batch 4: sound effect assets, weapon fire sounds, button click and punch, and the audio objects in both scenes.
    /// The audio mix (sound volumes and limits, stings) is the one exception to "keep what exists": it is defined here
    /// and re-applied on every run, so the mix lives in one readable place. Tune it here, not in the Inspector.
    /// </summary>
    public static class M6Setup
    {
        private const string GameScenePath = "Assets/_Project/Scenes/" + SceneNames.Game + ".unity";
        private const string FlashShaderPath = "Assets/_Project/Art/Shaders/SpriteFlash.shader";
        private const string MaterialsFolder = "Assets/_Project/Art/Materials";
        private const string HitFlashMaterialPath = MaterialsFolder + "/HitFlash.mat";
        private const string DamageNumberPrefabPath = "Assets/_Project/Prefabs/VFX/DamageNumber.prefab";
        private const string FontPath = "Assets/_Project/Art/Kenney/Fonts/Kenney Future SDF.asset";

        private static readonly string[] EnemyPrefabPaths =
        {
            "Assets/_Project/Prefabs/Enemies/Drone.prefab",
            "Assets/_Project/Prefabs/Enemies/Dasher.prefab",
            "Assets/_Project/Prefabs/Enemies/Gunner.prefab",
            "Assets/_Project/Prefabs/Enemies/ScrapTitan.prefab",
        };

        private const int SortDamageNumbers = 30; // over everything in the arena, including the player (20)
        private const int SortParticles = 17;     // over enemies (10-11) and bullets (15), under the player (20)
        private const int SortThruster = 19;      // just under the ship

        private const string ParticleShaderPath = "Assets/_Project/Art/Shaders/ParticleAdditive.shader";
        private const string ParticleTextures = "Assets/_Project/Art/Kenney/ParticlePack/";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string EnemyDataFolder = "Assets/_Project/Data/Enemies/";

        private const string MainMenuScenePath = "Assets/_Project/Scenes/" + SceneNames.MainMenu + ".unity";
        private const string SoundFolder = "Assets/_Project/Data/Audio";
        private const string WeaponDataFolder = "Assets/_Project/Data/Weapons/";
        private const string AudioRoot = "Assets/_Project/Audio/Kenney/";
        private const string SciFi = AudioRoot + "SciFiSounds/";
        private const string Impact = AudioRoot + "ImpactSounds/";
        private const string Interface = AudioRoot + "InterfaceSounds/";
        private const string Shooter = AudioRoot + "SpaceShooterRemastered/";
        private const string Steel = AudioRoot + "MusicJingles/Steel jingles/";

        // UI prefabs whose buttons get the click and punch. SettingsPanel first: the others nest it.
        private static readonly string[] UiPrefabPaths =
        {
            "Assets/_Project/Prefabs/UI/SettingsPanel.prefab",
            "Assets/_Project/Prefabs/UI/FlowScreens.prefab",
            "Assets/_Project/Prefabs/UI/HUD.prefab",
            "Assets/_Project/Prefabs/UI/LevelUpScreen.prefab",
        };

        [MenuItem("Scrap Swarm/Setup/8. Build M6 (polish and audio)")]
        private static void BuildM6()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            // Assets and prefabs first. Opening a scene unloads unused assets, so scene steps load what they need by path.
            AddHitFlash();
            BuildDamageNumberPrefab();
            Material fireMaterial = GetOrCreateParticleMaterial("Particle_Fire", "fire_01.png");
            Material dotMaterial = GetOrCreateParticleMaterial("Particle_Dot", "circle_05.png");
            GetOrCreateParticleMaterial("Particle_Star", "star_06.png");
            SetExplosionSizes();
            AddThruster(dotMaterial);
            CreateSounds();
            SetWeaponSounds();
            foreach (string path in UiPrefabPaths)
            {
                EditPrefab(path, root => AddButtonFeedback(root, LoadSound("Sfx_UiClick")));
            }

            Scene gameScene = EditorSceneManager.OpenScene(GameScenePath);
            AddScreenShake(gameScene);
            AddDamageNumbers(gameScene);
            AddParticleEffects(gameScene);
            AddGameAudio(gameScene);
            EditorSceneManager.SaveScene(gameScene);

            Scene menuScene = EditorSceneManager.OpenScene(MainMenuScenePath);
            AddMenuAudio(menuScene);
            EditorSceneManager.SaveScene(menuScene);

            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] M6 done. Play the Game scene: get hit, vent, and use F1/F2 for the boss.");
        }

        // ---------- Batch 1: screen shake ----------

        private static void AddScreenShake(Scene scene)
        {
            GameObject followCamera = FindRoot(scene, "Follow Camera");
            if (followCamera == null)
            {
                Debug.LogError("[Setup] The Game scene needs 'Follow Camera'. Run Setup → 3. Build M1 first.");
                return;
            }

            // The listener adds incoming impulses on top of the camera's follow position.
            if (followCamera.GetComponent<CinemachineImpulseListener>() == null)
            {
                var listener = followCamera.AddComponent<CinemachineImpulseListener>();
                listener.ChannelMask = 1;
                listener.Gain = 1f;
                listener.Use2DDistance = true;
                listener.ReactionSettings = new CinemachineImpulseListener.ImpulseReaction
                {
                    AmplitudeGain = 1f,
                    FrequencyGain = 1f,
                    Duration = 1f,
                };
            }

            if (FindRoot(scene, "Impact Feedback") != null)
            {
                return;
            }

            var go = new GameObject("Impact Feedback");
            SceneManager.MoveGameObjectToScene(go, scene);

            var source = go.AddComponent<CinemachineImpulseSource>();
            CinemachineImpulseDefinition shake = source.ImpulseDefinition;
            shake.ImpulseChannel = 1;
            shake.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Explosion; // a kick that settles with a little wobble
            shake.ImpulseDuration = 0.3f;
            shake.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform; // felt the same wherever the camera is

            go.AddComponent<ImpactFeedback>();
        }

        // ---------- Batch 2: hit flash and damage numbers ----------

        private static void AddHitFlash()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(HitFlashMaterialPath);
            if (material == null)
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(FlashShaderPath);
                if (shader == null)
                {
                    Debug.LogError("[Setup] Missing " + FlashShaderPath);
                    return;
                }

                if (!AssetDatabase.IsValidFolder(MaterialsFolder))
                {
                    AssetDatabase.CreateFolder("Assets/_Project/Art", "Materials");
                }

                material = new Material(shader);
                material.SetColor("_FlashColor", Color.white);
                AssetDatabase.CreateAsset(material, HitFlashMaterialPath);
                Debug.Log("[Setup] Created " + HitFlashMaterialPath);
            }

            foreach (string path in EnemyPrefabPaths)
            {
                EditPrefab(path, root =>
                {
                    var enemy = root.GetComponent<Enemy>();
                    var serialized = new SerializedObject(enemy);
                    if (serialized.FindProperty("hitFlashMaterial").objectReferenceValue != null)
                    {
                        return false;
                    }

                    SetField(enemy, "hitFlashMaterial", material);
                    return true;
                });
            }
        }

        private static void BuildDamageNumberPrefab()
        {
            GetOrCreatePrefab<DamageNumber>(DamageNumberPrefabPath, () =>
            {
                var go = new GameObject("DamageNumber");
                var text = go.AddComponent<TextMeshPro>();
                text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
                text.text = "10";
                text.fontSize = 4f;
                text.alignment = TextAlignmentOptions.Center;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.overflowMode = TextOverflowModes.Overflow;
                text.raycastTarget = false;
                text.sortingOrder = SortDamageNumbers;
                text.rectTransform.sizeDelta = new Vector2(3f, 1f);

                SetField(go.AddComponent<DamageNumber>(), "text", text);
                return go;
            });
        }

        private static void AddDamageNumbers(Scene scene)
        {
            if (FindRoot(scene, "Damage Numbers") != null)
            {
                return;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DamageNumberPrefabPath);
            var spawner = new GameObject("Damage Numbers").AddComponent<DamageNumberSpawner>();
            SceneManager.MoveGameObjectToScene(spawner.gameObject, scene);
            SetField(spawner, "prefab", prefab.GetComponent<DamageNumber>());
        }

        // ---------- Batch 3: particles ----------

        private static Material GetOrCreateParticleMaterial(string name, string texture)
        {
            string path = MaterialsFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                return material;
            }

            if (!AssetDatabase.IsValidFolder(MaterialsFolder))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Art", "Materials");
            }

            material = new Material(AssetDatabase.LoadAssetAtPath<Shader>(ParticleShaderPath));
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticleTextures + texture);
            AssetDatabase.CreateAsset(material, path);
            Debug.Log("[Setup] Created " + path);
            return material;
        }

        private static void SetExplosionSizes()
        {
            SetExplosionSize("Dasher", 1.2f);
            SetExplosionSize("Gunner", 1.2f);
            SetExplosionSize("ScrapTitan", 4f);
        }

        private static void SetExplosionSize(string enemy, float size)
        {
            var data = AssetDatabase.LoadAssetAtPath<EnemyData>(EnemyDataFolder + enemy + ".asset");
            if (data == null || !Mathf.Approximately(data.explosionSize, 1f))
            {
                return; // missing, or already tuned by hand
            }

            data.explosionSize = size;
            EditorUtility.SetDirty(data);
        }

        private static void AddThruster(Material material)
        {
            EditPrefab(PlayerPrefabPath, root =>
            {
                Transform visual = root.transform.Find("Visual");
                if (visual == null || visual.Find("Thruster") != null)
                {
                    return false;
                }

                // A child of the rotating sprite, at the back of the ship, so the trail always comes out of the engine.
                var go = new GameObject("Thruster") { layer = root.layer };
                go.transform.SetParent(visual, false);
                go.transform.localPosition = new Vector3(0f, -0.4f, 0f);

                var thruster = go.AddComponent<ParticleSystem>();
                Configure(thruster, material, SortThruster, new Vector2(0.2f, 0.3f), 200,
                    Fade(new Color(0.6f, 0.95f, 1f), new Color(0.2f, 0.4f, 1f), 0.8f), Shrink(0f), 0f, false, false);

                ParticleSystem.MainModule main = thruster.main;
                main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.4f);

                // Particles are left behind in world space as the ship moves: a trail while moving, nothing while still.
                ParticleSystem.EmissionModule emission = thruster.emission;
                emission.enabled = true;
                emission.rateOverTime = 0f;
                emission.rateOverDistance = 15f;
                return true;
            });
        }

        private static void AddParticleEffects(Scene scene)
        {
            if (FindRoot(scene, "Particle Effects") != null)
            {
                return;
            }

            GameObject player = FindRoot(scene, "Player");
            var fire = AssetDatabase.LoadAssetAtPath<Material>(MaterialsFolder + "/Particle_Fire.mat");
            var dot = AssetDatabase.LoadAssetAtPath<Material>(MaterialsFolder + "/Particle_Dot.mat");
            var star = AssetDatabase.LoadAssetAtPath<Material>(MaterialsFolder + "/Particle_Star.mat");

            var root = new GameObject("Particle Effects");
            SceneManager.MoveGameObjectToScene(root, scene);

            // Fire: hot white-yellow, cooling to orange and dark red, slowing down (drag) and growing a little.
            Gradient fireColors = new Gradient();
            fireColors.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.95f, 0.7f), 0f),
                    new GradientColorKey(new Color(1f, 0.55f, 0.15f), 0.3f),
                    new GradientColorKey(new Color(0.6f, 0.1f, 0.05f), 1f),
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.4f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem fireSystem = CreateEmitter(root.transform, "Fire", fire, new Vector2(0.35f, 0.6f), 800,
                fireColors, AnimationCurve.Linear(0f, 0.7f, 1f, 1.2f), 4f, true, false);

            // Sparks: stretched along their velocity so they read as streaks. No drag (the vent ring relies on that).
            ParticleSystem sparkSystem = CreateEmitter(root.transform, "Sparks", dot, new Vector2(0.25f, 0.45f), 1500,
                Fade(Color.white, Color.white, 1f), Shrink(0.2f), 0f, false, true);

            // Glow: a short soft flash (muzzle flash, explosion core, vent).
            ParticleSystem glowSystem = CreateEmitter(root.transform, "Glow", dot, new Vector2(0.08f, 0.12f), 200,
                Fade(Color.white, Color.white, 0.9f), AnimationCurve.Linear(0f, 1f, 1f, 1.3f), 0f, false, false);

            // Stars: the scrap sparkle.
            ParticleSystem starSystem = CreateEmitter(root.transform, "Stars", star, new Vector2(0.35f, 0.55f), 300,
                Fade(Color.white, Color.white, 1f), Shrink(0f), 2f, true, false);

            var effects = root.AddComponent<ParticleEffects>();
            SetField(effects, "fire", fireSystem);
            SetField(effects, "sparks", sparkSystem);
            SetField(effects, "glow", glowSystem);
            SetField(effects, "stars", starSystem);
            SetField(effects, "player", player != null ? player.transform : null);
        }

        /// <summary>A particle system that never emits on its own: ParticleEffects calls Emit() on it.</summary>
        private static ParticleSystem CreateEmitter(Transform parent, string name, Material material, Vector2 lifetime,
            int maxParticles, Gradient color, AnimationCurve size, float drag, bool randomRotation, bool stretch)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var system = go.AddComponent<ParticleSystem>();
            Configure(system, material, SortParticles, lifetime, maxParticles, color, size, drag, randomRotation, stretch);

            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            return system;
        }

        private static void Configure(ParticleSystem system, Material material, int sortingOrder, Vector2 lifetime,
            int maxParticles, Gradient color, AnimationCurve size, float drag, bool randomRotation, bool stretch)
        {
            // Some settings (duration) can't change while the system plays, and a new one may be previewing in the Editor.
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = system.main;
            main.duration = 1f;
            main.loop = true;
            main.playOnAwake = true; // must be playing for emitted particles to move
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
            main.startSpeed = 0f;
            main.startSize = 1f;
            main.startColor = Color.white;
            main.startRotation = randomRotation ? new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f) : new ParticleSystem.MinMaxCurve(0f);
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.maxParticles = maxParticles;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;

            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = system.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(color);

            ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = system.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, size);

            ParticleSystem.LimitVelocityOverLifetimeModule limit = system.limitVelocityOverLifetime;
            limit.enabled = drag > 0f;
            limit.limit = 1000f; // no speed cap; the module is only used for its drag
            limit.drag = drag;

            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = sortingOrder;
            renderer.renderMode = stretch ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            if (stretch)
            {
                renderer.lengthScale = 2f;
                renderer.velocityScale = 0.03f;
            }
        }

        /// <summary>From one colour to another while fading out. Multiplies the colour each particle is emitted with.</summary>
        private static Gradient Fade(Color from, Color to, float startAlpha)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(from, 0f), new GradientColorKey(to, 1f) },
                new[] { new GradientAlphaKey(startAlpha, 0f), new GradientAlphaKey(0f, 1f) });
            return gradient;
        }

        private static AnimationCurve Shrink(float endSize) => AnimationCurve.Linear(0f, 1f, 1f, endSize);

        // ---------- Batch 4: audio ----------

        private static void CreateSounds()
        {
            if (!AssetDatabase.IsValidFolder(SoundFolder))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Data", "Audio");
            }

            // Volumes were set from measured loudness (the loudest 100 ms of each clip) so each sound lands near a
            // target level, then the busiest sounds were limited harder (fewer voices, longer gaps) so a crowd doesn't
            // turn into a wall of noise. Targets: weapons and hits quiet (-27 to -30 dB), explosions -22 dB,
            // big moments (vent, boss, player hit) -12 to -18 dB.

            // Weapons. They play several times a second, so they sit low.
            Sound("Sfx_Blaster", 0.3f, 3, 0.05f, 0.9f, 1.1f, Numbered(SciFi + "laserSmall_", 5));
            Sound("Sfx_Scatter", 0.1f, 2, 0.08f, 0.9f, 1.1f, Numbered(SciFi + "laserRetro_", 5)); // ~10 dB louder clips than the Blaster's
            Sound("Sfx_MineDrop", 0.25f, 1, 0.2f, 0.9f, 1.1f, Numbered(SciFi + "impactMetal_", 5));

            // Combat. Hits and pickups can happen 20+ times a second; at most ~12 a second are heard.
            Sound("Sfx_EnemyHit", 0.2f, 2, 0.08f, 0.9f, 1.1f, Numbered(Impact + "impactMetal_light_", 5));
            Sound("Sfx_Explosion", 0.3f, 3, 0.08f, 0.9f, 1.1f, Numbered(SciFi + "explosionCrunch_", 5)); // long clips: few voices
            Sound("Sfx_BigExplosion", 0.5f, 1, 0.3f, 0.95f, 1.05f, Numbered(SciFi + "lowFrequency_explosion_", 2));
            Sound("Sfx_PlayerHit", 0.65f, 1, 0.15f, 0.9f, 1.1f, Numbered(Impact + "impactPlate_heavy_", 5));
            Sound("Sfx_Scrap", 0.3f, 2, 0.08f, 0.95f, 1.2f, Interface + "pluck_001.ogg", Interface + "pluck_002.ogg");

            // Heat.
            Sound("Sfx_Vent", 0.45f, 1, 0.2f, 0.95f, 1.05f, SciFi + "forceField_001.ogg", SciFi + "forceField_002.ogg");
            Sound("Sfx_Overheat", 0.85f, 1, 1f, 1f, 1f, Shooter + "sfx_twoTone.ogg"); // a quiet clip; it's an alarm, so it must cut through

            // Boss. Lower pitches make the same sounds feel heavier.
            Sound("Sfx_BossBurst", 0.4f, 1, 0.1f, 0.8f, 0.9f, Numbered(SciFi + "laserLarge_", 5));
            Sound("Sfx_BossSummon", 0.6f, 1, 0.5f, 0.7f, 0.8f, SciFi + "forceField_003.ogg", SciFi + "forceField_004.ogg");
            Sound("Sfx_BossCharge", 0.7f, 1, 0.5f, 0.65f, 0.75f, Shooter + "sfx_zap.ogg");
            Sound("Sfx_BossPhase", 0.6f, 1, 0.5f, 0.8f, 0.9f, Numbered(Impact + "impactBell_heavy_", 5));

            // UI.
            Sound("Sfx_UiClick", 0.5f, 2, 0.03f, 0.95f, 1.05f, Interface + "click_002.ogg");
        }

        private static string[] Numbered(string prefix, int count)
        {
            var paths = new string[count];
            for (int i = 0; i < count; i++)
            {
                paths[i] = prefix + i.ToString("000") + ".ogg";
            }

            return paths;
        }

        private static void Sound(string name, float volume, int maxVoices, float minInterval, float minPitch, float maxPitch,
            params string[] clipPaths)
        {
            // Create or update: the mix is defined here (see the class comment).
            string path = SoundFolder + "/" + name + ".asset";
            var sound = AssetDatabase.LoadAssetAtPath<SoundEffect>(path);
            bool isNew = sound == null;
            if (isNew)
            {
                sound = ScriptableObject.CreateInstance<SoundEffect>();
            }

            var clips = new AudioClip[clipPaths.Length];
            for (int i = 0; i < clipPaths.Length; i++)
            {
                clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPaths[i]);
                if (clips[i] == null)
                {
                    Debug.LogWarning("[Setup] Missing sound " + clipPaths[i]);
                }
            }

            sound.clips = clips;
            sound.volume = volume;
            sound.maxVoices = maxVoices;
            sound.minInterval = minInterval;
            sound.pitchRange = new Vector2(minPitch, maxPitch);

            if (isNew)
            {
                AssetDatabase.CreateAsset(sound, path);
            }
            else
            {
                EditorUtility.SetDirty(sound);
            }
        }

        private static SoundEffect LoadSound(string name) => AssetDatabase.LoadAssetAtPath<SoundEffect>(SoundFolder + "/" + name + ".asset");

        private static void SetWeaponSounds()
        {
            SetWeaponSound("Blaster", "Sfx_Blaster");
            SetWeaponSound("Scatter", "Sfx_Scatter");
            SetWeaponSound("ArcMine", "Sfx_MineDrop");
        }

        private static void SetWeaponSound(string weapon, string sound)
        {
            var data = AssetDatabase.LoadAssetAtPath<WeaponData>(WeaponDataFolder + weapon + ".asset");
            if (data == null || data.fireSound != null)
            {
                return;
            }

            data.fireSound = LoadSound(sound);
            EditorUtility.SetDirty(data);
        }

        /// <summary>Adds ButtonFeedback to every button that lacks it, except the Vent button (it has its own sound).</summary>
        private static bool AddButtonFeedback(GameObject root, SoundEffect click)
        {
            bool changed = false;
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
            {
                if (button.name == "VentButton" || button.GetComponent<ButtonFeedback>() != null)
                {
                    continue;
                }

                SetField(button.gameObject.AddComponent<ButtonFeedback>(), "clickSound", click);
                changed = true;
            }

            return changed;
        }

        private static void AddGameAudio(Scene scene)
        {
            GameObject go = FindRoot(scene, "Game Audio");
            if (go == null)
            {
                go = new GameObject("Game Audio");
                SceneManager.MoveGameObjectToScene(go, scene);
                go.AddComponent<GameAudio>();
                go.AddComponent<MusicCue>();
            }

            var audio = go.GetComponent<GameAudio>();
            SetField(audio, "enemyHit", LoadSound("Sfx_EnemyHit"));
            SetField(audio, "explosion", LoadSound("Sfx_Explosion"));
            SetField(audio, "bigExplosion", LoadSound("Sfx_BigExplosion"));
            SetField(audio, "playerHit", LoadSound("Sfx_PlayerHit"));
            SetField(audio, "scrap", LoadSound("Sfx_Scrap"));
            SetField(audio, "vent", LoadSound("Sfx_Vent"));
            SetField(audio, "overheat", LoadSound("Sfx_Overheat"));
            SetField(audio, "bossBurst", LoadSound("Sfx_BossBurst"));
            SetField(audio, "bossSummon", LoadSound("Sfx_BossSummon"));
            SetField(audio, "bossCharge", LoadSound("Sfx_BossCharge"));
            SetField(audio, "bossPhase", LoadSound("Sfx_BossPhase"));

            // Jingles stand in for music (no loops in the packs). Steel drums rather than 8-bit: measured around 1 kHz
            // brightness against 5 kHz for the 8-bit square waves, so they sit softly under the effects.
            // Melody direction was measured too: rising for good moments, falling for bad ones.
            SetField(audio, "levelUpSting", LoadClip(Steel + "jingles_STEEL10.ogg"));     // short, rising
            SetField(audio, "bossWarningSting", LoadClip(Steel + "jingles_STEEL05.ogg")); // low, falling
            SetField(audio, "victorySting", LoadClip(Steel + "jingles_STEEL02.ogg"));     // long, rising
            SetField(audio, "defeatSting", LoadClip(Steel + "jingles_STEEL01.ogg"));      // long, falling

            // No sting at run start: the countdown is enough, and fewer stings keep them meaningful.
            SetField(go.GetComponent<MusicCue>(), "startSting", null);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static void AddMenuAudio(Scene scene)
        {
            GameObject menu = FindRoot(scene, "MainMenu");
            if (menu != null && AddButtonFeedback(menu, LoadSound("Sfx_UiClick")))
            {
                EditorSceneManager.MarkSceneDirty(scene);
            }

            GameObject go = FindRoot(scene, "Menu Audio");
            if (go == null)
            {
                go = new GameObject("Menu Audio");
                SceneManager.MoveGameObjectToScene(go, scene);
                go.AddComponent<MusicCue>();
            }

            SetField(go.GetComponent<MusicCue>(), "startSting", LoadClip(Steel + "jingles_STEEL12.ogg"));
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static AudioClip LoadClip(string path)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null)
            {
                Debug.LogWarning("[Setup] Missing sound " + path);
            }

            return clip;
        }
    }
}
