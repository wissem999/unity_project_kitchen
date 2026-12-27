using UnityEngine;

// Touche C : bascule entre la vue premiere personne et une vue de dessus.
// Coordination camera / personnage : en vue de dessus le corps du chef devient visible
// et le balancement de camera (ChefHeadBob) est coupe.
public class CameraSwitcher : MonoBehaviour
{
    public KeyCode toggleKey = KeyCode.C;
    public Vector3 topLocalPos = new Vector3(0f, 7f, -5f);
    public Vector3 topLocalEuler = new Vector3(55f, 0f, 0f);
    public float transitionSpeed = 5f;
    public Renderer[] chefRenderers;
    public ChefHeadBob headBob;

    public bool IsTopView { get; private set; }

    private Quaternion firstPersonRot;

    void Start()
    {
        firstPersonRot = transform.localRotation;
        if (headBob == null) headBob = GetComponent<ChefHeadBob>();
        if ((chefRenderers == null || chefRenderers.Length == 0) && transform.parent != null)
            chefRenderers = transform.parent.GetComponentsInChildren<Renderer>();
        SetChefVisible(false);
    }

    void Update()
    {
        if (GameSession.IsPaused) return;

        if (Inp.GetKeyDown(toggleKey))
        {
            IsTopView = !IsTopView;
            if (headBob != null) headBob.enabled = !IsTopView;
            SetChefVisible(IsTopView);
        }

        float k = transitionSpeed * Time.deltaTime;

        // En vue premiere personne, la position est geree par ChefHeadBob
        if (IsTopView)
            transform.localPosition = Vector3.Lerp(transform.localPosition, topLocalPos, k);

        Quaternion targetRot = IsTopView ? Quaternion.Euler(topLocalEuler) : firstPersonRot;
        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRot, k);
    }

    private void SetChefVisible(bool visible)
    {
        if (chefRenderers == null) return;
        foreach (Renderer r in chefRenderers) if (r != null) r.enabled = visible;
    }
}
