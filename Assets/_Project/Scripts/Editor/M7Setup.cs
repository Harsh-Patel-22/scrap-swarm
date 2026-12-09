using ScrapSwarm.Audio;
using ScrapSwarm.Core;
using ScrapSwarm.Gameplay;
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
    /// Milestone M7 setup: the rewarded-ad screens. Adds the Dead screen (revive offer) and the "Double coins (ad)"
    /// button to the FlowScreens prefab, wires them into the Game Flow, and makes the game font TMP's default so
    /// the mock ad panel (built in code) uses it. Also replaces the arrow the Kenney fonts lack in the level-up
    /// card placeholders. The ad and analytics services need no setup: Services creates them.
    /// Safe to run again: anything already there is kept.
    /// </summary>
    public static class M7Setup
    {
        private const string GameScenePath = "Assets/_Project/Scenes/" + SceneNames.Game + ".unity";
        private const string FlowScreensPath = "Assets/_Project/Prefabs/UI/FlowScreens.prefab";
        private const string LevelUpScreenPath = "Assets/_Project/Prefabs/UI/LevelUpScreen.prefab";
        private const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const string TitleFontPath = "Assets/_Project/Art/Kenney/Fonts/Kenney Future SDF.asset";
        private const string BodyFontPath = "Assets/_Project/Art/Kenney/Fonts/Kenney Future Narrow SDF.asset";
        private const string ClickSoundPath = "Assets/_Project/Data/Audio/Sfx_UiClick.asset";

        private static readonly Color Overlay = new Color(0f, 0f, 0f, 0.78f);
        private static readonly Color DefeatRed = new Color(1f, 0.4f, 0.35f);
        private static readonly Color TextDim = new Color(0.70f, 0.76f, 0.86f);

        [MenuItem("Scrap Swarm/Setup/9. Build M7 (rewarded ads and analytics)")]
        private static void BuildM7()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            SetDefaultFont();
            EditPrefab(FlowScreensPath, AddAdScreens);
            EditPrefab(LevelUpScreenPath, ReplaceMissingGlyphs);

            Scene scene = EditorSceneManager.OpenScene(GameScenePath);
            WireGameFlow(scene);
            EditorSceneManager.SaveScene(scene);

            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] M7 done. Play from MainMenu: die to see the revive offer, finish a run for Double coins. " +
                      "F3 in the Game scene toggles 'no ad ready'.");
        }

        /// <summary>New TMP text with no font set (like the mock ad panel's) uses the game font, not Liberation Sans.</summary>
        private static void SetDefaultFont()
        {
            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TitleFontPath);
            if (settings == null || font == null)
            {
                Debug.LogWarning("[Setup] TMP Settings or the Kenney Future font is missing; the mock ad keeps TMP's default font.");
                return;
            }

            SetField(settings, "m_defaultFontAsset", font);
            EditorUtility.SetDirty(settings);
        }

        /// <summary>
        /// The level-up cards were built with the placeholder "Lv 1 → 2", but the Kenney fonts have no arrow glyph,
        /// so TMP logs a warning whenever it lays the placeholder out. The game now writes "Lv 1 > 2"; this fixes
        /// the saved placeholders to match.
        /// </summary>
        private static bool ReplaceMissingGlyphs(GameObject root)
        {
            bool changed = false;
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.text != null && text.text.Contains("→"))
                {
                    text.text = text.text.Replace("→", ">");
                    changed = true;
                }
            }

            return changed;
        }

        private static bool AddAdScreens(GameObject root)
        {
            var titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TitleFontPath);
            var bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFontPath);
            var click = AssetDatabase.LoadAssetAtPath<SoundEffect>(ClickSoundPath);
            bool changed = false;

            if (root.GetComponent<DeadScreen>() == null)
            {
                BuildDeadScreen(root, titleFont, bodyFont, click);
                changed = true;
            }

            var end = root.GetComponent<RunEndScreen>();
            Transform endPanel = root.transform.Find("EndPanel");
            if (end != null && endPanel != null && endPanel.Find("DoubleCoinsButton") == null)
            {
                AddDoubleCoinsButton(end, endPanel, titleFont, click);
                changed = true;
            }

            return changed;
        }

        private static void BuildDeadScreen(GameObject root, TMP_FontAsset titleFont, TMP_FontAsset bodyFont, SoundEffect click)
        {
            // Last child, so it draws over the pause and end panels (only one is ever open anyway).
            Image panel = CreateImage("DeadPanel", root.transform, Overlay);
            Stretch(panel.rectTransform);

            TextMeshProUGUI title = CreateText("Title", panel.transform, "SHIP DESTROYED", titleFont, 120f, DefeatRed, TextAlignmentOptions.Center);
            Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 230f), new Vector2(1600f, 150f));
            title.textWrappingMode = TextWrappingModes.NoWrap;

            TextMeshProUGUI note = CreateText("Note", panel.transform, "Watch an ad to come back with 50 % HP and a free vent blast. Once per run.",
                bodyFont, 40f, TextDim, TextAlignmentOptions.Center);
            Place(note.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(1500f, 60f));

            Button revive = MenuButton(panel.transform, "ReviveButton", "Revive? (watch ad)", new Vector2(0f, -40f), new Vector2(620f, 110f), titleFont, click);
            Button giveUp = MenuButton(panel.transform, "GiveUpButton", "Give up", new Vector2(0f, -180f), new Vector2(460f, 104f), titleFont, click);

            var screen = root.AddComponent<DeadScreen>();
            SetField(screen, "panel", panel.gameObject);
            SetField(screen, "reviveButton", revive);
            SetField(screen, "giveUpButton", giveUp);
        }

        private static void AddDoubleCoinsButton(RunEndScreen end, Transform endPanel, TMP_FontAsset titleFont, SoundEffect click)
        {
            // Retry and Menu move down a little to make room under the stats.
            MoveButton(endPanel, "RetryButton", new Vector2(-260f, -320f));
            MoveButton(endPanel, "MenuButton", new Vector2(260f, -320f));

            Button button = MenuButton(endPanel, "DoubleCoinsButton", "Double coins (ad)", new Vector2(0f, -185f), new Vector2(620f, 100f), titleFont, click);
            SetField(end, "doubleCoinsButton", button);
        }

        private static void MoveButton(Transform panel, string name, Vector2 position)
        {
            Transform button = panel.Find(name);
            if (button != null)
            {
                ((RectTransform)button).anchoredPosition = position;
            }
        }

        private static Button MenuButton(Transform parent, string name, string text, Vector2 position, Vector2 size,
            TMP_FontAsset font, SoundEffect click)
        {
            Button button = CreateButton(parent, name, position, size, font, out TextMeshProUGUI label);
            label.text = text;
            label.fontSize = 40f;

            // The same click sound and scale punch every other button got in M6.
            SetField(button.gameObject.AddComponent<ButtonFeedback>(), "clickSound", click);
            return button;
        }

        private static void WireGameFlow(Scene scene)
        {
            GameObject flowObject = FindRoot(scene, "Game Flow");
            GameObject screens = FindRoot(scene, "FlowScreens");
            var player = Object.FindAnyObjectByType<PlayerHealth>(FindObjectsInactive.Include);
            if (flowObject == null || screens == null || player == null)
            {
                Debug.LogError("[Setup] The Game scene needs 'Game Flow', 'FlowScreens' (M4) and the player (M1). Run those setups first.");
                return;
            }

            var flow = flowObject.GetComponent<GameFlow>();
            SetField(flow, "deadScreen", screens.GetComponent<DeadScreen>());
            SetField(flow, "player", player);
            EditorSceneManager.MarkSceneDirty(scene);
        }
    }
}
