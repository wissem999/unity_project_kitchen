using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(ChickenPro))]
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(XRGrabInteractable))]
public class ChickenGrabBridgePro : MonoBehaviour
{
    public ChickenPro chicken;
    public Rigidbody body;

    XRGrabInteractable grab;
    bool consumed;

    public bool IsHeld => grab != null && grab.isSelected;

    void Awake()
    {
        if (chicken == null) chicken = GetComponent<ChickenPro>();
        if (body == null) body = GetComponent<Rigidbody>();
        grab = GetComponent<XRGrabInteractable>();
    }

    void OnEnable()
    {
        if (grab == null) grab = GetComponent<XRGrabInteractable>();
        if (grab == null) return;
        grab.selectEntered.AddListener(OnGrabbed);
        grab.selectExited.AddListener(OnReleased);
    }

    void OnDisable()
    {
        if (grab == null) return;
        grab.selectEntered.RemoveListener(OnGrabbed);
        grab.selectExited.RemoveListener(OnReleased);
    }

    void OnGrabbed(SelectEnterEventArgs args)
    {
        consumed = false;
        if (chicken != null)
        {
            chicken.SetHeld(true);
            chicken.SetCollidersEnabled(true);
        }
        if (body != null)
        {
            body.isKinematic = false;
            body.useGravity = false;
        }
    }

    void OnReleased(SelectExitEventArgs args)
    {
        if (chicken != null) chicken.SetHeld(false);
        StartCoroutine(FinishRelease());
    }

    IEnumerator FinishRelease()
    {
        yield return null;
        if (consumed || this == null || body == null) yield break;
        body.isKinematic = false;
        body.useGravity = true;
    }

    public void Consume()
    {
        consumed = true;
        if (body != null)
        {
            body.isKinematic = true;
            body.useGravity = false;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
    }

    public void SetResting()
    {
        consumed = true;
        if (body != null)
        {
            body.isKinematic = true;
            body.useGravity = false;
        }
    }
}
