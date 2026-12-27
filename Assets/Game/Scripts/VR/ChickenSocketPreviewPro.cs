using UnityEngine;

[RequireComponent(typeof(CookingSocketPro))]
public class ChickenSocketPreviewPro : MonoBehaviour
{
    CookingStationPro station;
    ChickenGrabBridgePro current;
    GameObject ghost;
    Material okMat;
    Material noMat;

    void Awake()
    {
        station = GetComponent<CookingSocketPro>().station;
        if (station == null) station = GetComponentInParent<CookingStationPro>();
    }

    void OnTriggerStay(Collider other)
    {
        ChickenPro chicken = other.GetComponentInParent<ChickenPro>();
        if (chicken == null) { Hide(); return; }
        ChickenGrabBridgePro bridge = chicken.GetComponent<ChickenGrabBridgePro>();
        if (bridge == null || !bridge.IsHeld || bridge != current) Show(chicken, bridge);
        UpdateGhost(chicken, bridge);
    }

    void OnTriggerExit(Collider other)
    {
        ChickenPro chicken = other.GetComponentInParent<ChickenPro>();
        if (chicken != null && current != null && chicken.GetComponent<ChickenGrabBridgePro>() == current) Hide();
    }

    void Show(ChickenPro chicken, ChickenGrabBridgePro bridge)
    {
        Hide();
        current = bridge;
        if (ghost == null) ghost = BuildGhost(chicken.gameObject);
        if (ghost == null) return;
        ghost.SetActive(true);
    }

    void UpdateGhost(ChickenPro chicken, ChickenGrabBridgePro bridge)
    {
        if (ghost == null || !ghost.activeSelf || station == null || birdMissing(chicken, bridge)) { Hide(); return; }

        Transform slot = station.itemSlot != null ? station.itemSlot : station.transform;
        float y = station.kind == StationKindPro.Fryer ? 0.2f : 0.05f;
        ghost.transform.position = slot.TransformPoint(new Vector3(0f, y, 0f));
        ghost.transform.rotation = Quaternion.Euler(0f, chicken.transform.eulerAngles.y, 0f);

        bool ok = station.CanAccept(chicken, out _);
        Material mat = ok ? okMat : noMat;
        foreach (Renderer r in ghost.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mat;
    }

    bool birdMissing(ChickenPro chicken, ChickenGrabBridgePro bridge)
    {
        if (chicken == null || bridge == null || !bridge.IsHeld) return true;
        if (station == null) return true;
        return false;
    }

    void OnDisable() => Hide();

    void Hide()
    {
        current = null;
        if (ghost != null) ghost.SetActive(false);
    }

    GameObject BuildGhost(GameObject source)
    {
        GameObject copy = Instantiate(source, null);
        copy.name = "Socket Preview";
        foreach (MonoBehaviour mb in copy.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(mb);
        foreach (Collider c in copy.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (Rigidbody rb in copy.GetComponentsInChildren<Rigidbody>(true)) { rb.isKinematic = true; rb.useGravity = false; }

        okMat = MakeMat(new Color(0.3f, 1f, 0.4f, 0.55f));
        noMat = MakeMat(new Color(1f, 0.3f, 0.25f, 0.55f));
        foreach (Renderer r in copy.GetComponentsInChildren<Renderer>(true))
        {
            r.sharedMaterial = okMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
        return copy;
    }

    Material MakeMat(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        Material m = new Material(shader);
        m.SetColor("_BaseColor", color);
        m.color = color;
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3100;
        return m;
    }
}
