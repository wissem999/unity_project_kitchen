using UnityEngine;

// Fait apparaitre pate / sauce / fromage.
//  - Mode bureau : touches 1 / 2 / 3
//  - Mode VR     : les bacs (XRPressable) appellent SpawnAt()
// Les ingredients sont construits par code (primitives) : aucun prefab a importer.
public class IngredientSpawner : MonoBehaviour
{
    public static bool XRMode { get; private set; }

    public bool xrMode;               // coche par l'installateur XR
    public Transform spawnPoint;
    public Material doughMat, sauceMat, cheeseMat;

    void Awake() { XRMode = xrMode; }

    void Update()
    {
        if (GameSession.IsPaused) return;
        if (Inp.GetKeyDown(KeyCode.Alpha1)) Spawn(IngredientType.Dough);
        if (Inp.GetKeyDown(KeyCode.Alpha2)) Spawn(IngredientType.Sauce);
        if (Inp.GetKeyDown(KeyCode.Alpha3)) Spawn(IngredientType.Cheese);
    }

    public void Spawn(IngredientType type)
    {
        Vector3 jitter = new Vector3(Random.Range(-0.15f, 0.15f), 0f, Random.Range(-0.15f, 0.15f));
        Vector3 basePos = spawnPoint != null ? spawnPoint.position : transform.position;
        SpawnAt(type, basePos + jitter);
    }

    public void SpawnAt(IngredientType type, Vector3 position)
    {
        Vector3 size; Material mat; string n;
        switch (type)
        {
            case IngredientType.Dough:  size = new Vector3(0.5f, 0.025f, 0.5f);  mat = doughMat;  n = "Pate"; break;
            case IngredientType.Sauce:  size = new Vector3(0.42f, 0.008f, 0.42f); mat = sauceMat;  n = "Sauce"; break;
            default:                    size = new Vector3(0.44f, 0.012f, 0.44f); mat = cheeseMat; n = "Fromage"; break;
        }

        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = n;
        Destroy(go.GetComponent<Collider>());
        go.transform.localScale = size;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;

        BoxCollider box = go.AddComponent<BoxCollider>();
        box.size = new Vector3(1f, 2f, 1f);

        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.mass = 0.3f;

        Ingredient ing = go.AddComponent<Ingredient>();
        ing.type = type;

        go.transform.position = position;

        Ingredient.NotifyCreated(ing);   // en VR, XRBridge ajoute le XR Grab Interactable
    }
}
