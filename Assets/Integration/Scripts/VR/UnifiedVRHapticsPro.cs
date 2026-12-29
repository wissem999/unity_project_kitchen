using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Unified VR Haptic Feedback controller (AA3 / AA5 / AA6) active across ALL 4 kitchens & Hub.
/// Sends OpenXR / Unity XR controller haptic impulses on:
/// - Grab / Release of any XRGrabInteractable
/// - Hover entry (subtle tactile tick)
/// - XRSocketInteractor snap
/// - Cooking steps, slicing, oven ding, customer serve celebration, and errors
/// - VR Menu button clicks
/// Works safely on real headsets (Quest / PCVR via OpenXR) and degrades gracefully on XR Simulator.
/// </summary>
public class UnifiedVRHapticsPro : MonoBehaviour
{
    public static UnifiedVRHapticsPro Instance { get; private set; }
    public static bool HapticsEnabled { get; set; } = true;
    public static string LastPulseSummary { get; private set; } = "Ready";
    public static int TotalPulsesSent { get; private set; }

    private readonly HashSet<int> hookedGrabIds = new HashSet<int>();
    private readonly HashSet<int> hookedSocketIds = new HashSet<int>();
    private float nextScanTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("UnifiedVRHapticsPro");
        DontDestroyOnLoad(go);
        go.AddComponent<UnifiedVRHapticsPro>();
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
        hookedGrabIds.Clear();
        hookedSocketIds.Clear();
        nextScanTime = 0f;
        ScanAndHookSceneInteractables();
    }

    private void Update()
    {
        if (Time.unscaledTime >= nextScanTime)
        {
            nextScanTime = Time.unscaledTime + 1.0f;
            ScanAndHookSceneInteractables();
        }
    }

    private void ScanAndHookSceneInteractables()
    {
        XRGrabInteractable[] grabs = FindObjectsByType<XRGrabInteractable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < grabs.Length; i++)
        {
            XRGrabInteractable grab = grabs[i];
            if (grab == null) continue;
            int id = grab.GetInstanceID();
            if (!hookedGrabIds.Add(id)) continue;

            grab.hoverEntered.AddListener(OnGrabHover);
            grab.selectEntered.AddListener(OnGrabSelect);
            grab.selectExited.AddListener(OnGrabRelease);
        }

        XRSocketInteractor[] sockets = FindObjectsByType<XRSocketInteractor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < sockets.Length; i++)
        {
            XRSocketInteractor sock = sockets[i];
            if (sock == null) continue;
            int id = sock.GetInstanceID();
            if (!hookedSocketIds.Add(id)) continue;

            sock.selectEntered.AddListener(OnSocketSnap);
        }
    }

    private void OnGrabHover(HoverEnterEventArgs args)
    {
        XRNode? node = GuessHandFromInteractor(args.interactorObject);
        SendPulse(node, 0.12f, 0.025f, "Hover");
    }

    private void OnGrabSelect(SelectEnterEventArgs args)
    {
        if (args.interactorObject is XRSocketInteractor) return;
        XRNode? node = GuessHandFromInteractor(args.interactorObject);
        SendPulse(node, 0.38f, 0.07f, "Grab");
    }

    private void OnGrabRelease(SelectExitEventArgs args)
    {
        if (args.interactorObject is XRSocketInteractor) return;
        XRNode? node = GuessHandFromInteractor(args.interactorObject);
        SendPulse(node, 0.18f, 0.035f, "Release");
    }

    private void OnSocketSnap(SelectEnterEventArgs args)
    {
        PulseSocketSnap();
    }

    private static XRNode? GuessHandFromInteractor(IXRInteractor interactor)
    {
        Transform t = interactor != null ? interactor.transform : null;
        while (t != null)
        {
            string n = t.name.ToLowerInvariant();
            if (n.Contains("left")) return XRNode.LeftHand;
            if (n.Contains("right")) return XRNode.RightHand;
            t = t.parent;
        }
        return null;
    }

    public static void PulseHover(XRNode? hand = null) => SendPulse(hand, 0.12f, 0.025f, "Hover");
    public static void PulseGrab(XRNode? hand = null) => SendPulse(hand, 0.40f, 0.07f, "Grab");
    public static void PulseSocketSnap() => SendPulse(null, 0.55f, 0.09f, "Socket Snap");
    public static void PulseCookStep() => SendPulse(null, 0.38f, 0.11f, "Cook Step");
    public static void PulseSlice() => SendPulse(null, 0.48f, 0.08f, "Slice");
    public static void PulseMenuClick() => SendPulse(null, 0.25f, 0.04f, "Menu Click");
    public static void PulseError() => SendPulse(null, 0.65f, 0.18f, "Error");

    public static void PulseServeSuccess()
    {
        SendPulse(null, 0.78f, 0.16f, "Order Served!");
    }

    public static void ToggleHaptics()
    {
        HapticsEnabled = !HapticsEnabled;
        if (HapticsEnabled)
        {
            SendPulse(null, 0.35f, 0.06f, "Haptics ON");
        }
        else
        {
            LastPulseSummary = "OFF";
        }
    }

    public static void SendPulse(XRNode? hand, float amplitude, float duration, string label)
    {
        if (!HapticsEnabled) return;

        amplitude = Mathf.Clamp01(amplitude);
        duration = Mathf.Clamp(duration, 0.01f, 0.5f);
        TotalPulsesSent++;
        LastPulseSummary = $"{label} ({amplitude:0.00} / {duration * 1000f:0}ms)";

        if (hand.HasValue)
        {
            SendToNode(hand.Value, amplitude, duration);
        }
        else
        {
            SendToNode(XRNode.LeftHand, amplitude, duration);
            SendToNode(XRNode.RightHand, amplitude, duration);
        }
    }

    private static void SendToNode(XRNode node, float amplitude, float duration)
    {
        UnityEngine.XR.InputDevice device = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(node);
        if (!device.isValid) return;

        if (device.TryGetHapticCapabilities(out HapticCapabilities caps) && caps.supportsImpulse)
        {
            device.SendHapticImpulse(0u, amplitude, duration);
        }
    }
}
