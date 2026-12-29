using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Unified Burger Assembly Plate (Level 4 - Sara) mounted on the shared restaurant Prep Table.
/// Uses an official XRSocketInteractor (+ proximity fallback) to assemble:
///   1. Bottom Bun -> 2. Cooked Patty -> 3. Cheese -> 4. Sliced Tomato -> 5. Top Bun -> CompletedBurger!
/// </summary>
[RequireComponent(typeof(XRSocketInteractor))]
public class UnifiedBurgerPlatePro : MonoBehaviour
{
    public float proximityRadius = 0.38f;

    private static readonly DishItemKind[] RecipeOrder =
    {
        DishItemKind.BurgerBottomBun,
        DishItemKind.BurgerCookedPatty,
        DishItemKind.BurgerCheese,
        DishItemKind.BurgerTomatoSliced,
        DishItemKind.BurgerTopBun
    };

    private static readonly string[] StepNames =
    {
        "Bottom Bun",
        "Cooked Patty",
        "Cheese",
        "Sliced Tomato",
        "Top Bun"
    };

    private XRSocketInteractor socket;
    private TextMeshPro statusLabel;
    private int step;
    private readonly List<GameObject> visualLayers = new List<GameObject>();
    private GameObject activeBurger;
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
        UpdateStatus();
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

        if (step >= RecipeOrder.Length)
        {
            if (activeBurger == null || Vector3.Distance(activeBurger.transform.position, transform.position) > 0.45f)
            {
                activeBurger = null;
                step = 0;
                UpdateStatus();
            }
            return;
        }

        if (Time.time < nextCheckTime) return;
        nextCheckTime = Time.time + 0.2f;

        UnifiedDishItemPro[] items = FindObjectsByType<UnifiedDishItemPro>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < items.Length; i++)
        {
            UnifiedDishItemPro item = items[i];
            if (item == null || item.consumed || item.IsHeld) continue;
            if (!IsBurgerIngredient(item.kind)) continue;

            Vector3 d = item.transform.position - transform.position;
            float horiz = new Vector2(d.x, d.z).magnitude;
            if (horiz <= proximityRadius && d.y > -0.15f && d.y < 0.45f)
            {
                TryAcceptIngredient(item);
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
        if (item != null && !item.consumed && IsBurgerIngredient(item.kind))
        {
            TryAcceptIngredient(item);
        }
    }

    private static bool IsBurgerIngredient(DishItemKind kind)
    {
        return kind == DishItemKind.BurgerBottomBun
            || kind == DishItemKind.BurgerRawPatty
            || kind == DishItemKind.BurgerCookedPatty
            || kind == DishItemKind.BurgerCheese
            || kind == DishItemKind.BurgerTomatoWhole
            || kind == DishItemKind.BurgerTomatoSliced
            || kind == DishItemKind.BurgerTopBun;
    }

    private void TryAcceptIngredient(UnifiedDishItemPro item)
    {
        if (step >= RecipeOrder.Length || item == null || item.consumed) return;

        if (item.kind == DishItemKind.BurgerRawPatty)
        {
            UnifiedVRHapticsPro.PulseError();
            GameManagerPro.Instance?.Notify("Patty is raw! Grill it on the Burger Grill first.");
            item.ResetToHome();
            return;
        }
        if (item.kind == DishItemKind.BurgerTomatoWhole)
        {
            UnifiedVRHapticsPro.PulseError();
            GameManagerPro.Instance?.Notify("Slice the tomato on the Cutting Board first!");
            item.ResetToHome();
            return;
        }

        if (item.kind != RecipeOrder[step])
        {
            UnifiedVRHapticsPro.PulseError();
            GameManagerPro.Instance?.Notify("Wrong layer! Next ingredient: " + StepNames[step]);
            item.ResetToHome();
            return;
        }

        item.MarkConsumed();
        Destroy(item.gameObject);

        AddVisualLayer(step);
        step++;

        AudioPro.Play(AudioPro.Sfx.Place);
        UnifiedVRHapticsPro.PulseSocketSnap();

        if (step >= RecipeOrder.Length)
        {
            SpawnCompletedBurger();
        }
        UpdateStatus();
    }

    private void AddVisualLayer(int idx)
    {
        GameObject part = CreateBurgerLayer(transform, idx, 0.03f);
        visualLayers.Add(part);
    }

    private void SpawnCompletedBurger()
    {
        for (int i = 0; i < visualLayers.Count; i++)
            if (visualLayers[i] != null) Destroy(visualLayers[i]);
        visualLayers.Clear();

        GameObject burger = new GameObject("CompletedBurger_Ready");
        burger.transform.position = transform.position + Vector3.up * 0.08f;

        BoxCollider box = burger.AddComponent<BoxCollider>();
        box.size = new Vector3(0.24f, 0.16f, 0.24f);
        box.center = new Vector3(0f, 0.06f, 0f);

        for (int i = 0; i < RecipeOrder.Length; i++)
        {
            CreateBurgerLayer(burger.transform, i, 0f);
        }

        Rigidbody rb = burger.AddComponent<Rigidbody>();
        rb.mass = 0.35f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        XRGrabInteractable grab = burger.AddComponent<XRGrabInteractable>();
        grab.useDynamicAttach = true;
        grab.throwOnDetach = true;

        UnifiedDishItemPro item = burger.AddComponent<UnifiedDishItemPro>();
        item.kind = DishItemKind.CompletedBurger;
        item.displayName = "Cheeseburger";
        item.SetHome(burger.transform.position, Quaternion.identity);

        activeBurger = burger;
        AudioPro.Play(AudioPro.Sfx.Notify);
        UnifiedVRHapticsPro.PulseServeSuccess();
        GameManagerPro.Instance?.Notify("Cheeseburger complete! Carry it to the waiting customer!");
    }

    private static GameObject CreateBurgerLayer(Transform parent, int idx, float yBase)
    {
        PrimitiveType prim = idx == 2 ? PrimitiveType.Cube : PrimitiveType.Cylinder;
        GameObject go = GameObject.CreatePrimitive(prim);
        go.transform.SetParent(parent, false);
        Collider c = go.GetComponent<Collider>();
        if (c != null) Destroy(c);

        Color col;
        Vector3 scale;
        float yOffset;
        switch (idx)
        {
            case 0: // Bottom bun
                go.name = "BottomBun";
                col = new Color(0.86f, 0.63f, 0.32f, 1f);
                scale = new Vector3(0.22f, 0.020f, 0.22f);
                yOffset = 0.015f;
                break;
            case 1: // Cooked patty
                go.name = "CookedPatty";
                col = new Color(0.32f, 0.16f, 0.08f, 1f);
                scale = new Vector3(0.21f, 0.018f, 0.21f);
                yOffset = 0.048f;
                break;
            case 2: // Cheese slice
                go.name = "CheeseSlice";
                col = new Color(1.0f, 0.80f, 0.14f, 1f);
                scale = new Vector3(0.21f, 0.008f, 0.21f);
                yOffset = 0.070f;
                break;
            case 3: // Sliced tomato
                go.name = "SlicedTomato";
                col = new Color(0.92f, 0.18f, 0.15f, 1f);
                scale = new Vector3(0.18f, 0.010f, 0.18f);
                yOffset = 0.084f;
                break;
            default: // Top bun
                go.name = "TopBun";
                col = new Color(0.84f, 0.56f, 0.24f, 1f);
                scale = new Vector3(0.22f, 0.024f, 0.22f);
                yOffset = 0.112f;
                break;
        }

        go.transform.localPosition = new Vector3(0f, yBase + yOffset, 0f);
        go.transform.localScale = scale;
        Renderer r = go.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = UnifiedDispenserPro.CreateUrpMaterial(col, 0.3f);
        return go;
    }

    private void UpdateStatus()
    {
        string txt = step < RecipeOrder.Length
            ? $"BURGER PLATE ({step}/{RecipeOrder.Length})\nNext: {StepNames[step]}"
            : "BURGER READY!\nGrab & Serve Customer";
        if (statusLabel != null) statusLabel.text = txt;
        GameManagerPro.Instance?.SetRecipeStatus(txt.Replace("\n", " — "));
    }

    private void BuildLabel()
    {
        GameObject go = new GameObject("BurgerPlateLabel");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0.38f, 0f);
        statusLabel = go.AddComponent<TextMeshPro>();
        statusLabel.fontSize = 1.65f;
        statusLabel.alignment = TextAlignmentOptions.Center;
        statusLabel.color = new Color(0.60f, 0.88f, 1f, 1f);
        statusLabel.outlineWidth = 0.2f;
        statusLabel.outlineColor = Color.black;
    }
}
