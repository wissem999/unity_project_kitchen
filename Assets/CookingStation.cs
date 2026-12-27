using UnityEngine;

// Attach this script to each interactive station:
//   Flour Bowl, Breadcrumbs Bowl, Deep Fryer, KFC Bucket, Trash Can
public class CookingStation : MonoBehaviour
{
    // ── Inspector ─────────────────────────────────────────────────────
    [Header("What station is this?")]
    public StationType stationType;

    [Header("Visual feedback (optional particle/effect)")]
    public ParticleSystem successEffect;   // e.g. flour puff, oil bubble
    public ParticleSystem failEffect;      // e.g. smoke/fire for ruined

    // ── Station types ─────────────────────────────────────────────────
    public enum StationType
    {
        FlourBowl,
        BreadcrumbsBowl,
        DeepFryer,
        KFCBucket,
        Trash
    }

    // ── Called by PlayerInteraction when player presses E over this station ──
    // Returns a string message to show on screen ("1 piece done!", etc.)
    public string ReceiveChicken(ChickenState chicken)
    {
        if (chicken == null) return "";

        switch (stationType)
        {
            case StationType.FlourBowl:
                return ProcessStep(chicken, CookingStage.Floured,
                    "✅ Floured! Now dip in breadcrumbs.",
                    "❌ Ruined! You needed flour first. Throw it in the trash.");

            case StationType.BreadcrumbsBowl:
                return ProcessStep(chicken, CookingStage.Breaded,
                    "✅ Breaded! Now fry it!",
                    "❌ Ruined! You needed flour before breadcrumbs. Throw it in the trash.");

            case StationType.DeepFryer:
                return ProcessStep(chicken, CookingStage.Fried,
                    "✅ Fried! Perfect! Put it in the KFC bucket.",
                    "❌ Ruined! Breadcrumbs were missing. Throw it in the trash.");

            case StationType.KFCBucket:
                return ReceiveInBucket(chicken);

            case StationType.Trash:
                return ThrowInTrash(chicken);
        }

        return "";
    }

    // ── Generic step processor ─────────────────────────────────────────
    private string ProcessStep(ChickenState chicken, CookingStage targetStage,
                                string successMsg, string failMsg)
    {
        // Can't process already ruined chicken (except trash)
        if (chicken.IsRuined())
            return "❌ This chicken is ruined! Throw it in the trash.";

        bool correct = chicken.TryApplyStep(targetStage);
        PlaceOnStation(chicken);

        if (correct)
        {
            if (successEffect != null) successEffect.Play();
            return successMsg;
        }
        else
        {
            if (failEffect != null) failEffect.Play();
            return failMsg;
        }
    }

    // ── Move the chicken from the player's hand onto this station ──────
    private void PlaceOnStation(ChickenState chicken)
    {
        chicken.transform.SetParent(null);

        // sit the bird ON the surface (its centre is half its height above the counter)
        float halfH = 0.5f;
        Collider bird = chicken.GetComponent<Collider>();
        if (bird != null) halfH = bird.bounds.extents.y;

        Collider own = GetComponent<Collider>();
        if (own != null)
        {
            Bounds b = own.bounds;
            chicken.transform.position = new Vector3(
                b.center.x, b.max.y + halfH + 0.02f, b.center.z);
        }
        else
        {
            chicken.transform.position = transform.position + Vector3.up * (halfH + 0.1f);
        }

        // hold it there so it cannot slide off the counter while it waits
        Rigidbody rb = chicken.GetComponent<Rigidbody>();
        if (rb != null) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; rb.isKinematic = true; }
    }

    // ── KFC Bucket logic ───────────────────────────────────────────────
    private string ReceiveInBucket(ChickenState chicken)
    {
        if (chicken.IsRuined())
            return "❌ Ruined chicken can't go in the bucket! Trash it.";

        if (!chicken.IsFinished())
            return "❌ The chicken isn't fully cooked yet!";

        if (GameManager.Instance == null)
            return "❌ GameManager missing from scene!";

        // Tell GameManager a piece is done
        chicken.stage = CookingStage.InBucket;
        GameManager.Instance.PieceAdded();

        // Snap the chicken into the bucket visually
        chicken.transform.SetParent(this.transform);
        chicken.transform.localPosition = new Vector3(
            Random.Range(-0.1f, 0.1f), 0.05f * GameManager.Instance.PiecesInBucket,
            Random.Range(-0.1f, 0.1f));

        Rigidbody bucketRb = chicken.GetComponent<Rigidbody>();
        if (bucketRb != null)
        {
            bucketRb.linearVelocity = Vector3.zero;
            bucketRb.angularVelocity = Vector3.zero;
            bucketRb.isKinematic = true;
        }

        foreach (Collider col in chicken.GetComponentsInChildren<Collider>())
            col.enabled = false;

        int count = GameManager.Instance.PiecesInBucket;
        int needed = GameManager.Instance.piecesNeededToWin;

        if (count >= needed)
            return $"🏆 YOU WIN! All {needed} pieces done! Délicieux!";
        else
            return $"✅ {count} piece{(count > 1 ? "s" : "")} done! {needed - count} more to go.";
    }

    // ── Trash logic ────────────────────────────────────────────────────
    private string ThrowInTrash(ChickenState chicken)
    {
        chicken.stage = CookingStage.Trashed;
        if (GameManager.Instance != null)
            GameManager.Instance.ChickenWasted();
        Destroy(chicken.gameObject, 0.1f);
        return "🗑️ Trashed. Grab a new chicken and try again!";
    }
}
