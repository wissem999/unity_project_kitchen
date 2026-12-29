using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Auto-refilling XR-grabbable ingredient dispenser placed on the shared restaurant Prep Table.
/// Guarantees the player can never run out of ingredients or get soft-locked (AA5.C4).
/// </summary>
public class UnifiedDispenserPro : MonoBehaviour
{
    public DishItemKind itemKind = DishItemKind.PizzaDough;
    public string itemDisplayName = "Dough";
    public Color itemColor = new Color(0.95f, 0.87f, 0.68f, 1f);
    public Vector3 itemScale = new Vector3(0.24f, 0.03f, 0.24f);
    public PrimitiveType itemPrimitive = PrimitiveType.Cylinder;
    public Material overrideMaterial;
    public float respawnDistance = 0.35f;
    public float spawnHeightOffset = 0.10f;

    private UnifiedDishItemPro currentItem;
    private float nextCheckTime;
    private TextMeshPro labelTmp;

    private void Start()
    {
        BuildFloatingLabel();
        SpawnFreshItem();
    }

    private void Update()
    {
        if (labelTmp != null && Camera.main != null)
        {
            Vector3 dir = labelTmp.transform.position - Camera.main.transform.position;
            if (dir.sqrMagnitude > 0.001f)
                labelTmp.transform.rotation = Quaternion.LookRotation(dir);
        }

        if (Time.time < nextCheckTime) return;
        nextCheckTime = Time.time + 0.45f;

        if (NeedsRespawn())
        {
            SpawnFreshItem();
        }
    }

    private bool NeedsRespawn()
    {
        if (currentItem == null || currentItem.consumed || !currentItem.gameObject.activeInHierarchy)
            return true;
        if (currentItem.IsHeld)
            return false;

        Vector3 spawnPos = transform.position + Vector3.up * spawnHeightOffset;
        return Vector3.Distance(currentItem.transform.position, spawnPos) > respawnDistance;
    }

    public UnifiedDishItemPro SpawnFreshItem()
    {
        Vector3 spawnPos = transform.position + Vector3.up * spawnHeightOffset;
        GameObject go = GameObject.CreatePrimitive(itemPrimitive);
        go.name = itemDisplayName.Replace(" ", "") + "_Item";
        go.transform.position = spawnPos;
        go.transform.localScale = itemScale;

        Renderer rend = go.GetComponent<Renderer>();
        if (rend != null)
        {
            if (overrideMaterial != null)
            {
                rend.sharedMaterial = overrideMaterial;
            }
            else
            {
                rend.sharedMaterial = CreateUrpMaterial(itemColor, 0.35f);
            }
        }

        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.mass = 0.22f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        XRGrabInteractable grab = go.AddComponent<XRGrabInteractable>();
        grab.useDynamicAttach = true;
        grab.throwOnDetach = true;

        UnifiedDishItemPro item = go.AddComponent<UnifiedDishItemPro>();
        item.kind = itemKind;
        item.displayName = itemDisplayName;
        item.SetHome(spawnPos, Quaternion.identity);

        currentItem = item;
        return item;
    }

    private void BuildFloatingLabel()
    {
        Transform existing = transform.Find("DispenserLabel");
        if (existing != null)
        {
            labelTmp = existing.GetComponent<TextMeshPro>();
            return;
        }

        GameObject labelGo = new GameObject("DispenserLabel");
        labelGo.transform.SetParent(transform, false);
        labelGo.transform.localPosition = new Vector3(0f, 0.28f, 0f);
        labelTmp = labelGo.AddComponent<TextMeshPro>();
        labelTmp.text = itemDisplayName.ToUpperInvariant();
        labelTmp.fontSize = 1.6f;
        labelTmp.alignment = TextAlignmentOptions.Center;
        labelTmp.color = Color.white;
        labelTmp.outlineWidth = 0.2f;
        labelTmp.outlineColor = Color.black;
    }

    public static Material CreateUrpMaterial(Color color, float smoothness = 0.3f)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(sh);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        return mat;
    }
}
