using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Unified Pizza Assembly Plate (Level 3 - Israa) mounted on the shared restaurant Prep Table.
/// Uses an official XRSocketInteractor (+ proximity fallback) to assemble:
///   Step 1: PizzaDough -> Step 2: PizzaSauce -> Step 3: PizzaCheese -> spawns grabbable RawPizza!
/// </summary>
[RequireComponent(typeof(XRSocketInteractor))]
public class UnifiedPizzaStationPro : MonoBehaviour
{
    public Material doughMaterial;
    public Material sauceMaterial;
    public Material cheeseMaterial;
    public float proximityRadius = 0.36f;

    private XRSocketInteractor socket;
    private TextMeshPro statusLabel;
    private int step; // 0 = need dough, 1 = need sauce, 2 = need cheese, 3 = raw pizza waiting
    private readonly List<GameObject> visualLayers = new List<GameObject>();
    private GameObject activeRawPizza;
    private float nextProximityCheck;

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

        // If the completed RawPizza was picked up and moved away, reset plate for next pizza
        if (step == 3)
        {
            if (activeRawPizza == null || Vector3.Distance(activeRawPizza.transform.position, transform.position) > 0.45f)
            {
                activeRawPizza = null;
                step = 0;
                UpdateStatus();
            }
            return;
        }

        if (Time.time < nextProximityCheck) return;
        nextProximityCheck = Time.time + 0.2f;

        UnifiedDishItemPro[] items = FindObjectsByType<UnifiedDishItemPro>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < items.Length; i++)
        {
            UnifiedDishItemPro item = items[i];
            if (item == null || item.consumed || item.IsHeld) continue;
            if (!IsPizzaTopping(item.kind)) continue;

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
        if (item != null && !item.consumed && IsPizzaTopping(item.kind))
        {
            TryAcceptIngredient(item);
        }
    }

    private static bool IsPizzaTopping(DishItemKind kind)
    {
        return kind == DishItemKind.PizzaDough || kind == DishItemKind.PizzaSauce || kind == DishItemKind.PizzaCheese;
    }

    private void TryAcceptIngredient(UnifiedDishItemPro item)
    {
        if (step >= 3 || item == null || item.consumed) return;

        DishItemKind expected = step == 0 ? DishItemKind.PizzaDough
            : (step == 1 ? DishItemKind.PizzaSauce : DishItemKind.PizzaCheese);

        if (item.kind != expected)
        {
            UnifiedVRHapticsPro.PulseError();
            string needed = step == 0 ? "Dough" : (step == 1 ? "Tomato Sauce" : "Cheese");
            GameManagerPro.Instance?.Notify("Wrong order! Add " + needed + " next.");
            item.ResetToHome();
            return;
        }

        item.MarkConsumed();
        Destroy(item.gameObject);

        AddVisualLayer(step);
        step++;

        AudioPro.Play(AudioPro.Sfx.Place);
        UnifiedVRHapticsPro.PulseSocketSnap();

        if (step == 3)
        {
            SpawnGrabbableRawPizza();
        }
        UpdateStatus();
    }

    private void AddVisualLayer(int layerIndex)
    {
        GameObject layer = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        layer.transform.SetParent(transform, false);
        Collider col = layer.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer r = layer.GetComponent<Renderer>();
        if (layerIndex == 0)
        {
            layer.name = "DoughLayer";
            layer.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            layer.transform.localScale = new Vector3(0.32f, 0.015f, 0.32f);
            r.sharedMaterial = doughMaterial != null ? doughMaterial : UnifiedDispenserPro.CreateUrpMaterial(new Color(0.95f, 0.86f, 0.65f, 1f));
        }
        else if (layerIndex == 1)
        {
            layer.name = "SauceLayer";
            layer.transform.localPosition = new Vector3(0f, 0.048f, 0f);
            layer.transform.localScale = new Vector3(0.27f, 0.008f, 0.27f);
            r.sharedMaterial = sauceMaterial != null ? sauceMaterial : UnifiedDispenserPro.CreateUrpMaterial(new Color(0.82f, 0.14f, 0.10f, 1f), 0.5f);
        }
        else
        {
            layer.name = "CheeseLayer";
            layer.transform.localPosition = new Vector3(0f, 0.060f, 0f);
            layer.transform.localScale = new Vector3(0.25f, 0.007f, 0.25f);
            r.sharedMaterial = cheeseMaterial != null ? cheeseMaterial : UnifiedDispenserPro.CreateUrpMaterial(new Color(1.0f, 0.92f, 0.45f, 1f), 0.35f);
        }
        visualLayers.Add(layer);
    }

    private void SpawnGrabbableRawPizza()
    {
        for (int i = 0; i < visualLayers.Count; i++)
            if (visualLayers[i] != null) Destroy(visualLayers[i]);
        visualLayers.Clear();

        GameObject pizza = new GameObject("RawPizza_Assembled");
        pizza.transform.position = transform.position + Vector3.up * 0.07f;

        BoxCollider box = pizza.AddComponent<BoxCollider>();
        box.size = new Vector3(0.34f, 0.05f, 0.34f);

        // Dough base
        CreateChildDisc(pizza.transform, "Dough", new Vector3(0f, 0f, 0f), new Vector3(0.33f, 0.014f, 0.33f),
            doughMaterial != null ? doughMaterial : UnifiedDispenserPro.CreateUrpMaterial(new Color(0.95f, 0.86f, 0.65f, 1f)));
        // Tomato sauce
        CreateChildDisc(pizza.transform, "Sauce", new Vector3(0f, 0.016f, 0f), new Vector3(0.28f, 0.006f, 0.28f),
            sauceMaterial != null ? sauceMaterial : UnifiedDispenserPro.CreateUrpMaterial(new Color(0.82f, 0.14f, 0.10f, 1f), 0.5f));
        // Cheese
        CreateChildDisc(pizza.transform, "Cheese", new Vector3(0f, 0.023f, 0f), new Vector3(0.26f, 0.005f, 0.26f),
            cheeseMaterial != null ? cheeseMaterial : UnifiedDispenserPro.CreateUrpMaterial(new Color(1.0f, 0.92f, 0.45f, 1f), 0.35f));

        Rigidbody rb = pizza.AddComponent<Rigidbody>();
        rb.mass = 0.35f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        XRGrabInteractable grab = pizza.AddComponent<XRGrabInteractable>();
        grab.useDynamicAttach = true;
        grab.throwOnDetach = true;

        UnifiedDishItemPro item = pizza.AddComponent<UnifiedDishItemPro>();
        item.kind = DishItemKind.RawPizza;
        item.displayName = "Raw Pizza";
        item.SetHome(pizza.transform.position, Quaternion.identity);

        activeRawPizza = pizza;
        GameManagerPro.Instance?.Notify("Pizza assembled! Put it in the Pizza Oven to bake!");
    }

    private static void CreateChildDisc(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
    {
        GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = name;
        disc.transform.SetParent(parent, false);
        disc.transform.localPosition = localPos;
        disc.transform.localScale = scale;
        Collider c = disc.GetComponent<Collider>();
        if (c != null) Destroy(c);
        Renderer r = disc.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = mat;
    }

    private void UpdateStatus()
    {
        string text;
        switch (step)
        {
            case 0: text = "PIZZA PLATE\n1. Add Dough"; break;
            case 1: text = "PIZZA PLATE\n2. Add Tomato Sauce"; break;
            case 2: text = "PIZZA PLATE\n3. Add Cheese"; break;
            default: text = "RAW PIZZA READY!\nGrab & Bake in Oven"; break;
        }
        if (statusLabel != null) statusLabel.text = text;
        GameManagerPro.Instance?.SetRecipeStatus(text.Replace("\n", " — "));
    }

    private void BuildLabel()
    {
        GameObject go = new GameObject("PizzaPlateLabel");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0.36f, 0f);
        statusLabel = go.AddComponent<TextMeshPro>();
        statusLabel.fontSize = 1.7f;
        statusLabel.alignment = TextAlignmentOptions.Center;
        statusLabel.color = new Color(1f, 0.94f, 0.55f, 1f);
        statusLabel.outlineWidth = 0.2f;
        statusLabel.outlineColor = Color.black;
    }
}
