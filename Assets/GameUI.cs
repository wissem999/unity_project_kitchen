using UnityEngine;
using TMPro;
using System.Collections;

// Attach to a UI Canvas GameObject
// Hooks into GameManager events and PlayerInteraction to show feedback
public class GameUI : MonoBehaviour
{
    // ── Inspector ─────────────────────────────────────────────────────
    [Header("HUD Text")]
    public TextMeshProUGUI stepHintText;    // top-left: "Next: Dip in flour"
    public TextMeshProUGUI pieceCountText;  // top-right: "🍗 2 / 4"
    public TextMeshProUGUI feedbackText;    // centre: "✅ Floured!" fades out

    [Header("Win Screen")]
    public GameObject winScreenPanel;       // panel that shows YOU WIN
    public TextMeshProUGUI winText;         // "YOU WIN! 4/4 pieces done!"
    public TextMeshProUGUI wastedText;      // "Chickens wasted: 2"

    [Header("Feedback fade")]
    public float feedbackDuration = 2.5f;

    // ── Current chicken being held ─────────────────────────────────────
    // PlayerInteraction will call SetTrackedChicken() every time it
    // picks up / drops a chicken
    private ChickenState _trackedChicken;
    private Coroutine    _fadeCoroutine;

    // ── Step descriptions shown to player ─────────────────────────────
    private static readonly string[] stepHints =
    {
        "🐔 Raw – Step 1: Dip in the FLOUR BOWL",
        "🌾 Floured – Step 2: Dip in the BREADCRUMBS BOWL",
        "🍞 Breaded – Step 3: Drop in the DEEP FRYER",
        "🍗 Fried – Step 4: Put in the KFC BUCKET",
        "💀 Ruined – Throw it in the TRASH and start over",
    };

    // ─────────────────────────────────────────────────────────────────
    void Start()
    {
        // Subscribe to game events
        GameManager.Instance.OnPieceAdded    += HandlePieceAdded;
        GameManager.Instance.OnChickenWasted += HandleChickenWasted;
        GameManager.Instance.OnWin           += HandleWin;

        // Initial UI state
        if (winScreenPanel != null) winScreenPanel.SetActive(false);
        UpdatePieceCount(0);
        SetFeedback("🐔 Grab the raw chicken and begin!");
        UpdateStepHint(CookingStage.Raw);
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPieceAdded    -= HandlePieceAdded;
            GameManager.Instance.OnChickenWasted -= HandleChickenWasted;
            GameManager.Instance.OnWin           -= HandleWin;
        }
    }

    // ── Called by PlayerInteraction when player picks up a chicken ────
    public void SetTrackedChicken(ChickenState chicken)
    {
        _trackedChicken = chicken;
        if (chicken != null)
            UpdateStepHint(chicken.stage);
    }

    // ── Called by CookingStation (via PlayerInteraction) with the result message ──
    public void ShowStationFeedback(string message, ChickenState chicken)
    {
        SetFeedback(message);
        if (chicken != null)
            UpdateStepHint(chicken.stage);
    }

    // ── Piece count ───────────────────────────────────────────────────
    void HandlePieceAdded(int count)
    {
        UpdatePieceCount(count);
    }

    void HandleChickenWasted(int wasted)
    {
        SetFeedback($"🗑️ Wasted so far: {wasted}. New chicken spawned!");
        UpdateStepHint(CookingStage.Raw);
    }

    void HandleWin()
    {
        if (winScreenPanel != null)
        {
            winScreenPanel.SetActive(true);
            if (winText != null)
                winText.text = $"🏆 YOU WIN!\n{GameManager.Instance.piecesNeededToWin} pieces in the bucket!";
            if (wastedText != null)
                wastedText.text = $"Chickens wasted: {GameManager.Instance.TotalWasted}";
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────
    void UpdatePieceCount(int count)
    {
        if (pieceCountText != null)
            pieceCountText.text = $"🍗 {count} / {GameManager.Instance.piecesNeededToWin}";
    }

    void UpdateStepHint(CookingStage stage)
    {
        if (stepHintText == null) return;

        stepHintText.text = stage switch
        {
            CookingStage.Raw     => stepHints[0],
            CookingStage.Floured => stepHints[1],
            CookingStage.Breaded => stepHints[2],
            CookingStage.Fried   => stepHints[3],
            CookingStage.Ruined  => stepHints[4],
            _                    => ""
        };
    }

    void SetFeedback(string message)
    {
        if (feedbackText == null) return;

        if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
        feedbackText.text = message;
        feedbackText.alpha = 1f;
        feedbackText.gameObject.SetActive(true);
        _fadeCoroutine = StartCoroutine(FadeOutFeedback());
    }

    IEnumerator FadeOutFeedback()
    {
        yield return new WaitForSeconds(feedbackDuration - 0.8f);
        float t = 0f;
        while (t < 0.8f)
        {
            t += Time.deltaTime;
            feedbackText.alpha = Mathf.Lerp(1f, 0f, t / 0.8f);
            yield return null;
        }
        feedbackText.gameObject.SetActive(false);
    }
}
