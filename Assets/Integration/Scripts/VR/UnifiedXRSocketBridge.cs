using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Companion bridge for Unity's official XRSocketInteractor across ALL 4 unified kitchens.
/// Ensures:
/// - Clean XRInteractionManager binding at runtime
/// - Haptic confirmation on socket snap
/// - Automatic SelectExit when configured as pass-through (so custom cooking stations, wrap assembly,
///   bucket, and customer serve zones work seamlessly with real XRSocketInteractor without fighting it).
/// </summary>
[RequireComponent(typeof(XRSocketInteractor))]
public class UnifiedXRSocketBridge : MonoBehaviour
{
    [Tooltip("If true, immediately releases the snapped item from the socket so the station script can process/consume it.")]
    public bool releaseAfterSnap = true;

    private XRSocketInteractor socket;

    private void Awake()
    {
        socket = GetComponent<XRSocketInteractor>();
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void Start()
    {
        if (socket != null && socket.interactionManager == null)
        {
            socket.interactionManager = FindAnyObjectByType<XRInteractionManager>();
        }
    }

    private void OnEnable()
    {
        if (socket != null) socket.selectEntered.AddListener(OnSelectEntered);
    }

    private void OnDisable()
    {
        if (socket != null) socket.selectEntered.RemoveListener(OnSelectEntered);
    }

    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        UnifiedVRHapticsPro.PulseSocketSnap();
        if (releaseAfterSnap && args.interactableObject != null)
        {
            StartCoroutine(ReleaseNextFrame(args.interactableObject));
        }
    }

    private IEnumerator ReleaseNextFrame(IXRSelectInteractable interactable)
    {
        yield return null;
        if (socket != null && socket.interactionManager != null && interactable != null)
        {
            if (socket.hasSelection)
            {
                socket.interactionManager.SelectExit(socket, interactable);
            }
        }
    }
}
