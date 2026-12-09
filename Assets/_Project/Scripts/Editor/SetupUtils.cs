using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ScrapSwarm.Editor
{
    /// <summary>
    /// Helpers shared by the milestone setup scripts. Every "GetOrCreate" keeps an existing asset,
    /// so re-running a setup never overwrites work done by hand.
    /// </summary>
    internal static class SetupUtils
    {
        public static readonly Color ButtonNormal = new Color(0.10f, 0.12f, 0.18f, 0.96f);
        public static readonly Color ButtonHighlighted = new Color(0.20f, 0.26f, 0.38f, 1f);
        public static readonly Color ButtonPressed = new Color(0.28f, 0.36f, 0.52f, 1f);
        public static readonly Color TextMain = new Color(0.92f, 0.95f, 1f);

        public static T GetOrCreatePrefab<T>(string path, Func<GameObject> build) where T : Component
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

        public static T GetOrCreateAsset<T>(string path, Action<T> fill) where T : ScriptableObject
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

        /// <summary>
        /// Opens a saved prefab for editing, lets <paramref name="edit"/> change it, and saves it.
        /// <paramref name="edit"/> returns false when there was nothing to change.
        /// </summary>
        public static void EditPrefab(string path, Func<GameObject, bool> edit)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (edit(root))
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    Debug.Log("[Setup] Updated " + path);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static SpriteRenderer CreateSpriteChild(Transform parent, string name, string spritePath, int sortingOrder, int layer)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = LoadSprite(spritePath);
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = LayerMask.NameToLayer("UI") };
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        public static Image CreateImage(string name, Transform parent, Color color, Sprite sprite = null)
        {
            var image = CreateRect(name, parent).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            return image;
        }

        /// <summary>Anchors a rect to one point of its parent, with the given pivot, position and size.</summary>
        public static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        /// <summary>Stretches a rect over its whole parent, inset by <paramref name="inset"/> on every side.</summary>
        public static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        /// <summary>A non-clickable TMP label. Falls back to TMP's default font if <paramref name="font"/> is null.</summary>
        public static TextMeshProUGUI CreateText(string name, Transform parent, string text, TMP_FontAsset font,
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

        /// <summary>
        /// A button whose background colour changes when highlighted (mouse or gamepad) and pressed, with a
        /// stretched label. Shared by every setup so all buttons look and react the same.
        /// </summary>
        public static Button CreateButton(Transform parent, string name, Vector2 position, Vector2 size,
            TMP_FontAsset font, out TextMeshProUGUI label)
        {
            // White image + colour tint: the tint colours below become the button's actual colours.
            Image background = CreateImage(name, parent, Color.white);
            Place(background.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);

            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            ColorBlock colors = button.colors;
            colors.normalColor = ButtonNormal;
            colors.highlightedColor = ButtonHighlighted;
            colors.selectedColor = ButtonHighlighted;
            colors.pressedColor = ButtonPressed;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            label = CreateText("Label", background.transform, "", font, 36f, TextMain, TextAlignmentOptions.Center);
            Stretch(label.rectTransform);
            return button;
        }

        public static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                Debug.LogError("[Setup] Sprite not found (is it imported as a Sprite?): " + path);
            }

            return sprite;
        }

        public static GameObject FindRoot(Scene scene, string name)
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
        public static void SetField(Object target, string fieldName, Object value)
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

        /// <summary>Fills a serialized array field with object references.</summary>
        public static void SetArray(Object target, string fieldName, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property == null || !property.isArray)
            {
                Debug.LogError("[Setup] No array field '" + fieldName + "' on " + target.GetType().Name);
                return;
            }

            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetFloat(Object target, string fieldName, float value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError("[Setup] No field '" + fieldName + "' on " + target.GetType().Name);
                return;
            }

            property.floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetString(Object target, string fieldName, string value)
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
