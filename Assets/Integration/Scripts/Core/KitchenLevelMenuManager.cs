using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Universal VR + Desktop Level-Select Menu & Integration Hub for all 4 Kitchen VR projects.
/// - In VR scenes (XROrigin present): displays ONLY a clean 3D VR World-Space Menu + floating VR "MENU" button
///   (no duplicate 2D overlay covering the VR view!). Every VR button responds to:
///     1. VR Controller Ray / Poke / Trigger (XRSimpleInteractable + TrackedDeviceGraphicRaycaster)
///     2. Direct Left-Mouse Click in Unity Game View (Physics.Raycast fallback)
///     3. Keyboard shortcuts when open: 1 / 2 / 3 / 4 (or M / VR Left Menu button to toggle)
/// - In non-VR Desktop scenes: displays a clean 2D Screen-Space Menu + top-right "LEVELS / MENU (M)" button.
/// - Automatically opens the Level-Select Menu whenever any level is completed.
/// </summary>
public class KitchenLevelMenuManager : MonoBehaviour
{
    public struct LevelDefinition
    {
        public string Id;
        public string DisplayName;
        public string Subtitle;
        public string PrimaryScene;
        public string FallbackScene;
        public Color AccentColor;
    }

    /// <summary>Attached to each 3D VR button so direct mouse clicks & VR ray hovers work reliably.</summary>
    private sealed class VRMenuClickTarget : MonoBehaviour
    {
        public Action OnActivate;
        public Image BackgroundImage;
        public Color BaseColor;

        public void SetHovered(bool hovered)
        {
            if (BackgroundImage == null) return;
            BackgroundImage.color = hovered
                ? Color.Lerp(BaseColor, Color.white, 0.25f)
                : BaseColor;
        }
    }

    public static KitchenLevelMenuManager Instance { get; private set; }

    public const string HubSceneName = "XR Menu";

    public static readonly LevelDefinition[] Levels = new LevelDefinition[]
    {
        new LevelDefinition
        {
            Id = "fried_chicken",
            DisplayName = "1. Fried Chicken Kitchen",
            Subtitle = "Wissem  •  Coat, fry & serve 2 crispy chicken buckets",
            PrimaryScene = "FriedChicken_VR",
            FallbackScene = "FriedChickenRestaurant",
            AccentColor = new Color(0.86f, 0.45f, 0.14f, 1f)
        },
        new LevelDefinition
        {
            Id = "sandwich_wrap",
            DisplayName = "2. Sandwich Wrap Kitchen",
            Subtitle = "Mahdi  •  Cook meat, chop veggies, assemble & serve wraps",
            PrimaryScene = "SandwichWrap_VR",
            FallbackScene = "vr game",
            AccentColor = new Color(0.18f, 0.62f, 0.36f, 1f)
        },
        new LevelDefinition
        {
            Id = "pizza_oven",
            DisplayName = "3. Pizza Oven Kitchen",
            Subtitle = "Israa  •  Assemble dough, sauce & cheese, bake & serve pizzas",
            PrimaryScene = "PizzaOven_VR",
            FallbackScene = "Kitchen_XR",
            AccentColor = new Color(0.80f, 0.24f, 0.22f, 1f)
        },
        new LevelDefinition
        {
            Id = "burger_kitchen",
            DisplayName = "4. Burger Kitchen",
            Subtitle = "Sara  •  Grill patties, slice tomato, stack & serve burgers",
            PrimaryScene = "BurgerKitchen_VR",
            FallbackScene = "BurgerKitchen",
            AccentColor = new Color(0.22f, 0.48f, 0.84f, 1f)
        }
    };

    private static readonly HashSet<string> CompletedLevelIds = new HashSet<string>();

    // Screen-space UI (used ONLY in non-VR Desktop scenes)
    private GameObject screenCanvasGo;
    private GameObject screenToggleBtnGo;
    private GameObject screenMenuPanelGo;
    private Text screenHeaderText;
    private Text screenSubtitleText;
    private Text screenStatusText;
    private GameObject screenResumeBtnGo;
    private GameObject screenRestartBtnGo;
    private readonly List<Text> screenLevelLabels = new List<Text>();
    private Text screenVignetteLabel;
    private Text screenTurnLabel;
    private Text screenHapticsLabel;

    // World-space UI (used in VR scenes — single clean VR menu, zero duplicate 2D overlay)
    private GameObject worldToggleCanvasGo;
    private GameObject worldMenuCanvasGo;
    private Canvas worldToggleCanvas;
    private Canvas worldMenuCanvas;
    private Text worldHeaderText;
    private Text worldSubtitleText;
    private Text worldStatusText;
    private GameObject worldResumeBtnGo;
    private GameObject worldRestartBtnGo;
    private readonly List<Text> worldLevelLabels = new List<Text>();
    private Text worldVignetteLabel;
    private Text worldTurnLabel;
    private Text worldHapticsLabel;

    private Font uiFont;
    private bool menuOpen;
    private bool isHubScene;
    private bool hasXRInScene;
    private bool lastVrMenuButtonPressed;
    private CursorLockMode savedCursorLock = CursorLockMode.None;
    private bool savedCursorVisible = true;
    private float lastToggleTime = -10f;
    private float lastClickTime = -10f;
    private float sceneLoadedAt;
    private VRMenuClickTarget currentHoverTarget;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("KitchenLevelMenuManager");
        DontDestroyOnLoad(go);
        go.AddComponent<KitchenLevelMenuManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        uiFont = LoadBuiltinFont();
        BuildScreenUI();
        BuildWorldUI();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        ConfigureForScene(SceneManager.GetActiveScene());
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ConfigureForScene(scene);
    }

    private void ConfigureForScene(Scene scene)
    {
        Time.timeScale = 1f;
        sceneLoadedAt = Time.unscaledTime;
        ClearHover();
        EnsureEventSystem();

        isHubScene = string.Equals(scene.name, HubSceneName, StringComparison.OrdinalIgnoreCase);
        hasXRInScene = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>() != null
                       || FindAnyObjectByType<XRInteractionManager>() != null;

        AssignWorldCameras();

        // On the Hub scene ("XR Menu"), hide the legacy single-button Start panel so our 4-level VR menu is the only menu.
        if (isHubScene)
        {
            VRMenuLoaderPro legacyLoader = FindAnyObjectByType<VRMenuLoaderPro>();
            if (legacyLoader != null)
            {
                legacyLoader.gameObject.SetActive(false);
            }
            OpenMenuInternal("KITCHEN VR  —  SELECT A LEVEL", "Point & trigger (or click / press 1-4) to choose a level.", false);
        }
        else
        {
            CloseMenuInternal(false);
        }

        RefreshUIState();
        PositionWorldToggleButton();
    }

    private void Update()
    {
        if (CheckKeyboardToggle() || CheckVRMenuButtonToggle())
        {
            ToggleMenu();
        }

        if (hasXRInScene)
        {
            AssignWorldCamerasIfMissing();
            HandleDirectMouseClickOnVRButtons();
        }

        if (menuOpen)
        {
            HandleMenuKeyboardShortcuts();

            if (!hasXRInScene && (Cursor.lockState != CursorLockMode.None || !Cursor.visible))
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            if (hasXRInScene && worldMenuCanvasGo != null && worldMenuCanvasGo.activeSelf)
            {
                // Keep smoothly centered right after scene load while XR rig settles to eye height,
                // or re-center if the player walks far away from the floating panel.
                if (Time.unscaledTime - sceneLoadedAt < 0.8f || isHubScene)
                    SmoothFollowWorldMenu();
                else
                    KeepWorldMenuInFrontOfCamera();
            }
        }
        else if (hasXRInScene && !isHubScene && worldToggleCanvasGo != null && worldToggleCanvasGo.activeSelf)
        {
            SmoothFollowWorldToggleButton();
        }
    }

    private void HandleDirectMouseClickOnVRButtons()
    {
        Camera cam = FindActiveCamera();
        if (cam == null) return;

        Vector2 mousePos;
        bool clicked = false;

#if ENABLE_INPUT_SYSTEM
        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            mousePos = mouse.position.ReadValue();
            clicked = mouse.leftButton.wasPressedThisFrame;
        }
        else
        {
            return;
        }
#else
        mousePos = Input.mousePosition;
        clicked = Input.GetMouseButtonDown(0);
#endif

        Ray ray = cam.ScreenPointToRay(mousePos);
        RaycastHit[] hits = Physics.RaycastAll(ray, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);

        VRMenuClickTarget bestTarget = null;
        float bestDist = float.MaxValue;
        for (int i = 0; i < hits.Length; i++)
        {
            VRMenuClickTarget target = hits[i].collider != null
                ? hits[i].collider.GetComponent<VRMenuClickTarget>()
                : null;
            if (target != null && target.gameObject.activeInHierarchy && hits[i].distance < bestDist)
            {
                bestDist = hits[i].distance;
                bestTarget = target;
            }
        }

        if (bestTarget != currentHoverTarget)
        {
            if (currentHoverTarget != null) currentHoverTarget.SetHovered(false);
            currentHoverTarget = bestTarget;
            if (currentHoverTarget != null) currentHoverTarget.SetHovered(true);
        }

        if (clicked && bestTarget != null && Time.unscaledTime - lastClickTime > 0.2f)
        {
            lastClickTime = Time.unscaledTime;
            bestTarget.OnActivate?.Invoke();
        }
    }

    private void ClearHover()
    {
        if (currentHoverTarget != null)
        {
            currentHoverTarget.SetHovered(false);
            currentHoverTarget = null;
        }
    }

    private void HandleMenuKeyboardShortcuts()
    {
        int chosen = -1;
        bool hub = false;

#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) chosen = 0;
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) chosen = 1;
            else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) chosen = 2;
            else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) chosen = 3;
            else if (kb.digit0Key.wasPressedThisFrame || kb.numpad0Key.wasPressedThisFrame) hub = true;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) chosen = 0;
        else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) chosen = 1;
        else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) chosen = 2;
        else if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) chosen = 3;
        else if (Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0)) hub = true;
#endif

        if (chosen >= 0 && chosen < Levels.Length)
        {
            LoadSceneInternal(Levels[chosen].PrimaryScene, Levels[chosen].FallbackScene);
        }
        else if (hub && !isHubScene)
        {
            LoadSceneInternal(HubSceneName, null);
        }
    }

    private bool CheckKeyboardToggle()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb != null && (kb.mKey.wasPressedThisFrame || kb.f2Key.wasPressedThisFrame))
            return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.M) || Input.GetKeyDown(KeyCode.F2))
            return true;
#endif
        return false;
    }

    private bool CheckVRMenuButtonToggle()
    {
        UnityEngine.XR.InputDevice leftHand = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.LeftHand);
        bool pressed = false;
        if (leftHand.isValid)
        {
            if (leftHand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.menuButton, out bool menuBtn) && menuBtn)
                pressed = true;
            else if (leftHand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out bool secBtn) && secBtn)
                pressed = true;
        }
        bool justPressed = pressed && !lastVrMenuButtonPressed;
        lastVrMenuButtonPressed = pressed;
        return justPressed;
    }

    // ==================== PUBLIC STATIC API ====================

    public static void ToggleMenu()
    {
        if (Instance == null) Bootstrap();
        if (Instance == null) return;
        if (Time.unscaledTime - Instance.lastToggleTime < 0.2f) return;
        Instance.lastToggleTime = Time.unscaledTime;

        if (Instance.menuOpen)
        {
            if (!Instance.isHubScene) Instance.CloseMenuInternal(true);
        }
        else
        {
            string currentName = GetFriendlySceneName(SceneManager.GetActiveScene().name);
            Instance.OpenMenuInternal("LEVEL SELECT MENU", "In: " + currentName + "  •  Trigger, click, or press 1-4", false);
        }
    }

    public static void OpenMenu(string header = null, string subtitle = null)
    {
        if (Instance == null) Bootstrap();
        if (Instance == null) return;
        string h = string.IsNullOrEmpty(header) ? "LEVEL SELECT MENU" : header;
        string s = string.IsNullOrEmpty(subtitle)
            ? "In: " + GetFriendlySceneName(SceneManager.GetActiveScene().name) + "  •  Trigger, click, or press 1-4"
            : subtitle;
        Instance.OpenMenuInternal(h, s, false);
    }

    public static void NotifyLevelCompleted(string levelTitle, string summary)
    {
        if (Instance == null) Bootstrap();
        if (Instance == null) return;

        string activeScene = SceneManager.GetActiveScene().name;
        for (int i = 0; i < Levels.Length; i++)
        {
            if (SceneMatchesLevel(activeScene, Levels[i]))
            {
                CompletedLevelIds.Add(Levels[i].Id);
                break;
            }
        }

        string header = "LEVEL COMPLETE!  —  " + levelTitle.ToUpperInvariant();
        string sub = string.IsNullOrEmpty(summary)
            ? "Great job! Select another level below or replay."
            : summary + "\nSelect another level below or replay.";
        Instance.OpenMenuInternal(header, sub, true);
    }

    public static void LoadLevel(string primaryScene, string fallbackScene = null)
    {
        if (Instance == null) Bootstrap();
        if (Instance != null) Instance.LoadSceneInternal(primaryScene, fallbackScene);
    }

    public static void RestartCurrentLevel()
    {
        if (Instance == null) return;
        string active = SceneManager.GetActiveScene().name;
        Instance.LoadSceneInternal(active, null);
    }

    // ==================== MENU OPEN / CLOSE / LOAD ====================

    private void OpenMenuInternal(string header, string subtitle, bool isCompletion)
    {
        if (!menuOpen)
        {
            savedCursorLock = Cursor.lockState;
            savedCursorVisible = Cursor.visible;
        }
        menuOpen = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Color headerColor = isCompletion ? new Color(1f, 0.84f, 0.25f, 1f) : Color.white;
        if (screenHeaderText != null) { screenHeaderText.text = header; screenHeaderText.color = headerColor; }
        if (screenSubtitleText != null) screenSubtitleText.text = subtitle;
        if (screenStatusText != null) screenStatusText.text = "";

        if (worldHeaderText != null) { worldHeaderText.text = header; worldHeaderText.color = headerColor; }
        if (worldSubtitleText != null) worldSubtitleText.text = subtitle;
        if (worldStatusText != null) worldStatusText.text = "";

        RefreshUIState();
        SnapWorldMenuInFrontOfCamera();
    }

    private void CloseMenuInternal(bool restoreCursor)
    {
        menuOpen = false;
        ClearHover();
        if (restoreCursor)
        {
            Cursor.lockState = savedCursorLock;
            Cursor.visible = savedCursorVisible;
        }
        RefreshUIState();
    }

    private void RefreshUIState()
    {
        string activeScene = SceneManager.GetActiveScene().name;

        for (int i = 0; i < Levels.Length; i++)
        {
            LevelDefinition lvl = Levels[i];
            bool isCurrent = SceneMatchesLevel(activeScene, lvl);
            bool isDone = CompletedLevelIds.Contains(lvl.Id);
            string badge = "";
            if (isCurrent) badge += "  [CURRENT]";
            if (isDone) badge += "  [DONE]";
            string label = lvl.DisplayName + badge + "\n<size=14>" + lvl.Subtitle + "</size>";

            if (i < screenLevelLabels.Count && screenLevelLabels[i] != null)
                screenLevelLabels[i].text = label;
            if (i < worldLevelLabels.Count && worldLevelLabels[i] != null)
                worldLevelLabels[i].text = label;
        }

        // IMPORTANT: In VR scenes show ONLY the 3D VR World-Space UI (never overlap a 2D menu on top!).
        // In non-VR Desktop scenes show ONLY the 2D Screen-Space UI.
        bool showScreenUI = !hasXRInScene;
        if (screenToggleBtnGo != null) screenToggleBtnGo.SetActive(showScreenUI && !isHubScene);
        if (screenMenuPanelGo != null) screenMenuPanelGo.SetActive(showScreenUI && menuOpen);
        if (screenResumeBtnGo != null) screenResumeBtnGo.SetActive(!isHubScene);
        if (screenRestartBtnGo != null) screenRestartBtnGo.SetActive(!isHubScene);

        if (worldToggleCanvasGo != null) worldToggleCanvasGo.SetActive(hasXRInScene && !isHubScene && !menuOpen);
        if (worldMenuCanvasGo != null) worldMenuCanvasGo.SetActive(hasXRInScene && menuOpen);
        if (worldResumeBtnGo != null) worldResumeBtnGo.SetActive(!isHubScene);
        if (worldRestartBtnGo != null) worldRestartBtnGo.SetActive(!isHubScene);

        string vigTxt = "Vignette: " + (UnifiedVRComfortPro.VignetteEnabled ? "ON" : "OFF");
        string turnTxt = "Turn: " + (UnifiedVRComfortPro.SnapTurnEnabled ? "SNAP" : "SMOOTH");
        string hapTxt = "Haptics: " + (UnifiedVRHapticsPro.HapticsEnabled ? "ON" : "OFF");

        if (screenVignetteLabel != null) screenVignetteLabel.text = vigTxt;
        if (screenTurnLabel != null) screenTurnLabel.text = turnTxt;
        if (screenHapticsLabel != null) screenHapticsLabel.text = hapTxt;
        if (worldVignetteLabel != null) worldVignetteLabel.text = vigTxt;
        if (worldTurnLabel != null) worldTurnLabel.text = turnTxt;
        if (worldHapticsLabel != null) worldHapticsLabel.text = hapTxt;
    }

    private void LoadSceneInternal(string primaryScene, string fallbackScene)
    {
        string target = null;
        if (!string.IsNullOrEmpty(primaryScene) && Application.CanStreamedLevelBeLoaded(primaryScene))
            target = primaryScene;
        else if (!string.IsNullOrEmpty(fallbackScene) && Application.CanStreamedLevelBeLoaded(fallbackScene))
            target = fallbackScene;

        if (string.IsNullOrEmpty(target))
        {
            string msg = "Scene '" + primaryScene + "' is not in Build Settings yet.\nRun top menu: Kitchen Integration > Setup & Verify All 4 Levels";
            Debug.LogWarning("[KitchenLevelMenu] " + msg);
            if (screenStatusText != null) screenStatusText.text = msg;
            if (worldStatusText != null) worldStatusText.text = msg;
            return;
        }

        Time.timeScale = 1f;
        menuOpen = false;
        ClearHover();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        RefreshUIState();
        SceneManager.LoadScene(target);
    }

    // ==================== WORLD-SPACE POSITIONING (VR) ====================

    private Camera FindActiveCamera()
    {
        if (Camera.main != null && Camera.main.isActiveAndEnabled) return Camera.main;
        Camera[] cams = FindObjectsByType<Camera>(FindObjectsSortMode.None);
        for (int i = 0; i < cams.Length; i++)
        {
            if (cams[i] != null && cams[i].isActiveAndEnabled) return cams[i];
        }
        return null;
    }

    private void AssignWorldCameras()
    {
        Camera cam = FindActiveCamera();
        if (worldToggleCanvas != null) worldToggleCanvas.worldCamera = cam;
        if (worldMenuCanvas != null) worldMenuCanvas.worldCamera = cam;
    }

    private void AssignWorldCamerasIfMissing()
    {
        if ((worldMenuCanvas != null && worldMenuCanvas.worldCamera == null)
            || (worldToggleCanvas != null && worldToggleCanvas.worldCamera == null))
        {
            AssignWorldCameras();
        }
    }

    private void SnapWorldMenuInFrontOfCamera()
    {
        if (worldMenuCanvasGo == null) return;
        Camera cam = FindActiveCamera();
        if (cam == null) return;

        Vector3 forward = cam.transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
        forward.Normalize();

        Vector3 pos = cam.transform.position + forward * 1.55f;
        pos.y = cam.transform.position.y - 0.04f;
        worldMenuCanvasGo.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(forward, Vector3.up));
    }

    private void SmoothFollowWorldMenu()
    {
        if (worldMenuCanvasGo == null) return;
        Camera cam = FindActiveCamera();
        if (cam == null) return;

        Vector3 forward = cam.transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
        forward.Normalize();

        Vector3 targetPos = cam.transform.position + forward * 1.55f;
        targetPos.y = cam.transform.position.y - 0.04f;
        float t = Mathf.Clamp01(Time.unscaledDeltaTime * 6f);
        worldMenuCanvasGo.transform.position = Vector3.Lerp(worldMenuCanvasGo.transform.position, targetPos, t);
        worldMenuCanvasGo.transform.rotation = Quaternion.Slerp(worldMenuCanvasGo.transform.rotation, Quaternion.LookRotation(forward, Vector3.up), t);
    }

    private void KeepWorldMenuInFrontOfCamera()
    {
        if (worldMenuCanvasGo == null) return;
        Camera cam = FindActiveCamera();
        if (cam == null) return;

        Vector3 toMenu = worldMenuCanvasGo.transform.position - cam.transform.position;
        if (toMenu.sqrMagnitude > 14f || toMenu.sqrMagnitude < 0.25f)
        {
            SnapWorldMenuInFrontOfCamera();
        }
    }

    private void PositionWorldToggleButton()
    {
        if (worldToggleCanvasGo == null) return;
        Camera cam = FindActiveCamera();
        if (cam == null) return;

        Vector3 forward = cam.transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
        forward.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

        Vector3 targetPos = cam.transform.position + forward * 1.35f + right * 0.56f + Vector3.up * 0.28f;
        worldToggleCanvasGo.transform.SetPositionAndRotation(targetPos, Quaternion.LookRotation(targetPos - cam.transform.position, Vector3.up));
    }

    private void SmoothFollowWorldToggleButton()
    {
        if (worldToggleCanvasGo == null) return;
        Camera cam = FindActiveCamera();
        if (cam == null) return;

        Vector3 forward = cam.transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
        forward.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

        Vector3 targetPos = cam.transform.position + forward * 1.35f + right * 0.56f + Vector3.up * 0.28f;
        float t = Mathf.Clamp01(Time.unscaledDeltaTime * 3.5f);
        worldToggleCanvasGo.transform.position = Vector3.Lerp(worldToggleCanvasGo.transform.position, targetPos, t);
        Quaternion targetRot = Quaternion.LookRotation(worldToggleCanvasGo.transform.position - cam.transform.position, Vector3.up);
        worldToggleCanvasGo.transform.rotation = Quaternion.Slerp(worldToggleCanvasGo.transform.rotation, targetRot, t);
    }

    // ==================== EVENT SYSTEM ====================

    private void EnsureEventSystem()
    {
        EventSystem es = FindAnyObjectByType<EventSystem>();
        if (es == null)
        {
            GameObject go = new GameObject("Integration_EventSystem", typeof(EventSystem));
            es = go.GetComponent<EventSystem>();
        }

        XRUIInputModule xrUi = es.GetComponent<XRUIInputModule>();
        if (xrUi == null && es.GetComponent<BaseInputModule>() == null)
        {
            xrUi = es.gameObject.AddComponent<XRUIInputModule>();
        }

        if (xrUi != null)
        {
            xrUi.enableMouseInput = true;
            xrUi.enableTouchInput = true;
            xrUi.enableXRInput = true;
        }
    }

    // ==================== SCREEN-SPACE UI BUILDER (DESKTOP ONLY) ====================

    private void BuildScreenUI()
    {
        screenCanvasGo = new GameObject("KitchenIntegration_ScreenCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        screenCanvasGo.transform.SetParent(transform, false);

        Canvas canvas = screenCanvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        CanvasScaler scaler = screenCanvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Top-right "LEVELS / MENU (M)" button (desktop scenes only)
        screenToggleBtnGo = CreateButton(
            screenCanvasGo.transform,
            "ToggleLevelsMenuButton",
            "LEVELS / MENU (M)",
            new Color(0.12f, 0.16f, 0.24f, 0.92f),
            new Vector2(260f, 54f),
            20,
            ToggleMenu,
            out _
        );
        RectTransform toggleRt = screenToggleBtnGo.GetComponent<RectTransform>();
        toggleRt.anchorMin = new Vector2(1f, 1f);
        toggleRt.anchorMax = new Vector2(1f, 1f);
        toggleRt.pivot = new Vector2(1f, 1f);
        toggleRt.anchoredPosition = new Vector2(-24f, -24f);

        screenMenuPanelGo = new GameObject("LevelSelectOverlay", typeof(RectTransform), typeof(Image));
        screenMenuPanelGo.transform.SetParent(screenCanvasGo.transform, false);
        RectTransform overlayRt = screenMenuPanelGo.GetComponent<RectTransform>();
        overlayRt.anchorMin = Vector2.zero;
        overlayRt.anchorMax = Vector2.one;
        overlayRt.offsetMin = Vector2.zero;
        overlayRt.offsetMax = Vector2.zero;
        screenMenuPanelGo.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.08f, 0.78f);

        GameObject card = new GameObject("MenuCard", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(screenMenuPanelGo.transform, false);
        RectTransform cardRt = card.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(820f, 770f);
        card.GetComponent<Image>().color = new Color(0.10f, 0.12f, 0.18f, 0.97f);

        BuildMenuContents(card.transform, false, out screenHeaderText, out screenSubtitleText, out screenStatusText,
            out screenResumeBtnGo, out screenRestartBtnGo, screenLevelLabels,
            out screenVignetteLabel, out screenTurnLabel, out screenHapticsLabel);
    }

    // ==================== WORLD-SPACE VR UI BUILDER ====================

    private void BuildWorldUI()
    {
        // 1. Floating World-Space "LEVELS MENU" button for VR scenes
        worldToggleCanvasGo = new GameObject("KitchenIntegration_VRMenuButtonCanvas", typeof(Canvas), typeof(GraphicRaycaster), typeof(TrackedDeviceGraphicRaycaster));
        worldToggleCanvasGo.transform.SetParent(transform, false);
        worldToggleCanvas = worldToggleCanvasGo.GetComponent<Canvas>();
        worldToggleCanvas.renderMode = RenderMode.WorldSpace;
        RectTransform tRt = worldToggleCanvasGo.GetComponent<RectTransform>();
        tRt.sizeDelta = new Vector2(260f, 72f);
        worldToggleCanvasGo.transform.localScale = Vector3.one * 0.0012f;

        GraphicRaycaster gr1 = worldToggleCanvasGo.GetComponent<GraphicRaycaster>();
        if (gr1 != null) gr1.ignoreReversedGraphics = false;

        GameObject vrToggleBtn = CreateButton(
            worldToggleCanvasGo.transform,
            "VR_OpenMenuButton",
            "LEVELS MENU (M)",
            new Color(0.13f, 0.34f, 0.62f, 0.95f),
            new Vector2(250f, 64f),
            22,
            ToggleMenu,
            out _
        );
        AttachXRButtonCollider(vrToggleBtn, new Vector3(250f, 64f, 24f), ToggleMenu);

        // 2. Floating World-Space Level Select Menu Panel
        worldMenuCanvasGo = new GameObject("KitchenIntegration_VRMenuCanvas", typeof(Canvas), typeof(GraphicRaycaster), typeof(TrackedDeviceGraphicRaycaster));
        worldMenuCanvasGo.transform.SetParent(transform, false);
        worldMenuCanvas = worldMenuCanvasGo.GetComponent<Canvas>();
        worldMenuCanvas.renderMode = RenderMode.WorldSpace;
        RectTransform mRt = worldMenuCanvasGo.GetComponent<RectTransform>();
        mRt.sizeDelta = new Vector2(820f, 770f);
        worldMenuCanvasGo.transform.localScale = Vector3.one * 0.0015f;

        GraphicRaycaster gr2 = worldMenuCanvasGo.GetComponent<GraphicRaycaster>();
        if (gr2 != null) gr2.ignoreReversedGraphics = false;

        GameObject bg = new GameObject("VRMenuCard", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(worldMenuCanvasGo.transform, false);
        RectTransform bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        bg.GetComponent<Image>().color = new Color(0.08f, 0.10f, 0.16f, 0.96f);

        BuildMenuContents(bg.transform, true, out worldHeaderText, out worldSubtitleText, out worldStatusText,
            out worldResumeBtnGo, out worldRestartBtnGo, worldLevelLabels,
            out worldVignetteLabel, out worldTurnLabel, out worldHapticsLabel);
    }

    private void BuildMenuContents(
        Transform parent,
        bool addXRInteractables,
        out Text headerText,
        out Text subtitleText,
        out Text statusText,
        out GameObject resumeBtn,
        out GameObject restartBtn,
        List<Text> levelLabels,
        out Text vignetteLabel,
        out Text turnLabel,
        out Text hapticsLabel)
    {
        levelLabels.Clear();

        headerText = CreateText(parent, "Header", "KITCHEN VR — SELECT A LEVEL", 32, FontStyle.Bold, Color.white,
            new Vector2(0f, 330f), new Vector2(760f, 54f));

        subtitleText = CreateText(parent, "Subtitle", "Point & trigger, click with mouse, or press 1-4.", 19, FontStyle.Normal,
            new Color(0.82f, 0.87f, 0.95f, 1f), new Vector2(0f, 274f), new Vector2(760f, 56f));

        float startY = 186f;
        float stepY = 92f;
        for (int i = 0; i < Levels.Length; i++)
        {
            LevelDefinition lvl = Levels[i];
            Action onClick = () => LoadSceneInternal(lvl.PrimaryScene, lvl.FallbackScene);

            GameObject btn = CreateButton(
                parent,
                "Btn_" + lvl.Id,
                lvl.DisplayName,
                lvl.AccentColor,
                new Vector2(700f, 78f),
                22,
                onClick,
                out Text lbl
            );
            lbl.supportRichText = true;
            RectTransform rt = btn.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(0f, startY - i * stepY);
            levelLabels.Add(lbl);

            if (addXRInteractables)
                AttachXRButtonCollider(btn, new Vector3(700f, 78f, 24f), onClick);
        }

        // VR Comfort & Haptics Row (AA3 / AA6)
        Action toggleVig = () => { UnifiedVRComfortPro.ToggleVignette(); RefreshUIState(); };
        GameObject vigBtn = CreateButton(
            parent, "Btn_Vignette", "Vignette: ON",
            new Color(0.18f, 0.24f, 0.34f, 1f), new Vector2(215f, 50f), 17,
            toggleVig, out vignetteLabel
        );
        vigBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-240f, -196f);
        if (addXRInteractables) AttachXRButtonCollider(vigBtn, new Vector3(215f, 50f, 24f), toggleVig);

        Action toggleTurn = () => { UnifiedVRComfortPro.ToggleSnapTurn(); RefreshUIState(); };
        GameObject turnBtn = CreateButton(
            parent, "Btn_Turn", "Turn: SNAP",
            new Color(0.18f, 0.24f, 0.34f, 1f), new Vector2(215f, 50f), 17,
            toggleTurn, out turnLabel
        );
        turnBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -196f);
        if (addXRInteractables) AttachXRButtonCollider(turnBtn, new Vector3(215f, 50f, 24f), toggleTurn);

        Action toggleHap = () => { UnifiedVRHapticsPro.ToggleHaptics(); RefreshUIState(); };
        GameObject hapBtn = CreateButton(
            parent, "Btn_Haptics", "Haptics: ON",
            new Color(0.18f, 0.24f, 0.34f, 1f), new Vector2(215f, 50f), 17,
            toggleHap, out hapticsLabel
        );
        hapBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(240f, -196f);
        if (addXRInteractables) AttachXRButtonCollider(hapBtn, new Vector3(215f, 50f, 24f), toggleHap);

        // Bottom row: Restart | Main Hub | Close Menu
        restartBtn = CreateButton(
            parent, "Btn_Restart", "Restart Level",
            new Color(0.28f, 0.30f, 0.38f, 1f), new Vector2(215f, 56f), 20,
            RestartCurrentLevel, out _
        );
        restartBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-240f, -264f);
        if (addXRInteractables) AttachXRButtonCollider(restartBtn, new Vector3(215f, 56f, 24f), RestartCurrentLevel);

        GameObject hubBtn = CreateButton(
            parent, "Btn_Hub", "Main Menu Hub",
            new Color(0.24f, 0.32f, 0.48f, 1f), new Vector2(215f, 56f), 20,
            () => LoadSceneInternal(HubSceneName, null), out _
        );
        hubBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -264f);
        if (addXRInteractables) AttachXRButtonCollider(hubBtn, new Vector3(215f, 56f, 24f), () => LoadSceneInternal(HubSceneName, null));

        resumeBtn = CreateButton(
            parent, "Btn_Resume", "Close Menu",
            new Color(0.22f, 0.48f, 0.34f, 1f), new Vector2(215f, 56f), 20,
            () => CloseMenuInternal(true), out _
        );
        resumeBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(240f, -264f);
        if (addXRInteractables) AttachXRButtonCollider(resumeBtn, new Vector3(215f, 56f, 24f), () => CloseMenuInternal(true));

        statusText = CreateText(parent, "Status", "", 16, FontStyle.Italic,
            new Color(1f, 0.72f, 0.35f, 1f), new Vector2(0f, -334f), new Vector2(760f, 48f));
    }

    private GameObject CreateButton(
        Transform parent,
        string name,
        string label,
        Color bgColor,
        Vector2 size,
        int fontSize,
        Action onClick,
        out Text labelComponent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;

        Image img = go.GetComponent<Image>();
        img.color = bgColor;

        Button btn = go.GetComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        btn.colors = cb;
        btn.onClick.AddListener(() =>
        {
            UnifiedVRHapticsPro.PulseMenuClick();
            onClick?.Invoke();
        });

        labelComponent = CreateText(go.transform, "Label", label, fontSize, FontStyle.Bold, Color.white, Vector2.zero, size - new Vector2(24f, 8f));
        labelComponent.raycastTarget = false;
        return go;
    }

    private Text CreateText(Transform parent, string name, string content, int fontSize, FontStyle style, Color color, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Text t = go.GetComponent<Text>();
        t.font = uiFont;
        t.text = content;
        t.fontSize = fontSize;
        t.fontStyle = style;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    private void AttachXRButtonCollider(GameObject buttonGo, Vector3 boxSize, Action onSelect)
    {
        BoxCollider col = buttonGo.AddComponent<BoxCollider>();
        col.size = boxSize;
        col.isTrigger = true;

        VRMenuClickTarget clickTarget = buttonGo.AddComponent<VRMenuClickTarget>();
        clickTarget.OnActivate = () =>
        {
            UnifiedVRHapticsPro.PulseMenuClick();
            onSelect?.Invoke();
        };
        clickTarget.BackgroundImage = buttonGo.GetComponent<Image>();
        clickTarget.BaseColor = clickTarget.BackgroundImage != null ? clickTarget.BackgroundImage.color : Color.white;

        XRSimpleInteractable interactable = buttonGo.AddComponent<XRSimpleInteractable>();
        interactable.hoverEntered.AddListener((HoverEnterEventArgs _) => clickTarget.SetHovered(true));
        interactable.hoverExited.AddListener((HoverExitEventArgs _) => clickTarget.SetHovered(false));
        interactable.selectEntered.AddListener((SelectEnterEventArgs _) =>
        {
            if (Time.unscaledTime - lastClickTime > 0.2f)
            {
                lastClickTime = Time.unscaledTime;
                UnifiedVRHapticsPro.PulseMenuClick();
                onSelect?.Invoke();
            }
        });
    }

    private static bool SceneMatchesLevel(string sceneName, LevelDefinition lvl)
    {
        return string.Equals(sceneName, lvl.PrimaryScene, StringComparison.OrdinalIgnoreCase)
               || (!string.IsNullOrEmpty(lvl.FallbackScene) && string.Equals(sceneName, lvl.FallbackScene, StringComparison.OrdinalIgnoreCase));
    }

    private static string GetFriendlySceneName(string sceneName)
    {
        for (int i = 0; i < Levels.Length; i++)
        {
            if (SceneMatchesLevel(sceneName, Levels[i]))
                return Levels[i].DisplayName;
        }
        return sceneName;
    }

    private static Font LoadBuiltinFont()
    {
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return f;
    }
}
