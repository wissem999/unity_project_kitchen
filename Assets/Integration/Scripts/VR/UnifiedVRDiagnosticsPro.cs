using System.Text;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Unified VR Diagnostics & Rubric Health Overlay (AA4 / AA5.C4 / AA6) active across ALL 4 kitchens.
/// - Automatically audits XR setup on scene load and logs a crisp health report to the Console.
/// - Press F1 at any time during Play to display live FPS, Comfort, Haptics, Sockets, Teleport, and Tracking status.
/// </summary>
public class UnifiedVRDiagnosticsPro : MonoBehaviour
{
    public static UnifiedVRDiagnosticsPro Instance { get; private set; }

    private bool showPanel;
    private float smoothedFps = 90f;
    private GUIStyle boxStyle;
    private string lastAuditSummary = "Pending...";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("UnifiedVRDiagnosticsPro");
        DontDestroyOnLoad(go);
        go.AddComponent<UnifiedVRDiagnosticsPro>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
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
        Invoke(nameof(RunSceneAudit), 0.35f);
    }

    private void RunSceneAudit()
    {
        Scene scene = SceneManager.GetActiveScene();
        int problems = 0;
        StringBuilder issues = new StringBuilder();

        int listeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length;
        if (listeners != 1) { problems++; issues.Append($"AudioListeners={listeners}; "); }

        XROrigin origin = FindAnyObjectByType<XROrigin>();
        if (origin != null && origin.transform.lossyScale != Vector3.one)
        {
            problems++;
            issues.Append($"XROriginScale={origin.transform.lossyScale}; ");
        }

        bool hasManager = FindAnyObjectByType<XRInteractionManager>() != null;
        int grabs = FindObjectsByType<XRGrabInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        int sockets = FindObjectsByType<XRSocketInteractor>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        int teleports = FindObjectsByType<TeleportationArea>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;

        if (origin != null && !hasManager) { problems++; issues.Append("Missing XRInteractionManager; "); }

        lastAuditSummary = $"Scene={scene.name} | Grabs={grabs} | XRISockets={sockets} | Teleports={teleports} | Issues={problems}";
        if (problems == 0)
            Debug.Log("[UnifiedVRDiag] PASS: " + lastAuditSummary);
        else
            Debug.LogWarning("[UnifiedVRDiag] WARN: " + lastAuditSummary + " -> " + issues);
    }

    private void Update()
    {
        float instantFps = 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f);
        smoothedFps = Mathf.Lerp(smoothedFps, instantFps, 0.1f);

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
            showPanel = !showPanel;
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.F1))
            showPanel = !showPanel;
#endif
    }

    private void OnGUI()
    {
        if (!showPanel) return;

        if (boxStyle == null)
        {
            boxStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.UpperLeft,
                fontSize = 14,
                richText = true
            };
        }

        XROrigin origin = FindAnyObjectByType<XROrigin>();
        UnityEngine.XR.InputDevice hmd = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(XRNode.Head);
        UnityEngine.XR.InputDevice left = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        UnityEngine.XR.InputDevice right = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

        int grabs = FindObjectsByType<XRGrabInteractable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length;
        int sockets = FindObjectsByType<XRSocketInteractor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length;
        int teleports = FindObjectsByType<TeleportationArea>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length;

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("<b>UNIFIED KITCHEN VR DIAGNOSTICS</b>  (F1 to hide)");
        sb.AppendLine($"Scene: <b>{SceneManager.GetActiveScene().name}</b>  |  Mode: {(GameManagerPro.Instance != null ? GameManagerPro.Instance.ActiveDishMode.ToString() : "Hub")}");
        sb.AppendLine($"FPS: {smoothedFps:0}" + (smoothedFps < 72f ? " <color=orange>(<72)</color>" : " <color=lime>(OK)</color>"));
        sb.AppendLine($"XR Devices: HMD={(hmd.isValid ? "<color=lime>ON</color>" : "Sim")} | L={(left.isValid ? "OK" : "Sim")} | R={(right.isValid ? "OK" : "Sim")}");
        if (origin != null)
            sb.AppendLine($"XR Origin Scale: {origin.transform.lossyScale:F2}");
        sb.AppendLine($"XRI Criteria: Grabs={grabs} | XRSocketInteractors={sockets} | TeleportAreas={teleports}");
        sb.AppendLine($"Comfort (V/B/H): Vignette={(UnifiedVRComfortPro.VignetteEnabled ? "ON" : "OFF")} | Turn={(UnifiedVRComfortPro.SnapTurnEnabled ? "Snap" : "Smooth")} | Posture={(UnifiedVRComfortPro.SeatedMode ? "Seated" : "Standing")}");
        sb.AppendLine($"Haptics: {(UnifiedVRHapticsPro.HapticsEnabled ? "ON" : "OFF")} | Pulses={UnifiedVRHapticsPro.TotalPulsesSent} ({UnifiedVRHapticsPro.LastPulseSummary})");
        sb.AppendLine($"Robustness Guard: {UnifiedVRRobustnessPro.ItemsRecoveredCount} dropped item(s) recovered");

        GUIContent content = new GUIContent(sb.ToString());
        Vector2 size = boxStyle.CalcSize(content);
        GUI.Box(new Rect(14f, 14f, size.x + 22f, size.y + 16f), content, boxStyle);
    }
}
