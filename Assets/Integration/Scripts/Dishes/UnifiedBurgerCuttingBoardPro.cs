using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Unified Burger Cutting Board (Level 4 - Sara) mounted on the shared restaurant Prep Table.
/// Features a real XRSocketInteractor for whole tomatoes + VR Knife slicing (plus F key fallback for XR Simulator).
/// </summary>
[RequireComponent(typeof(XRSocketInteractor))]
public class UnifiedBurgerCuttingBoardPro : MonoBehaviour
{
    public float proximityRadius = 0.38f;
    public Transform knifeTransform;

    private XRSocketInteractor socket;
    private TextMeshPro statusLabel;
    private UnifiedDishItemPro stagedTomato;
    private float nextCheckTime;

    private void Awake()
    {
        socket = GetComponent<XRSocketInteractor>();
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void Start()
    {
        if (socket != null && socket.interactionManager == null)
            socket.interactionManager = FindAnyObjectByType<XRInteractionManager>();
        BuildLabel();
        SetLabel("CUTTING BOARD\nPlace Tomato & Slice (Knife / F)");
    }

    private void OnEnable()
    {
        if (socket != null) socket.selectEntered.AddListener(OnSocketSelect);
    }

    private void OnDisable()
    {
        if (socket != null) socket.selectEntered.RemoveListener(OnSocketSelect);
    }

    private void Update()
    {
        if (statusLabel != null && Camera.main != null)
        {
            Vector3 dir = statusLabel.transform.position - Camera.main.transform.position;
            if (dir.sqrMagnitude > 0.001f) statusLabel.transform.rotation = Quaternion.LookRotation(dir);
        }

        if (stagedTomato != null && (stagedTomato.consumed || Vector3.Distance(stagedTomato.transform.position, transform.position) > 0.45f))
        {
            stagedTomato = null;
            SetLabel("CUTTING BOARD\nPlace Tomato & Slice (Knife / F)");
        }

        if (stagedTomato != null)
        {
            bool knifeTouched = knifeTransform != null && Vector3.Distance(knifeTransform.position, stagedTomato.transform.position) < 0.28f;
            bool keyPressed = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) keyPressed = true;
#endif
            if (knifeTouched || keyPressed)
            {
                SliceStagedTomato();
            }
            return;
        }

        if (Time.time < nextCheckTime) return;
        nextCheckTime = Time.time + 0.25f;

        UnifiedDishItemPro[] items = FindObjectsByType<UnifiedDishItemPro>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < items.Length; i++)
        {
            UnifiedDishItemPro item = items[i];
            if (item == null || item.consumed || item.IsHeld) continue;
            if (item.kind != DishItemKind.BurgerTomatoWhole) continue;

            if (Vector3.Distance(item.transform.position, transform.position) <= proximityRadius)
            {
                StageTomato(item);
                break;
            }
        }
    }

    private void OnSocketSelect(SelectEnterEventArgs args)
    {
        StartCoroutine(HandleSocketSelect(args.interactableObject));
    }

    private IEnumerator HandleSocketSelect(IXRSelectInteractable interactable)
    {
        yield return null;
        Transform t = interactable != null ? interactable.transform : null;
        if (socket != null && socket.interactionManager != null && interactable != null && socket.hasSelection)
        {
            socket.interactionManager.SelectExit(socket, interactable);
        }
        if (t == null) yield break;

        UnifiedDishItemPro item = t.GetComponent<UnifiedDishItemPro>();
        if (item != null && !item.consumed && item.kind == DishItemKind.BurgerTomatoWhole)
        {
            StageTomato(item);
        }
    }

    private void StageTomato(UnifiedDishItemPro tomato)
    {
        stagedTomato = tomato;
        tomato.transform.position = transform.position + Vector3.up * 0.06f;
        if (tomato.Body != null)
        {
            tomato.Body.linearVelocity = Vector3.zero;
            tomato.Body.angularVelocity = Vector3.zero;
        }
        SetLabel("TOMATO READY!\nTouch with Knife (or Press F)");
    }

    public void SliceStagedTomato()
    {
        if (stagedTomato == null) return;

        Vector3 pos = stagedTomato.transform.position;
        stagedTomato.MarkConsumed();
        Destroy(stagedTomato.gameObject);
        stagedTomato = null;

        GameObject slice = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        slice.name = "SlicedTomato_Ready";
        slice.transform.position = pos + Vector3.up * 0.03f;
        slice.transform.localScale = new Vector3(0.18f, 0.014f, 0.18f);

        Renderer r = slice.GetComponent<Renderer>();
        if (r != null)
            r.sharedMaterial = UnifiedDispenserPro.CreateUrpMaterial(new Color(0.92f, 0.18f, 0.15f, 1f), 0.5f);

        Rigidbody rb = slice.AddComponent<Rigidbody>();
        rb.mass = 0.18f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        XRGrabInteractable grab = slice.AddComponent<XRGrabInteractable>();
        grab.useDynamicAttach = true;
        grab.throwOnDetach = true;

        UnifiedDishItemPro item = slice.AddComponent<UnifiedDishItemPro>();
        item.kind = DishItemKind.BurgerTomatoSliced;
        item.displayName = "Sliced Tomato";
        item.SetHome(slice.transform.position, Quaternion.identity);

        AudioPro.Play(AudioPro.Sfx.Place);
        UnifiedVRHapticsPro.PulseSlice();
        SetLabel("TOMATO SLICED!\nStack on Burger Plate");
        GameManagerPro.Instance?.Notify("Tomato sliced! Add it to the Burger Plate.");
    }

    private void SetLabel(string txt)
    {
        if (statusLabel != null) statusLabel.text = txt;
    }

    private void BuildLabel()
    {
        GameObject go = new GameObject("CuttingBoardLabel");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0.36f, 0f);
        statusLabel = go.AddComponent<TextMeshPro>();
        statusLabel.fontSize = 1.6f;
        statusLabel.alignment = TextAlignmentOptions.Center;
        statusLabel.color = new Color(0.55f, 1f, 0.65f, 1f);
        statusLabel.outlineWidth = 0.2f;
        statusLabel.outlineColor = Color.black;
    }
}
