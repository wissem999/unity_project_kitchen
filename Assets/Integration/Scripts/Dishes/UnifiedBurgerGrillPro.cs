using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Unified Burger Grill Station (Level 4 - Sara) mounted on the shared restaurant Prep Table.
/// Uses an official XRSocketInteractor (+ proximity fallback) to sear BurgerRawPatty -> BurgerCookedPatty.
/// </summary>
[RequireComponent(typeof(XRSocketInteractor))]
public class UnifiedBurgerGrillPro : MonoBehaviour
{
    public float cookDuration = 3.5f;
    public float proximityRadius = 0.38f;
    public Light grillGlow;

    private XRSocketInteractor socket;
    private TextMeshPro statusLabel;
    private bool grilling;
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
        if (grillGlow != null) grillGlow.enabled = false;
        BuildLabel();
        SetLabel("BURGER GRILL\nPlace Raw Patty");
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

        if (grilling || Time.time < nextCheckTime) return;
        nextCheckTime = Time.time + 0.25f;

        UnifiedDishItemPro[] items = FindObjectsByType<UnifiedDishItemPro>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < items.Length; i++)
        {
            UnifiedDishItemPro item = items[i];
            if (item == null || item.consumed || item.IsHeld) continue;
            if (item.kind != DishItemKind.BurgerRawPatty) continue;

            if (Vector3.Distance(item.transform.position, transform.position) <= proximityRadius)
            {
                StartCoroutine(GrillRoutine(item));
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
        if (t == null || grilling) yield break;

        UnifiedDishItemPro item = t.GetComponent<UnifiedDishItemPro>();
        if (item != null && !item.consumed && item.kind == DishItemKind.BurgerRawPatty)
        {
            StartCoroutine(GrillRoutine(item));
        }
    }

    private IEnumerator GrillRoutine(UnifiedDishItemPro patty)
    {
        grilling = true;
        if (patty.Grab != null) patty.Grab.enabled = false;
        if (patty.Body != null)
        {
            patty.Body.isKinematic = true;
            patty.Body.useGravity = false;
            patty.Body.linearVelocity = Vector3.zero;
            patty.Body.angularVelocity = Vector3.zero;
        }
        patty.transform.SetPositionAndRotation(transform.position + Vector3.up * 0.05f, Quaternion.identity);

        Renderer rend = patty.GetComponentInChildren<Renderer>();
        Color rawColor = new Color(0.84f, 0.34f, 0.34f, 1f);
        Color cookedColor = new Color(0.32f, 0.16f, 0.08f, 1f);
        Material mat = rend != null ? new Material(rend.sharedMaterial) : null;
        if (rend != null && mat != null) rend.sharedMaterial = mat;

        AudioPro.Play(AudioPro.Sfx.Place);
        UnifiedVRHapticsPro.PulseCookStep();
        if (grillGlow != null) grillGlow.enabled = true;

        float elapsed = 0f;
        while (elapsed < cookDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / cookDuration);
            if (mat != null)
            {
                Color c = Color.Lerp(rawColor, cookedColor, t);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
            }
            SetLabel($"GRILLING PATTY...\n{Mathf.CeilToInt(Mathf.Max(0f, cookDuration - elapsed))}s");
            yield return null;
        }

        if (grillGlow != null) grillGlow.enabled = false;

        if (patty != null)
        {
            patty.kind = DishItemKind.BurgerCookedPatty;
            patty.displayName = "Cooked Patty";
            patty.name = "CookedPatty_Ready";
            patty.SetHome(patty.transform.position, Quaternion.identity);
            if (patty.Body != null)
            {
                patty.Body.isKinematic = false;
                patty.Body.useGravity = true;
            }
            if (patty.Grab != null) patty.Grab.enabled = true;
        }

        AudioPro.Play(AudioPro.Sfx.Notify);
        UnifiedVRHapticsPro.PulseCookStep();
        SetLabel("PATTY COOKED!\nStack on Burger Plate");
        GameManagerPro.Instance?.Notify("Patty seared! Place it onto the Burger Plate.");
        grilling = false;
    }

    private void SetLabel(string txt)
    {
        if (statusLabel != null) statusLabel.text = txt;
    }

    private void BuildLabel()
    {
        GameObject go = new GameObject("BurgerGrillLabel");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0.36f, 0f);
        statusLabel = go.AddComponent<TextMeshPro>();
        statusLabel.fontSize = 1.65f;
        statusLabel.alignment = TextAlignmentOptions.Center;
        statusLabel.color = new Color(1f, 0.58f, 0.25f, 1f);
        statusLabel.outlineWidth = 0.2f;
        statusLabel.outlineColor = Color.black;
    }
}
