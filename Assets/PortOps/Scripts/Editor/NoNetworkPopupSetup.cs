using System.IO;
using PortOps.UI;
using TMPro;
using UISystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace PortOps.EditorTools
{
    /// <summary>
    /// One-click setup for the startup network check:
    ///  1. creates the NoNetworkPopup prefab (world-space, VR) if it does not exist,
    ///  2. places it in the Gameplay scene (the first scene in the build) and registers it in a ViewController,
    ///  3. sets Player Settings > Internet Access to Require.
    /// Safe to run again: existing objects are reused, not duplicated.
    /// </summary>
    public static class NoNetworkPopupSetup
    {
        private const string PrefabPath = "Assets/PortOps/Prefabs/UI/NoNetworkPopup.prefab";
        private const string GameplayScenePath = "Assets/PortOps/Scenes/Gameplay.unity";
        private const string UiRootName = "_UI";
        private const int SortingOrder = 200; // above every other popup canvas

        [MenuItem("PORT OPS/Setup/No Network Popup")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("[PortOps] Exit Play Mode first."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Apply();
        }

        /// <summary>Same as the menu item, without the save prompt. Called by PORT OPS/Build All after it recreates the Gameplay scene.</summary>
        public static void Apply()
        {
            var prefab = EnsurePrefab();
            WireGameplayScene(prefab);
            PlayerSettings.Android.forceInternetPermission = true; // Internet Access: Require
            AssetDatabase.SaveAssets();
            Debug.Log("[PortOps] No Network popup set up: prefab, Gameplay scene ViewController, Internet Access = Require.");
        }

        // ------------------------------------------------------------------ prefab
        private static GameObject EnsurePrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (existing) return existing;

            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));

            var root = new GameObject("NoNetworkPopup", typeof(RectTransform));
            root.layer = LayerMask.NameToLayer("UI") >= 0 ? LayerMask.NameToLayer("UI") : 0;
            var rootRt = (RectTransform)root.transform;
            rootRt.sizeDelta = new Vector2(1000f, 420f);
            rootRt.localScale = Vector3.one * 0.0012f; // 1.2 m wide in VR

            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = SortingOrder;
            canvas.enabled = false; // hidden until ViewController shows it (no one-frame flash)

            // Popup expects: child 0 = overlay, child 1 = content (with CanvasGroup)
            var overlay = Child("Overlay", root.transform);
            var overlayImage = overlay.AddComponent<Image>();
            overlayImage.color = new Color(0f, 0f, 0f, 0.55f);
            overlayImage.raycastTarget = false;

            var content = Child("Content", root.transform);
            content.AddComponent<CanvasGroup>();

            var panel = Child("Panel", content.transform, new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f));
            var panelImage = panel.AddComponent<Image>();
            panelImage.color = new Color32(20, 40, 75, 245);
            panelImage.raycastTarget = false;

            var title = Label("Title", panel.transform, new Vector2(0.05f, 0.5f), new Vector2(0.95f, 0.9f), 64f, FontStyles.Bold,
                Color.white, NoNetworkPopup.TitleText);
            var message = Label("Message", panel.transform, new Vector2(0.05f, 0.12f), new Vector2(0.95f, 0.46f), 40f, FontStyles.Normal,
                new Color32(200, 210, 225, 255), NoNetworkPopup.MessageText);

            var popup = root.AddComponent<NoNetworkPopup>();
            var so = new SerializedObject(popup);
            so.FindProperty("title").objectReferenceValue = title;
            so.FindProperty("message").objectReferenceValue = message;
            so.ApplyModifiedPropertiesWithoutUndo();

            var saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        /// <summary>Child with normalized anchors and zero offsets (stretches to fill by default).</summary>
        private static GameObject Child(string name, Transform parent, Vector2? min = null, Vector2? max = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = min ?? Vector2.zero;
            rt.anchorMax = max ?? Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return go;
        }

        private static TMP_Text Label(string name, Transform parent, Vector2 min, Vector2 max, float size, FontStyles style, Color color, string text)
        {
            var t = Child(name, parent, min, max).AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;
            return t;
        }

        // ------------------------------------------------------------------ scene
        private static void WireGameplayScene(GameObject prefab)
        {
            var scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            var views = Object.FindFirstObjectByType<ViewController>(FindObjectsInactive.Include);
            if (!views)
            {
                var uiRoot = GameObject.Find(UiRootName) ?? new GameObject(UiRootName);
                views = uiRoot.AddComponent<ViewController>();
            }

            var popup = Object.FindFirstObjectByType<NoNetworkPopup>(FindObjectsInactive.Include);
            if (!popup)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                instance.transform.SetParent(views.transform, false);
                popup = instance.GetComponent<NoNetworkPopup>();
            }

            var so = new SerializedObject(views);
            var popups = so.FindProperty("popups");
            int index = -1;
            for (int i = 0; i < popups.arraySize; i++)
                if (popups.GetArrayElementAtIndex(i).FindPropertyRelative("popupName").intValue == (int)PopupName.NoNetworkPopup) index = i;
            if (index < 0) { index = popups.arraySize; popups.InsertArrayElementAtIndex(index); }
            var entry = popups.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("popup").objectReferenceValue = popup;
            entry.FindPropertyRelative("popupName").intValue = (int)PopupName.NoNetworkPopup;
            so.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
