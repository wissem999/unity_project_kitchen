using UnityEngine;

public enum ChickenStagePro
{
    Raw,
    Floured,
    Mixture,
    Coated,
    Frying,
    Cooked,
    InBucket
}

[DisallowMultipleComponent]
public class ChickenPro : MonoBehaviour
{
    [Header("Stage Materials")]
    public Material rawMat;
    public Material flouredMat;
    public Material mixtureMat;
    public Material coatedMat;
    public Material friedMat;

    public ChickenStagePro Stage { get; private set; } = ChickenStagePro.Raw;
    public bool IsDirty { get; private set; }

    Renderer[] renderers;
    MaterialPropertyBlock mpb;
    Color coatedColor = new Color(0.93f, 0.80f, 0.58f);
    Color friedColor = new Color(0.72f, 0.38f, 0.08f);
    Color dirtyColor = new Color(0.14f, 0.12f, 0.08f);
    bool held;

    Transform homeParent;
    Vector3 homeLocalPosition;
    Quaternion homeLocalRotation;
    Vector3 homeLocalScale;
    Vector3 homeWorldPosition;
    Quaternion homeWorldRotation;
    bool homeCaptured;

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        mpb = new MaterialPropertyBlock();
        ApplyStage();
    }

    // Captured on Start (not Awake): when a prefab is instantiated its parent and
    // local position are not set yet, which used to make trashed chickens respawn
    // at the wrong spot.
    void Start()
    {
        if (!homeCaptured) CaptureHomeHere();
    }

    public void CaptureHomeHere()
    {
        CaptureHome();
    }

    void CaptureHome()
    {
        homeParent = transform.parent;
        homeLocalPosition = transform.localPosition;
        homeLocalRotation = transform.localRotation;
        homeLocalScale = transform.localScale;
        homeWorldPosition = transform.position;
        homeWorldRotation = transform.rotation;
        homeCaptured = true;
    }

    void Update()
    {
        if (IsDirty || held) return;
        if (Stage == ChickenStagePro.InBucket) return;
        if (transform.position.y <= 0.2f) SetDirty();
    }

    public void SetDirty()
    {
        if (IsDirty) return;
        IsDirty = true;
        ApplyDirtyVisual();
        GameManagerPro.Instance?.Notify("That chicken touched the floor! Throw it in the trash.");
        AudioPro.Play(AudioPro.Sfx.Place);
    }

    public void SetStage(ChickenStagePro stage)
    {
        if (IsDirty) return;
        Stage = stage;
        ApplyStage();
    }

    public bool Is(ChickenStagePro stage) => Stage == stage;

    public void SetFryProgress(float t)
    {
        t = Mathf.Clamp01(t);
        if (renderers == null) renderers = GetComponentsInChildren<Renderer>(true);
        Color c = Color.Lerp(coatedColor, friedColor, t);
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", c);
            mpb.SetColor("_Color", c);
            r.SetPropertyBlock(mpb);
        }
    }

    void ApplyStage()
    {
        if (IsDirty) { ApplyDirtyVisual(); return; }

        Material mat = Stage switch
        {
            ChickenStagePro.Raw => rawMat,
            ChickenStagePro.Floured => flouredMat,
            ChickenStagePro.Mixture => mixtureMat,
            ChickenStagePro.Coated => coatedMat,
            ChickenStagePro.Frying => coatedMat,
            ChickenStagePro.Cooked => friedMat,
            ChickenStagePro.InBucket => friedMat,
            _ => rawMat
        };

        if (mat == null) return;
        if (renderers == null || renderers.Length == 0)
            renderers = GetComponentsInChildren<Renderer>(true);

        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            r.sharedMaterial = mat;
            r.SetPropertyBlock(null);
        }
    }

    public void SetCollidersEnabled(bool enabled)
    {
        foreach (Collider c in GetComponentsInChildren<Collider>(true))
            c.enabled = enabled;
    }

    void ApplyDirtyVisual()
    {
        if (renderers == null || renderers.Length == 0)
            renderers = GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", dirtyColor);
            mpb.SetColor("_Color", dirtyColor);
            r.SetPropertyBlock(mpb);
        }
    }

    public void SetHeld(bool held)
    {
        this.held = held;
        SetCollidersEnabled(!held);
    }

    public void RespawnRawAtHome()
    {
        if (!homeCaptured) CaptureHome();

        held = false;
        transform.SetParent(null, true);
        IsDirty = false;
        Stage = ChickenStagePro.Raw;

        if (homeParent != null)
        {
            transform.SetParent(homeParent, false);
            transform.localPosition = homeLocalPosition;
            transform.localRotation = homeLocalRotation;
            transform.localScale = homeLocalScale;
        }
        else
        {
            transform.SetParent(null, false);
            transform.position = homeWorldPosition;
            transform.rotation = homeWorldRotation;
            transform.localScale = homeLocalScale;
        }

        SetCollidersEnabled(true);
        renderers = GetComponentsInChildren<Renderer>(true);
        ApplyStage();
        gameObject.SetActive(true);
    }

    public void SetParentAndLocal(Transform parent, Vector3 localPosition)
    {
        transform.SetParent(parent, false);
        transform.localPosition = localPosition;
        transform.localRotation = Quaternion.identity;
    }
}
