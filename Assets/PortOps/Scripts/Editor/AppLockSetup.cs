using System;
using System.Collections.Generic;
using System.IO;
using PortOps.Managers;
using PortOps.UI;
using PortOps.VRAuth;
using TaskSystem;
using TMPro;
using UISystem;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Games.InternetService;
using Object = UnityEngine.Object;

namespace PortOps.EditorTools
{
    /// <summary>
    /// Sets up the remote app lock: ServerData asset, popup prefabs, Player Settings, and in PortLobby and Gameplay the
    /// "Web services" and "App UI" objects. Safe to run again: the two objects are replaced, existing assets are kept.
    /// </summary>
    public static class AppLockSetup
    {
        private const string ServerDataPath = "Assets/PortOps/Data/ServerData.asset";
        private const string PopupFolder = "Assets/PortOps/Prefabs/UI/";
        private const string SceneFolder = "Assets/PortOps/Scenes/";
        private const string ServicesName = "Web services";
        private const string UiName = "App UI";
        private const float Width = 1000f;
        private const float MetresPerPixel = 0.00072f;
        private const int SortingOrder = 200; // above the lobby and cabin canvases

        private static readonly Color Navy = new Color(0.055f, 0.11f, 0.16f);
        private static readonly Color Slate = new Color(0.17f, 0.26f, 0.33f);
        private static readonly Color Yellow = new Color(1f, 0.78f, 0.17f);
        private static readonly Color Red = new Color(0.8f, 0.2f, 0.2f);
        private static readonly Color Soft = new Color(0.88f, 0.93f, 0.96f);

        private static Sprite Rounded => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        private static Sprite Circle => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        [MenuItem("PORT OPS/Setup/App Lock")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("[PortOps] Exit Play Mode first."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Apply();
        }

        /// <summary>Same as the menu item, without the save prompt. Leaves PortLobby open.</summary>
        public static void Apply()
        {
            PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
            PlayerSettings.Android.forceInternetPermission = true;
            EnsureServerData();
            SetUpScene(SceneFlow.Gameplay, AddSessionScreens, ScreenName.TrainingScreen);
            SetUpScene(SceneFlow.Lobby, AddLobbyScreen, ScreenName.MainMenuScreen);
            AssetDatabase.SaveAssets();
            Debug.Log("[PortOps] App lock set up in Gameplay and PortLobby.");
        }

        #region ASSET
        private static void EnsureServerData()
        {
            if (AssetDatabase.LoadAssetAtPath<ServerData>(ServerDataPath)) return;

            var data = ScriptableObject.CreateInstance<ServerData>();
            data.serverType = ServerType.Live;
            data.serverConfigs.Add(new ServerConfig { serverType = ServerType.Local });
            data.serverConfigs.Add(new ServerConfig { serverType = ServerType.Live });
            data.endPointDatas.Add(new EndPointData { endPointName = EndPointName.VRAuth, endPointUrl = "/vr/auth" });
            AssetDatabase.CreateAsset(data, ServerDataPath);
        }
        #endregion

        #region SCENE
        private static void SetUpScene(string sceneName,
            Action<Transform, Transform, List<ViewController.ScreenView>> addScreens, ScreenName initScreen)
        {
            Scene scene = EditorSceneManager.OpenScene(SceneFolder + sceneName + ".unity", OpenSceneMode.Single);
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == ServicesName || root.name == UiName) Object.DestroyImmediate(root);

            var origin = Object.FindFirstObjectByType<XROrigin>(FindObjectsInactive.Include);
            var locomotion = origin.GetComponentInChildren<LocomotionMediator>(true);

            // Loaded here, because opening a scene unloads it.
            var serverData = AssetDatabase.LoadAssetAtPath<ServerData>(ServerDataPath);
            var services = new GameObject(ServicesName, typeof(TaskManager), typeof(WebServiceManager), typeof(VRAuthManager));
            Set(services.GetComponent<WebServiceManager>(), ("webServiceData", serverData));
            Set(services.GetComponent<VRAuthManager>(), ("xrRig", origin.transform), ("locomotion", locomotion.gameObject));
            // On its own object, because it destroys its object when there is a second one.
            var network = new GameObject("Internet check", typeof(InternetServiceManager));
            network.transform.SetParent(services.transform, false);

            var ui = new GameObject(UiName, typeof(ViewController));
            // Everything below this object stays in front of the trainee.
            var follower = new GameObject("In front of trainee", typeof(TraineeFollower));
            follower.transform.SetParent(ui.transform, false);
            follower.transform.localScale = Vector3.one * MetresPerPixel;
            Set(follower.GetComponent<TraineeFollower>(), ("head", origin.Camera.transform));

            var screens = new List<ViewController.ScreenView>();
            addScreens(ui.transform, follower.transform, screens);

            var data = new SerializedObject(ui.GetComponent<ViewController>());
            data.FindProperty("initPopup").intValue = (int)PopupName.LoadingPopup;
            data.FindProperty("initScreen").intValue = (int)initScreen;
            SerializedProperty screenItems = data.FindProperty("screens");
            foreach (ViewController.ScreenView view in screens)
                AddView(screenItems, "screen", view.screen, "screenName", (int)view.screenName);
            SerializedProperty popupItems = data.FindProperty("popups");
            AddPopup(popupItems, follower.transform, PopupName.LoadingPopup, LoadingPopupPrefab);
            AddPopup(popupItems, follower.transform, PopupName.AppLockedPopup, LockedPopupPrefab);
            AddPopup(popupItems, follower.transform, PopupName.NoNetworkPopup, NetworkPopupPrefab);
            data.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void AddPopup(SerializedProperty items, Transform parent, PopupName popupName, Func<Popup> createPrefab)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<Popup>(PopupFolder + popupName + ".prefab");
            if (!prefab) prefab = createPrefab();
            var popup = (Popup)PrefabUtility.InstantiatePrefab(prefab, parent);
            AddView(items, "popup", popup, "popupName", (int)popupName);
        }

        private static void AddView(SerializedProperty items, string viewField, BaseUI view, string nameField, int viewName)
        {
            items.arraySize++;
            SerializedProperty item = items.GetArrayElementAtIndex(items.arraySize - 1);
            item.FindPropertyRelative(viewField).objectReferenceValue = view;
            item.FindPropertyRelative(nameField).intValue = viewName;
        }

        private static void AddLobbyScreen(Transform ui, Transform follower, List<ViewController.ScreenView> screens)
        {
            var menu = NewScreen<MainMenuScreen>(ui, ScreenName.MainMenuScreen, screens, out _);
            var panels = new List<Object>();
            foreach (var lobby in Object.FindObjectsByType<LobbyScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                panels.Add(lobby.GetComponentInParent<Canvas>(true));
            foreach (var onboarding in Object.FindObjectsByType<LobbyOnboarding>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                panels.Add(onboarding);
                panels.Add(onboarding.GetComponentInChildren<Canvas>(true));
            }
            Set(menu, ("panels", panels.ToArray()));
        }

        private static void AddSessionScreens(Transform ui, Transform follower, List<ViewController.ScreenView> screens)
        {
            NewScreen<TrainingScreen>(ui, ScreenName.TrainingScreen, screens, out _);

            var pause = NewScreen<PauseScreen>(follower, ScreenName.PauseScreen, screens, out RectTransform content);
            pause.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            ((RectTransform)pause.transform).sizeDelta = new Vector2(Width, 480f);
            Shape(content, Rounded, Navy, 0.35f);
            Text("Title", content, 60f, Color.white, "Paused", 0.7f, 0.92f, FontStyles.Bold);
            Text("Body", content, 32f, Soft, "Continue where you stopped, or return to the lobby.", 0.5f, 0.68f);
            Set(pause, ("resumeButton", NewButton(content, "RESUME", new Vector2(-230f, -110f), Yellow, Navy)),
                ("lobbyButton", NewButton(content, "EXIT TO LOBBY", new Vector2(230f, -110f), Slate, Color.white)));
        }

        // UISystem.Screen expects the content as the first child.
        private static T NewScreen<T>(Transform parent, ScreenName screenName, List<ViewController.ScreenView> screens,
            out RectTransform content) where T : UISystem.Screen
        {
            Canvas canvas = NewCanvas(screenName.ToString(), 100f);
            canvas.transform.SetParent(parent, false);
            content = Stretched("Content", canvas.transform, Vector2.zero, Vector2.one);
            content.gameObject.AddComponent<CanvasGroup>(); // used by UISystem.BaseUI
            var screen = canvas.gameObject.AddComponent<T>();
            screen.preferredOrientation = ScreenOrientation.LandscapeLeft;
            screens.Add(new ViewController.ScreenView { screen = screen, screenName = screenName });
            return screen;
        }
        #endregion

        #region POPUPS
        private static Popup LoadingPopupPrefab()
        {
            const int dotCount = 10;
            const float radius = 62f;
            RectTransform content = PopupCanvas(PopupName.LoadingPopup, 480f);

            RectTransform spinner = Placed("Spinner", content, new Vector2(0f, 90f), Vector2.one * 150f);
            var dots = new Object[dotCount];
            for (int i = 0; i < dotCount; i++)
            {
                Vector2 position = Quaternion.Euler(0f, 0f, -360f * i / dotCount) * Vector2.up * radius;
                dots[i] = Shape(Placed("Dot " + (i + 1), spinner, position, Vector2.one * 26f), Circle, Slate);
            }

            // The bright dot runs around the ring. UIAnimator starts and stops it with the popup.
            var animation = spinner.gameObject.AddComponent<LoadingAnimation>();
            animation.normalSprite = animation.spriteToChangeForAnimation = Circle;
            animation.normalColor = Slate;
            animation.changeColor = Yellow;
            animation.cycleType = AnimationCycleType.Continuous;
            animation.curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
            animation.duration = 1.5f;
            Set(animation, ("imagesToAnimate", dots));

            Text("Title", content, 54f, Color.white, "Connecting to server", 0.24f, 0.44f, FontStyles.Bold);
            Text("Body", content, 32f, Soft, "Please wait...", 0.1f, 0.24f);
            content.parent.gameObject.AddComponent<UIAnimator>();
            return SavePopup(content.parent.gameObject.AddComponent<LoadingPopup>());
        }

        private static Popup LockedPopupPrefab()
        {
            RectTransform content = PopupCanvas(PopupName.AppLockedPopup, 540f);

            // Padlock on a red badge
            RectTransform badge = Placed("Badge", content, new Vector2(0f, 155f), new Vector2(150f, 150f));
            Shape(badge, Circle, Red);
            Shape(Placed("Shackle", badge, new Vector2(0f, 20f), new Vector2(50f, 62f)), Rounded, Color.white, 0.5f);
            Shape(Placed("Shackle gap", badge, new Vector2(0f, 16f), new Vector2(28f, 46f)), Rounded, Red, 0.8f);
            Shape(Placed("Body", badge, new Vector2(0f, -18f), new Vector2(74f, 52f)), Rounded, Color.white, 0.8f);
            Shape(Placed("Keyhole", badge, new Vector2(0f, -18f), new Vector2(12f, 24f)), Rounded, Red, 2f);

            TMP_Text title = Text("Title", content, 60f, Color.white, "You are not authorized", 0.38f, 0.58f, FontStyles.Bold);
            TMP_Text message = Text("Message", content, 34f, Soft, string.Empty, 0.1f, 0.36f);
            message.alignment = TextAlignmentOptions.Top;

            var popup = content.parent.gameObject.AddComponent<AppLockedPopup>();
            Set(popup, ("titleText", title), ("messageText", message));
            return SavePopup(popup);
        }

        private static Popup NetworkPopupPrefab()
        {
            RectTransform content = PopupCanvas(PopupName.NoNetworkPopup, 360f);
            Text("Title", content, 56f, Color.white, "Not Connected to Network", 0.5f, 0.8f, FontStyles.Bold);
            Text("Body", content, 34f, Soft, "The app will close. Please check the network connection.", 0.24f, 0.48f);
            return SavePopup(content.parent.gameObject.AddComponent<NoNetworkPopup>());
        }

        // UISystem.Popup expects the overlay as the first child and the content as the second.
        private static RectTransform PopupCanvas(PopupName popupName, float height)
        {
            Canvas canvas = NewCanvas(popupName.ToString(), height);
            Shape(Stretched("Overlay", canvas.transform, Vector2.zero, Vector2.one), Rounded, Navy, 0.35f);
            RectTransform content = Stretched("Content", canvas.transform, Vector2.zero, Vector2.one);
            content.gameObject.AddComponent<CanvasGroup>();
            return content;
        }

        private static Popup SavePopup(Popup popup)
        {
            popup.preferredOrientation = ScreenOrientation.LandscapeLeft;
            Directory.CreateDirectory(PopupFolder);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(popup.gameObject, PopupFolder + popup.name + ".prefab");
            Object.DestroyImmediate(popup.gameObject);
            return prefab.GetComponent<Popup>();
        }
        #endregion

        #region ELEMENTS
        private static Canvas NewCanvas(string name, float height)
        {
            var canvas = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
            canvas.gameObject.layer = LayerMask.NameToLayer("UI");
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = SortingOrder;
            canvas.enabled = false; // until ViewController shows it
            canvas.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(Width, height);
            return canvas;
        }

        private static RectTransform Stretched(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        /// <summary>Centred on its parent, moved by the offset.</summary>
        private static RectTransform Placed(string name, Transform parent, Vector2 offset, Vector2 size)
        {
            RectTransform rect = Stretched(name, parent, Vector2.one * 0.5f, Vector2.one * 0.5f);
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image Shape(RectTransform rect, Sprite sprite, Color color, float pixelsPerUnitMultiplier = 1f)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sprite == Circle ? Image.Type.Simple : Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = pixelsPerUnitMultiplier;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text Text(string name, Transform parent, float size, Color color, string text,
            float bottom, float top, FontStyles style = FontStyles.Normal)
        {
            var label = Stretched(name, parent, new Vector2(0.06f, bottom), new Vector2(0.94f, top)).gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }

        private static Button NewButton(Transform parent, string text, Vector2 offset, Color color, Color textColor)
        {
            RectTransform rect = Placed(text, parent, offset, new Vector2(400f, 110f));
            Image image = Shape(rect, Rounded, color, 0.5f);
            image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            rect.gameObject.AddComponent<UiButtonSound>();
            Text("Label", rect, 36f, textColor, text, 0f, 1f, FontStyles.Bold);
            return button;
        }

        private static void Set(Object target, params (string field, object value)[] values)
        {
            var data = new SerializedObject(target);
            foreach ((string field, object value) in values)
            {
                SerializedProperty property = data.FindProperty(field);
                if (value is Object[] items)
                {
                    property.arraySize = items.Length;
                    for (int i = 0; i < items.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
                }
                else property.objectReferenceValue = (Object)value;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        #endregion
    }
}
