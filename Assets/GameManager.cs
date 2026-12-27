using UnityEngine;
using UnityEngine.SceneManagement;

// Singleton – one GameManager lives in the scene and tracks the whole game
public class GameManager : MonoBehaviour
{
    // ── Singleton ─────────────────────────────────────────────────────
    public static GameManager Instance { get; private set; }

    // ── Inspector ─────────────────────────────────────────────────────
    [Header("Win condition")]
    public int piecesNeededToWin = 4;    // fill the bucket with 4 pieces

    [Header("Chicken spawning")]
    public GameObject chickenPrefab;     // drag poulet prefab here
    public Transform spawnPoint;         // where new raw chickens appear

    // ── Runtime state ─────────────────────────────────────────────────
    public int PiecesInBucket  { get; private set; } = 0;
    public int TotalWasted     { get; private set; } = 0;
    public bool GameOver       { get; private set; } = false;

    // ── Events (GameUI listens to these) ──────────────────────────────
    public event System.Action<int>  OnPieceAdded;    // passes new count
    public event System.Action<int>  OnChickenWasted; // passes wasted count
    public event System.Action       OnWin;

    // ─────────────────────────────────────────────────────────────────
    void Awake()
    {
        // Classic singleton pattern
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        SpawnChicken(); // Spawn first chicken on game start
    }

    // ── Called by CookingStation (bucket) when a piece is placed ──────
    public void PieceAdded()
    {
        if (GameOver) return;

        PiecesInBucket++;
        OnPieceAdded?.Invoke(PiecesInBucket);

        if (PiecesInBucket >= piecesNeededToWin)
        {
            GameOver = true;
            OnWin?.Invoke();
        }
        else
        {
            // Spawn the next raw chicken automatically
            SpawnChicken();
        }
    }

    // ── Called by CookingStation (trash) ─────────────────────────────
    public void ChickenWasted()
    {
        if (GameOver) return;

        TotalWasted++;
        OnChickenWasted?.Invoke(TotalWasted);
        SpawnChicken(); // Give player a new raw chicken
    }

    // ── Spawn a fresh raw chicken at the spawn point ──────────────────
    void SpawnChicken()
    {
        if (chickenPrefab == null || spawnPoint == null)
        {
            Debug.LogWarning("GameManager: chickenPrefab or spawnPoint not assigned!");
            return;
        }

        GameObject newChicken = Instantiate(chickenPrefab,
                                             spawnPoint.position,
                                             spawnPoint.rotation);

        // Make sure it has a ChickenState
        if (newChicken.GetComponent<ChickenState>() == null)
            newChicken.AddComponent<ChickenState>();
    }

    // ── Restart the scene (called from UI restart button) ─────────────
    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
