using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Attach to any food item (Meat_Prefab, Cube veggie, MeatCube, FilledSandwich) to make it
/// fully XR-grabbable. Works alongside the existing CookableMeat / FoodItem tags.
/// When grabbed: disables Rigidbody gravity & velocity (XRI handles physics).
/// When released: re-enables gravity and optionally applies throw velocity.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(XRGrabInteractable))]
public class XRFoodItem : MonoBehaviour
{
    private XRGrabInteractable _grabInteractable;
    private Rigidbody _rb;

    // Track which hand is holding this, so WrapAssembly / PanCooking can detect "held by player"
    public bool IsHeld => _grabInteractable != null && _grabInteractable.isSelected;

    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _grabInteractable = GetComponent<XRGrabInteractable>();

        // Lock held object cleanly to the hand so it moves with the player without flying off
        _grabInteractable.movementType = XRBaseInteractable.MovementType.Kinematic;
        _grabInteractable.useDynamicAttach = true;
        _grabInteractable.throwOnDetach = true;
        _grabInteractable.throwSmoothingDuration = 0.1f;
        _grabInteractable.throwVelocityScale = 1.5f;
    }

    public Transform GetHeldByTransform()
    {
        if (_grabInteractable == null || !_grabInteractable.isSelected) return null;
        var interactors = _grabInteractable.interactorsSelecting;
        if (interactors.Count > 0)
        {
            return (interactors[0] as MonoBehaviour)?.transform;
        }
        return null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterSceneHook()
    {
        DisableRayAttachMomentum();
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        DisableRayAttachMomentum();
    }

    private static void DisableRayAttachMomentum()
    {
        var attachControllers = FindObjectsByType<InteractionAttachController>(FindObjectsSortMode.None);
        foreach (var attach in attachControllers)
        {
            attach.useDistanceBasedVelocityScaling = false;
            attach.useMomentum = false;
        }
    }
}

