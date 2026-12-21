using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRSimpleInteractable))]
public class VRMenuButtonPro : MonoBehaviour
{
    public VRMenuLoaderPro loader;

    void Awake()
    {
        XRSimpleInteractable interactable = GetComponent<XRSimpleInteractable>();
        interactable.selectEntered.AddListener(OnSelected);
    }

    void OnSelected(SelectEnterEventArgs args)
    {
        if (loader == null) loader = FindAnyObjectByType<VRMenuLoaderPro>();
        if (loader != null) loader.LoadGame();
    }
}
