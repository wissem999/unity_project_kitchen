using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Unified VR Comfort & Ergonomics system (AA3 / AA4 / AA6) automatically active across ALL 4 kitchens & Hub:
/// 1. Dynamic Tunneling Vignette during continuous movement/rotation (key V or Menu button).
/// 2. Snap Turn enabled by default, switchable to Continuous Turn (key B or Menu button).
/// 3. Seated / Standing ergonomic height toggle (key H or Menu button).
/// 4. Guarantees TeleportationProvider + floor TeleportationArea are present in every scene.
/// </summary>
public class UnifiedVRComfortPro : MonoBehaviour
{
    public static UnifiedVRComfortPro Instance { get; private set; }

    public static bool VignetteEnabled { get; private set; } = true;
    public static bool SnapTurnEnabled { get; private set; } = true;
    public static bool SeatedMode { get; private set; } = false;

    [Range(0f, 1f)] public float maxVignette = 0.80f;
    public float fullEffectSpeed = 1.8f;
    public float smoothing = 6f;

    private XROrigin xrOrigin;
    private Transform cam;
    private Material vignetteMat;
    private Vector3 lastPos;
    private float lastYaw;
    private float strength;
    private float baseOffsetY = 1.36f;

    private readonly List<Behaviour> snapProviders = new List<Behaviour>();
    private readonly List<Behaviour> continuousTurnProviders = new List<Behaviour>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterHook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        AttachToActiveOrigin();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AttachToActiveOrigin();
    }

    private static void AttachToActiveOrigin()
    {
        XROrigin origin = FindAnyObjectByType<XROrigin>();
        if (origin == null) return;

        // Avoid duplicate comfort vignette if legacy BurgerKitchen.VRComfort is already attached
        if (origin.GetComponent("VRComfort") != null) return;

        UnifiedVRComfortPro existing = origin.GetComponent<UnifiedVRComfortPro>();
        if (existing == null)
        {
            origin.gameObject.AddComponent<UnifiedVRComfortPro>();
        }
    }

    private void Awake()
    {
        Instance = this;
        xrOrigin = GetComponent<XROrigin>();
    }

    private void Start()
    {
        Camera c = GetComponentInChildren<Camera>();
        if (c == null) c = Camera.main;
        if (c == null) { enabled = false; return; }
        cam = c.transform;

        lastPos = transform.position;
        lastYaw = transform.eulerAngles.y;

        if (xrOrigin != null && xrOrigin.CameraFloorOffsetObject != null)
        {
            baseOffsetY = xrOrigin.CameraFloorOffsetObject.transform.localPosition.y;
        }

        BuildVignette();
        DiscoverTurnProviders();
        ApplyTurnMode();
        ApplyHeightMode();
        EnsureTeleportationReady();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void DiscoverTurnProviders()
    {
        snapProviders.Clear();
        continuousTurnProviders.Clear();
        foreach (MonoBehaviour mb in GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null) continue;
            string n = mb.GetType().Name;
            if (n.Contains("SnapTurnProvider")) snapProviders.Add(mb);
            else if (n.Contains("ContinuousTurnProvider")) continuousTurnProviders.Add(mb);
        }
    }

    private void BuildVignette()
    {
        if (cam == null || cam.Find("UnifiedComfortVignette") != null) return;

        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                tex.SetPixel(x, y, new Color(0f, 0f, 0f, Mathf.SmoothStep(0.38f, 1.02f, d)));
            }
        }
        tex.Apply();

        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) return;

        vignetteMat = new Material(sh)
        {
            mainTexture = tex,
            color = new Color(1f, 1f, 1f, 0f),
            renderQueue = 4000
        };

        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = "UnifiedComfortVignette";
        Collider col = q.GetComponent<Collider>();
        if (col != null) Destroy(col);
        q.transform.SetParent(cam, false);
        q.transform.localPosition = new Vector3(0f, 0f, 0.12f);
        q.transform.localScale = new Vector3(0.5f, 0.5f, 1f);

        MeshRenderer r = q.GetComponent<MeshRenderer>();
        r.sharedMaterial = vignetteMat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    private void EnsureTeleportationReady()
    {
        if (FindAnyObjectByType<TeleportationProvider>() == null)
        {
            gameObject.AddComponent<TeleportationProvider>();
        }

        if (FindObjectsByType<TeleportationArea>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 0)
        {
            GameObject floor = GameObject.Find("Floor") ?? GameObject.Find("Restaurant Floor");
            if (floor == null)
            {
                floor = new GameObject("Unified_TeleportFloor");
                floor.transform.position = new Vector3(0f, 0.01f, 0f);
                BoxCollider bc = floor.AddComponent<BoxCollider>();
                bc.size = new Vector3(14f, 0.02f, 14f);
            }
            if (floor.GetComponent<Collider>() == null)
            {
                BoxCollider bc = floor.AddComponent<BoxCollider>();
                bc.size = new Vector3(14f, 0.05f, 14f);
            }
            TeleportationArea area = floor.AddComponent<TeleportationArea>();
            area.interactionManager = FindAnyObjectByType<XRInteractionManager>();
        }
    }

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.vKey.wasPressedThisFrame) ToggleVignette();
            if (kb.bKey.wasPressedThisFrame) ToggleSnapTurn();
            if (kb.hKey.wasPressedThisFrame) ToggleSeatedMode();
        }
#endif
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        float speed = Vector3.ProjectOnPlane(transform.position - lastPos, Vector3.up).magnitude / dt;
        float yawRate = Mathf.Abs(Mathf.DeltaAngle(lastYaw, transform.eulerAngles.y)) / dt;
        lastPos = transform.position;
        lastYaw = transform.eulerAngles.y;

        float rotFactor = SnapTurnEnabled ? 0f : Mathf.Clamp01(yawRate / 90f);
        float target = VignetteEnabled ? Mathf.Clamp01(Mathf.Max(speed / fullEffectSpeed, rotFactor)) * maxVignette : 0f;
        strength = Mathf.Lerp(strength, target, smoothing * dt);

        if (vignetteMat != null)
        {
            vignetteMat.color = new Color(1f, 1f, 1f, strength);
        }
    }

    public static void ToggleVignette()
    {
        VignetteEnabled = !VignetteEnabled;
        UnifiedVRHapticsPro.PulseMenuClick();
        Announce("Comfort Vignette: " + (VignetteEnabled ? "ON" : "OFF"));
    }

    public static void ToggleSnapTurn()
    {
        SnapTurnEnabled = !SnapTurnEnabled;
        if (Instance != null) Instance.ApplyTurnMode();
        UnifiedVRHapticsPro.PulseMenuClick();
        Announce("VR Turn Mode: " + (SnapTurnEnabled ? "Snap Turn" : "Smooth Turn"));
    }

    public static void ToggleSeatedMode()
    {
        SeatedMode = !SeatedMode;
        if (Instance != null) Instance.ApplyHeightMode();
        UnifiedVRHapticsPro.PulseMenuClick();
        Announce("VR Posture: " + (SeatedMode ? "Seated (+0.35m)" : "Standing"));
    }

    private void ApplyTurnMode()
    {
        for (int i = 0; i < snapProviders.Count; i++)
            if (snapProviders[i] != null) snapProviders[i].enabled = SnapTurnEnabled;
        for (int i = 0; i < continuousTurnProviders.Count; i++)
            if (continuousTurnProviders[i] != null) continuousTurnProviders[i].enabled = !SnapTurnEnabled;
    }

    private void ApplyHeightMode()
    {
        if (xrOrigin == null || xrOrigin.CameraFloorOffsetObject == null) return;
        Vector3 p = xrOrigin.CameraFloorOffsetObject.transform.localPosition;
        p.y = SeatedMode ? baseOffsetY + 0.35f : baseOffsetY;
        xrOrigin.CameraFloorOffsetObject.transform.localPosition = p;
    }

    private static void Announce(string msg)
    {
        Debug.Log("[UnifiedVRComfort] " + msg);
        GameManagerPro.Instance?.Notify(msg);
    }
}
