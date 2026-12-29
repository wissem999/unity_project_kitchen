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
/// Unified Pizza Oven (Level 3 - Israa) mounted on the shared restaurant Prep Table.
/// Features a real XRSocketInteractor + warm baking light + interactive BAKE button (or auto-bake on snap / key F).
/// Converts RawPizza -> golden BakedPizza ready to serve to the Customer Avatar!
/// </summary>
[RequireComponent(typeof(XRSocketInteractor))]
public class UnifiedPizzaOvenPro : MonoBehaviour
{
    public float bakeDuration = 4.0f;
    public float proximityRadius = 0.52f;
    public Light bakeLight;
    public Transform bakePoint;

    private XRSocketInteractor socket;
    private TextMeshPro statusLabel;
    private bool baking;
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
        if (bakeLight != null) bakeLight.enabled = false;

        Transform btnTf = transform.Find("Oven_BakeButton");
        if (btnTf != null && btnTf.TryGetComponent(out XRSimpleInteractable btnInteract))
        {
            btnInteract.selectEntered.AddListener((SelectEnterEventArgs _) =>
            {
                UnifiedVRHapticsPro.PulseMenuClick();
                RequestBakeNearby();
            });
        }

        BuildLabel();
        SetLabel("PIZZA OVEN\nPlace Raw Pizza Here");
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

        if (baking) return;

        // Keyboard F fallback for XR Simulator convenience when a RawPizza is nearby
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
        {
            TryFindAndBakeNearbyPizza(1.2f);
        }
#endif

        if (Time.time < nextCheckTime) return;
        nextCheckTime = Time.time + 0.25f;
        TryFindAndBakeNearbyPizza(proximityRadius);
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
        if (t == null || baking) yield break;

        UnifiedDishItemPro item = t.GetComponent<UnifiedDishItemPro>();
        if (item != null && !item.consumed && item.kind == DishItemKind.RawPizza)
        {
            StartCoroutine(BakeRoutine(item));
        }
    }

    public void RequestBakeNearby()
    {
        if (!baking) TryFindAndBakeNearbyPizza(1.3f);
    }

    private void TryFindAndBakeNearbyPizza(float radius)
    {
        UnifiedDishItemPro[] items = FindObjectsByType<UnifiedDishItemPro>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < items.Length; i++)
        {
            UnifiedDishItemPro item = items[i];
            if (item == null || item.consumed || item.IsHeld) continue;
            if (item.kind != DishItemKind.RawPizza) continue;

            if (Vector3.Distance(item.transform.position, transform.position) <= radius)
            {
                StartCoroutine(BakeRoutine(item));
                return;
            }
        }
    }

    private IEnumerator BakeRoutine(UnifiedDishItemPro pizza)
    {
        baking = true;
        if (pizza.Grab != null) pizza.Grab.enabled = false;
        if (pizza.Body != null)
        {
            pizza.Body.isKinematic = true;
            pizza.Body.useGravity = false;
            pizza.Body.linearVelocity = Vector3.zero;
            pizza.Body.angularVelocity = Vector3.zero;
        }

        Vector3 targetPos = bakePoint != null ? bakePoint.position : transform.position + Vector3.up * 0.08f;
        pizza.transform.SetPositionAndRotation(targetPos, Quaternion.identity);

        AudioPro.Play(AudioPro.Sfx.Place);
        UnifiedVRHapticsPro.PulseCookStep();
        if (bakeLight != null) bakeLight.enabled = true;

        float remaining = bakeDuration;
        while (remaining > 0f)
        {
            remaining -= Time.deltaTime;
            SetLabel($"BAKING PIZZA...\n{Mathf.CeilToInt(Mathf.Max(0f, remaining))}s");
            GameManagerPro.Instance?.SetRecipeStatus($"Oven: Baking {Mathf.CeilToInt(Mathf.Max(0f, remaining))}s");
            if (bakeLight != null)
                bakeLight.intensity = 2.4f + Mathf.PerlinNoise(Time.time * 9f, 0f) * 1.4f;
            yield return null;
        }

        if (bakeLight != null) bakeLight.enabled = false;

        if (pizza != null)
        {
            pizza.kind = DishItemKind.BakedPizza;
            pizza.displayName = "Baked Pizza";
            pizza.name = "BakedPizza_Ready";
            ApplyBakedVisuals(pizza.transform);

            Vector3 serveReadyPos = targetPos + Vector3.up * 0.06f;
            pizza.transform.position = serveReadyPos;
            pizza.SetHome(serveReadyPos, Quaternion.identity);

            if (pizza.Body != null)
            {
                pizza.Body.isKinematic = false;
                pizza.Body.useGravity = true;
            }
            if (pizza.Grab != null) pizza.Grab.enabled = true;
        }

        AudioPro.Play(AudioPro.Sfx.Notify);
        UnifiedVRHapticsPro.PulseServeSuccess();
        SetLabel("PIZZA BAKED!\nGrab & Serve Customer");
        GameManagerPro.Instance?.SetRecipeStatus("Pizza READY! Serve to customer!");
        GameManagerPro.Instance?.Notify("Pizza is golden and ready! Carry it to the waiting customer!");
        baking = false;
    }

    private static void ApplyBakedVisuals(Transform pizzaRoot)
    {
        Material goldenCrust = UnifiedDispenserPro.CreateUrpMaterial(new Color(0.76f, 0.48f, 0.18f, 1f), 0.25f);
        Material meltedCheese = UnifiedDispenserPro.CreateUrpMaterial(new Color(0.98f, 0.78f, 0.22f, 1f), 0.55f);
        Material pepperoniMat = UnifiedDispenserPro.CreateUrpMaterial(new Color(0.68f, 0.12f, 0.08f, 1f), 0.45f);

        Transform dough = pizzaRoot.Find("Dough");
        if (dough != null && dough.TryGetComponent(out Renderer dr)) dr.sharedMaterial = goldenCrust;
        Transform cheese = pizzaRoot.Find("Cheese");
        if (cheese != null && cheese.TryGetComponent(out Renderer cr)) cr.sharedMaterial = meltedCheese;

        // Add golden-baked pepperoni slices on top so baked vs raw is unmistakably clear!
        Vector2[] offsets =
        {
            new Vector2(0.06f, 0.05f), new Vector2(-0.06f, 0.05f),
            new Vector2(0.06f, -0.05f), new Vector2(-0.06f, -0.05f),
            new Vector2(0f, 0f)
        };
        for (int i = 0; i < offsets.Length; i++)
        {
            GameObject pep = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pep.name = "Pepperoni_" + i;
            pep.transform.SetParent(pizzaRoot, false);
            pep.transform.localPosition = new Vector3(offsets[i].x, 0.030f, offsets[i].y);
            pep.transform.localScale = new Vector3(0.045f, 0.004f, 0.045f);
            Collider c = pep.GetComponent<Collider>();
            if (c != null) Destroy(c);
            Renderer pr = pep.GetComponent<Renderer>();
            if (pr != null) pr.sharedMaterial = pepperoniMat;
        }
    }

    private void SetLabel(string txt)
    {
        if (statusLabel != null) statusLabel.text = txt;
    }

    private void BuildLabel()
    {
        GameObject go = new GameObject("PizzaOvenLabel");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0.52f, 0f);
        statusLabel = go.AddComponent<TextMeshPro>();
        statusLabel.fontSize = 1.8f;
        statusLabel.alignment = TextAlignmentOptions.Center;
        statusLabel.color = new Color(1f, 0.65f, 0.25f, 1f);
        statusLabel.outlineWidth = 0.2f;
        statusLabel.outlineColor = Color.black;
    }
}
