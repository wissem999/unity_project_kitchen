using UnityEngine;

// Every stage the chicken can be in
public enum CookingStage
{
    Raw,        // Just picked up – pink raw skin
    Floured,    // Dipped in flour – white/powdery coat
    Breaded,    // Dipped in breadcrumbs – golden lumpy coat
    Fried,      // Deep-fried – crispy dark-orange coat  ✅ correct
    Ruined,     // Skipped a step or fried too long – wrong colour/look
    InBucket,   // Placed in KFC bucket (done)
    Trashed     // Thrown in trash
}

public class ChickenState : MonoBehaviour
{
    // ── Inspector: drag the 5 materials here ──────────────────────────
    [Header("Step Materials (drag from Assets/Materials/)")]
    public Material matRaw;       // pink raw skin
    public Material matFloured;   // white flour coat
    public Material matBreaded;   // golden breadcrumb coat
    public Material matFried;     // crispy fried coat
    public Material matRuined;    // burnt / wrong – give it a dark/grey tint

    // ── State ─────────────────────────────────────────────────────────
    [HideInInspector] public CookingStage stage = CookingStage.Raw;

    private Renderer[] _renderers;

    // ── The correct order a chicken must follow ───────────────────────
    // Raw → Flour → Breadcrumbs → Fryer → Bucket
    private static readonly CookingStage[] correctOrder =
    {
        CookingStage.Raw,
        CookingStage.Floured,
        CookingStage.Breaded,
        CookingStage.Fried
    };

    void Awake()
    {
        _renderers = GetComponentsInChildren<Renderer>(true);
        ApplyMaterial();
    }

    // ── Called by CookingStation when player drops chicken on a station ─
    // Returns true if the step was correct, false if wrong
    public bool TryApplyStep(CookingStage nextStage)
    {
        int currentIndex = System.Array.IndexOf(correctOrder, stage);
        int expectedNext = currentIndex + 1;

        // Is this the right next step?
        if (expectedNext < correctOrder.Length && correctOrder[expectedNext] == nextStage)
        {
            stage = nextStage;
            ApplyMaterial();
            return true; // correct!
        }
        else
        {
            // Wrong step – ruin the chicken
            stage = CookingStage.Ruined;
            ApplyMaterial();
            return false; // ruined!
        }
    }

    // ── Swap the material to match the current stage ──────────────────
    public void ApplyMaterial()
    {
        if (_renderers == null || _renderers.Length == 0)
            _renderers = GetComponentsInChildren<Renderer>(true);

        Material mat = stage switch
        {
            CookingStage.Raw      => matRaw,
            CookingStage.Floured  => matFloured,
            CookingStage.Breaded  => matBreaded,
            CookingStage.Fried    => matFried,
            CookingStage.Ruined   => matRuined,
            _                     => matRaw
        };

        if (mat == null) return;

        foreach (Renderer r in _renderers)
            if (r != null) r.material = mat;
    }

    // Convenience: is this chicken still usable (not ruined/trashed)?
    public bool IsUsable()  => stage != CookingStage.Ruined && stage != CookingStage.Trashed;
    public bool IsFinished() => stage == CookingStage.Fried;
    public bool IsRuined()   => stage == CookingStage.Ruined;
}
