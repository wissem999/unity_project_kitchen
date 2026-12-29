using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Shared XR-grabbable dish/ingredient tag for unified Pizza & Burger stations.
/// Ensures clean Rigidbody physics, XRGrabInteractable dynamic attach, and home respawn position.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(XRGrabInteractable))]
public class UnifiedDishItemPro : MonoBehaviour
{
    public DishItemKind kind = DishItemKind.None;
    public string displayName = "Ingredient";
    public bool respawnable = true;

    [HideInInspector] public Vector3 homePosition;
    [HideInInspector] public Quaternion homeRotation;
    [HideInInspector] public bool consumed;

    private XRGrabInteractable grab;
    private Rigidbody body;

    public bool IsHeld => grab != null && grab.isSelected;
    public XRGrabInteractable Grab => grab;
    public Rigidbody Body => body;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        grab = GetComponent<XRGrabInteractable>();

        if (body != null)
        {
            body.collisionDetectionMode = CollisionDetectionMode.Continuous;
            body.mass = 0.25f;
        }

        if (grab != null)
        {
            grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            grab.useDynamicAttach = true;
            grab.throwOnDetach = true;
        }

        homePosition = transform.position;
        homeRotation = transform.rotation;
    }

    public void SetHome(Vector3 pos, Quaternion rot)
    {
        homePosition = pos;
        homeRotation = rot;
    }

    public void MarkConsumed()
    {
        consumed = true;
        if (grab != null) grab.enabled = false;
        if (body != null)
        {
            body.isKinematic = true;
            body.useGravity = false;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
    }

    public void ResetToHome()
    {
        if (consumed) return;
        if (body != null)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = false;
            body.useGravity = true;
        }
        transform.SetPositionAndRotation(homePosition + Vector3.up * 0.08f, homeRotation);
    }
}
