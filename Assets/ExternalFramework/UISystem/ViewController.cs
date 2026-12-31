using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace UISystem
{

    public class ViewController : MonoBehaviour
    {
        public static ViewController Instance;
        Screen currentView;
        Screen previousView;
        Popup currentPopup;
        [SerializeField] ScreenName initScreen;
        [Tooltip("Shown first. The first screen opens when this popup closes.")]
        [SerializeField] PopupName initPopup;


        [SerializeField] List<ScreenView> screens = new List<ScreenView>();
        [SerializeField] List<PopupView> popups = new List<PopupView>();

        [SerializeField] NavBar navBar;
        [SerializeField] Popup toast;
        Stack<ScreenName> screenStack = new Stack<ScreenName>();
        private DeviceOrientation currentDeviceOrientation;
        [System.Serializable]
        public struct ScreenView
        {
            public Screen screen;
            public ScreenName screenName;
            public bool hasNavBar;
        }

        [System.Serializable]
        public struct PopupView
        {
            public Popup popup;
            public PopupName popupName;
        }

        public Screen CurrentScreen => currentView;
        /// <summary>Shown instead of the current screen, or null.</summary>
        public Popup CurrentPopup => currentPopup;
        public ScreenName CurrentScreenName { get; private set; }
        public ScreenName PreviousScreenName { get; private set; }

        void Awake()
        {
            Instance = this;
            // Application.targetFrameRate = 30;
            // QualitySettings.vSyncCount = 2;
            // Debug.unityLogger.logEnabled = false;
        }
        void Start() => Init();
        

        /// <summary>Shows the popup instead of the current screen or popup.</summary>
        public void ShowPopup(PopupName popupName)
        {
            Popup popup = popups[GetPopupIndex(popupName)].popup;
            if (popup == currentPopup) return;

            if (currentPopup != null) currentPopup.Hide();
            else if (currentView != null) currentView.Hide();
            currentPopup = popup;
            currentPopup.Show();
        }

        /// <summary>Closes the visible popup and returns to the current screen.</summary>
        public void HidePopup()
        {
            if (currentPopup == null) return;
            currentPopup.Hide();
            currentPopup = null;
            if (currentView != null) currentView.Show();
        }

        public T GetPopup<T>(PopupName popupName) where T : Popup => (T)popups[GetPopupIndex(popupName)].popup;

        public void ShowToast(string description, float delay = 3)
        {
            toast.Fill(description);
            toast.Show();
        }
        public void ChangeScreen(ScreenName screen)
        {
            if (screen == CurrentScreenName) return;

            if (currentView != null)
            {
                previousView = currentView;
                previousView.Hide();
            }
            PreviousScreenName = CurrentScreenName;
            CurrentScreenName = screen;
            currentView = screens[GetScreenIndex(screen)].screen;
            // Behind a popup it opens when the popup closes.
            if (currentPopup == null) currentView.Show();

            UnityEngine.Screen.orientation = currentView.preferredOrientation;
            currentView.OnOrientationChange(currentDeviceOrientation);
            
        }

        public void HideScreen(ScreenName screen)
        {
            currentView.Hide();

        }
        public void HideSelectedScreen(ScreenName screen)
        {
            currentView = screens[GetScreenIndex(screen)].screen;
            currentView.Hide();
        }
        void Update()
        {
            // if (Input.GetKeyDown(KeyCode.Escape))
            // {
            //     // for (int i = 0; i < popups.Count; i++)
            //     // {
            //     //     if (popups[i].popup.isActive)
            //     //     {
            //     //         popups[i].popup.Hide();
            //     //         return;
            //     //     }
            //     // }
            //     currentView.Back();
            //
            // }
            
#if ENABLE_LEGACY_INPUT_MANAGER // Input.deviceOrientation throws when only the new Input System is active
            if (currentDeviceOrientation != Input.deviceOrientation)
            {
                currentDeviceOrientation = Input.deviceOrientation;
                currentView?.OnOrientationChange(currentDeviceOrientation);
            }
#endif
        }

        int GetScreenIndex(ScreenName screen)
        {
            return screens.FindIndex(
            delegate (ScreenView screenView)
            {
                return screenView.screenName.Equals(screen);
            });
        }

        int GetPopupIndex(PopupName popup)
        {
            return popups.FindIndex(
            delegate (PopupView popupView)
            {
                return popupView.popupName.Equals(popup);
            });
        }

        public void RedrawView() => currentView.Redraw();

        private void Init()
        {
            for (int indexOfScreen = 0; indexOfScreen < screens.Count; indexOfScreen++)
            {
                screens[indexOfScreen].screen.Disable();
            }
            for (int indexOfpopup = 0; indexOfpopup < popups.Count; indexOfpopup++)
            {
                popups[indexOfpopup].popup.Disable();
            }

            if (initPopup != PopupName.None)
            {
                ShowPopup(initPopup);
            }
            if (initScreen != ScreenName.None)
            {
                ChangeScreen(initScreen);
            }

#if ENABLE_LEGACY_INPUT_MANAGER
            currentDeviceOrientation = Input.deviceOrientation;
#endif

        }

        // public void ShowPopup(string title, string description)
        // {
        //     toast.Show(title, description);
        // }

        // public void HidePopup()
        // {
        //     toast.Hide();
        // }

        // ViewManager.Instance.GetViewComponent<ViewHunting>().ToggleChipsPopup(true);
        // public T GetScreen<T>(ScreenName sName) => (T)screens[GetScreenIndex(sName)].screen.GetComponent<T>();
        // public T GetPopup<T>(PopupName sName) => (T)popups[GetPopupIndex(sName)].popup.GetComponent<T>();
        [ContextMenu("SetMaxLayerOfScreen")]
        public void SetMaxLayerOfScreen()
        {
            foreach(ScreenView view in screens)
            {
                view.screen.maxVisibleLayer=1;
            }
        }
       
    }
}