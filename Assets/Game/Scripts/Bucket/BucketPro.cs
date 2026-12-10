using UnityEngine;

public class BucketPro : MonoBehaviour
{
    public int Count { get; private set; }
    public int capacity = 4;
    public bool IsReady => Count >= capacity;

    [Header("Visuals")]
    public Transform[] slotPoints = new Transform[4];
    public GameObject emptyBucket;
    public GameObject fullBucket;

    void Awake()
    {
        SetupVisuals();
    }

    void SetupVisuals()
    {
        Transform body = transform.Find("BucketBody");
        Transform rim = transform.Find("BucketRim");
        Transform bottom = transform.Find("BucketBottom");
        Transform label = transform.Find("BucketLabel");

        if (body != null)
        {
            body.localPosition = new Vector3(0f, 0.16f, 0f);
            body.localScale = new Vector3(0.78f, 0.16f, 0.78f);
        }
        if (rim != null)
        {
            rim.localPosition = new Vector3(0f, 0.32f, 0f);
            rim.localScale = new Vector3(0.84f, 0.028f, 0.84f);
        }
        if (bottom != null)
        {
            bottom.localPosition = new Vector3(0f, 0.02f, 0f);
            bottom.localScale = new Vector3(0.7f, 0.02f, 0.7f);
        }
        if (label != null)
            label.localPosition = new Vector3(0f, 0.17f, 0.41f);

        GameObject opening = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        opening.name = "BucketOpening";
        opening.transform.SetParent(transform, false);
        opening.transform.localPosition = new Vector3(0f, 0.321f, 0f);
        opening.transform.localScale = new Vector3(0.78f, 0.006f, 0.78f);

        Collider col = opening.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer openingRenderer = opening.GetComponent<Renderer>();
        if (openingRenderer != null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material dark = new Material(shader);
            Color inside = new Color(0.05f, 0.035f, 0.025f);
            dark.SetColor("_BaseColor", inside);
            if (dark.HasProperty("_Color")) dark.SetColor("_Color", inside);
            openingRenderer.sharedMaterial = dark;
        }

        BoxCollider box = GetComponent<BoxCollider>();
        if (box != null)
        {
            box.center = new Vector3(0f, 0.16f, 0f);
            box.size = new Vector3(0.86f, 0.36f, 0.86f);
        }

        if (slotPoints != null)
        {
            for (int i = 0; i < slotPoints.Length; i++)
            {
                if (slotPoints[i] == null) continue;
                float angle = (45f + i * 90f) * Mathf.Deg2Rad;
                slotPoints[i].localPosition = new Vector3(Mathf.Cos(angle) * 0.12f, 0.27f, Mathf.Sin(angle) * 0.12f);
            }
        }
    }

    public bool TryAddChicken(ChickenPro chicken, out string message)
    {
        message = "";
        if (chicken == null) return false;
        if (IsReady) { message = "The bucket is already full."; return false; }
        if (chicken.IsDirty)
        {
            message = "That chicken is dirty — throw it in the trash.";
            return false;
        }
        if (chicken.Stage != ChickenStagePro.Cooked)
        {
            message = "Only perfectly cooked chicken can go in the bucket.";
            return false;
        }

        int index = Count;
        Transform slot = (slotPoints != null && index < slotPoints.Length && slotPoints[index] != null)
            ? slotPoints[index] : transform;

        chicken.SetCollidersEnabled(false);
        chicken.SetParentAndLocal(slot, Vector3.zero);
        chicken.transform.localScale *= 0.58f;
        chicken.transform.localRotation = Quaternion.Euler(14f, 45f + index * 90f, 0f);
        chicken.SetStage(ChickenStagePro.InBucket);
        Count++;

        AudioPro.Play(AudioPro.Sfx.Bucket);
        message = IsReady
            ? "ORDER READY! Take the bucket to the customer."
            : "Chicken placed in bucket. " + Count + "/" + capacity;

        if (IsReady) GameManagerPro.Instance?.Notify("ORDER READY!");
        GameManagerPro.Instance?.Notify(message);
        return true;
    }

    public void ResetBucket()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child.GetComponent<ChickenPro>() != null)
                Destroy(child.gameObject);
        }

        foreach (Transform slot in slotPoints)
        {
            if (slot == null) continue;
            for (int i = slot.childCount - 1; i >= 0; i--)
            {
                Transform child = slot.GetChild(i);
                if (child.GetComponent<ChickenPro>() != null)
                    Destroy(child.gameObject);
            }
        }

        Count = 0;
        if (emptyBucket != null) emptyBucket.SetActive(true);
        if (fullBucket != null) fullBucket.SetActive(false);
    }

    public void OnOrderServed()
    {
        ResetBucket();
    }
}
