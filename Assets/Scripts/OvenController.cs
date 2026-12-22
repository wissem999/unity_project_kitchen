using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Zone du four (BoxCollider "Is Trigger") :
//  - PHYSIQUE : OnTriggerEnter / OnTriggerExit detectent que le joueur est a portee
//               (+ test de la position de la tete, pour le XR Origin)
//  - ENTREES  : ouvrir la porte (clic / main VR) puis cuire (touche F / bouton VR)
//  - ENCHAINEMENT : recette assemblee -> four ouvert -> cuisson -> MarkBaked() -> OnPizzaReady
public class OvenController : MonoBehaviour
{
    public OvenDoor door;
    public Light bakeLight;
    public Text hintText;
    public float bakeTime = 5f;
    public KeyCode bakeKey = KeyCode.F;

    private RecipeManager recipe;
    private Collider zone;
    private bool inTrigger;
    private bool baking;
    private float remaining;

    private bool PlayerInRange
    {
        get
        {
            if (inTrigger) return true;
            // En VR : on teste aussi la position de la tete (Camera.main) dans la zone, en X/Z
            Camera cam = Camera.main;
            if (cam == null || zone == null) return false;
            Vector3 h = cam.transform.position;
            Bounds b = zone.bounds;
            return h.x > b.min.x && h.x < b.max.x && h.z > b.min.z && h.z < b.max.z;
        }
    }

    void Start()
    {
        recipe = FindAnyObjectByType<RecipeManager>();
        zone = GetComponent<Collider>();
        if (bakeLight != null) bakeLight.enabled = false;
        UpdateHint();
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerMarker>() != null) inTrigger = true;
    }

    void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<PlayerMarker>() != null) inTrigger = false;
    }

    void Update()
    {
        if (GameSession.IsPaused) return;

        if (Inp.GetKeyDown(bakeKey)) RequestBake();
        UpdateHint();
    }

    private bool CanBake()
    {
        return !baking && recipe != null && recipe.IsAssembled && PlayerInRange
               && door != null && door.IsOpen;
    }

    // Appelee par la touche F (bureau) ou par le bouton "CUIRE" (VR)
    public void RequestBake()
    {
        if (CanBake()) StartCoroutine(BakeRoutine());
    }

    private IEnumerator BakeRoutine()
    {
        baking = true;
        door.SetOpen(false);
        if (bakeLight != null) bakeLight.enabled = true;

        remaining = bakeTime;
        while (remaining > 0f)
        {
            remaining -= Time.deltaTime;
            if (bakeLight != null)
                bakeLight.intensity = 2f + Mathf.PerlinNoise(Time.time * 8f, 0f) * 1.5f;
            yield return null;
        }

        if (bakeLight != null) bakeLight.enabled = false;
        door.SetOpen(true);
        baking = false;

        if (recipe != null) recipe.MarkBaked();
    }

    private void UpdateHint()
    {
        if (hintText == null) return;

        string msg = "";
        if (baking)
        {
            msg = "Cuisson... " + Mathf.CeilToInt(Mathf.Max(remaining, 0f)) + " s";
        }
        else if (recipe != null && recipe.IsAssembled)
        {
            if (!PlayerInRange) msg = "Approchez-vous du four";
            else if (door == null || !door.IsOpen) msg = "Ouvrez la porte du four";
            else msg = "Appuyez sur le bouton CUIRE (ou F)";
        }

        if (hintText.text != msg) hintText.text = msg;
    }
}
