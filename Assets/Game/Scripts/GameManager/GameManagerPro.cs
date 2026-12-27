using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;

public class GameManagerPro : MonoBehaviour
{
    public static GameManagerPro Instance { get; private set; }

    [Header("References")]
    public BucketPro bucket;
    public CustomerPro[] customers;
    public int piecesPerBucket = 4;
    public int moneyPerBucket = 20;
    public string gameSceneName = "FriedChickenRestaurant";

    [Header("Sandwich Dish")]
    public GameObject emptyWrapPrefab;
    public Vector3 wrapSpawnPosition;

    public bool IsSandwichMode => emptyWrapPrefab != null
        || SceneManager.GetActiveScene().name.IndexOf("Sandwich", System.StringComparison.OrdinalIgnoreCase) >= 0;

    public int Money { get; private set; }
    public int CustomersServed { get; private set; }
    public int CookedPiecesThisOrder { get; private set; }
    public int CurrentCustomerNumber => Mathf.Clamp(CustomersServed + 1, 1, customers != null ? customers.Length : 2);
    public int BucketCount => bucket != null ? bucket.Count : 0;
    public bool BucketReady => bucket != null && bucket.IsReady;
    public bool GameOver { get; private set; }
    public bool GameStarted { get; private set; } = true;

    public event System.Action OnStatsChanged;
    public event System.Action<string> OnNotify;
    public event System.Action<int> OnWin;

    CustomerPro activeCustomer;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        FixParticles();
        EnsureTrashBin();
    }

    void EnsureTrashBin()
    {
        if (FindObjectsByType<TrashBinPro>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length > 0) return;
        GameObject trash = new GameObject("Trash Bin");
        trash.transform.position = new Vector3(5.2f, 0f, 2.4f);
        trash.AddComponent<TrashBinPro>();
    }

    void FixParticles()
    {
        ParticleSystem[] systems = FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (ParticleSystem ps in systems)
        {
            if (ps == null) continue;
            if (ps.name == "BucketSteam") { Destroy(ps.gameObject); continue; }

            var main = ps.main;
            main.playOnAwake = false;

            if (ps.name == "Steam")
            {
                main.startSize = 0.1f;
                main.startColor = new Color(1f, 1f, 1f, 0.18f);
                var emission = ps.emission;
                emission.rateOverTime = 7f;
            }

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    void Start()
    {
        StartCoroutine(WelcomeRoutine());
    }

    IEnumerator WelcomeRoutine()
    {
        while (!GameStarted) yield return null;
        yield return new WaitForSeconds(0.3f);
        Notify(IsSandwichMode
            ? "Welcome to the kitchen! Prepare a wrap sandwich for the customer."
            : "Welcome to the kitchen! Prepare four crispy chicken pieces.");
        ActivateNextCustomer();
    }

    public void WaitForStart() { GameStarted = false; }

    public void BeginGame() { GameStarted = true; }

    public void Notify(string message)
    {
        OnNotify?.Invoke(message);
    }

    public void PieceCooked()
    {
        CookedPiecesThisOrder++;
        OnStatsChanged?.Invoke();
    }

    public void RegisterCustomer(CustomerPro customer)
    {
        activeCustomer = customer;
        OnStatsChanged?.Invoke();
    }

    public bool TryServeBucket()
    {
        if (GameOver) return false;
        if (bucket == null || !bucket.IsReady)
        {
            Notify("The order is not ready yet. The bucket needs four cooked pieces.");
            return false;
        }
        if (activeCustomer == null || !activeCustomer.IsWaiting)
        {
            Notify("There is no customer waiting right now.");
            return false;
        }

        Money += moneyPerBucket;
        CustomersServed++;
        activeCustomer.ReceiveOrder();
        activeCustomer = null;

        bucket.ResetBucket();
        CookedPiecesThisOrder = 0;

        AudioPro.Play(AudioPro.Sfx.Cash);
        Notify("Thank you! $" + moneyPerBucket + " earned.");
        OnStatsChanged?.Invoke();

        if (CustomersServed >= 2)
        {
            GameOver = true;
            StartCoroutine(WinRoutine());
        }
        else
        {
            if (emptyWrapPrefab != null)
            {
                GameObject nextWrap = Instantiate(emptyWrapPrefab, wrapSpawnPosition, emptyWrapPrefab.transform.rotation);
                nextWrap.name = "EmptyWrap_Station";
            }
            StartCoroutine(NextCustomerRoutine());
        }
        return true;
    }

    public bool TryServeSandwich(GameObject sandwich)
    {
        if (GameOver) return false;
        if (activeCustomer == null || !activeCustomer.IsWaiting)
        {
            Notify("There is no customer waiting right now.");
            return false;
        }

        Money += moneyPerBucket;
        CustomersServed++;
        activeCustomer.ReceiveOrder();
        activeCustomer = null;

        if (sandwich != null) Destroy(sandwich);

        AudioPro.Play(AudioPro.Sfx.Cash);
        Notify("Thank you! $" + moneyPerBucket + " earned.");
        OnStatsChanged?.Invoke();

        if (CustomersServed >= 2)
        {
            GameOver = true;
            StartCoroutine(WinRoutine());
        }
        else
        {
            if (emptyWrapPrefab != null)
            {
                GameObject nextWrap = Instantiate(emptyWrapPrefab, wrapSpawnPosition, emptyWrapPrefab.transform.rotation);
                nextWrap.name = "EmptyWrap_Station";
            }
            StartCoroutine(NextCustomerRoutine());
        }
        return true;
    }

    void ActivateNextCustomer()
    {
        if (customers == null) return;
        for (int i = 0; i < customers.Length; i++)
        {
            if (customers[i] != null && customers[i].HasArrived == false && customers[i].Served == false)
            {
                StartCoroutine(DelayedActivate(customers[i], 0.2f));
                return;
            }
        }
    }

    IEnumerator DelayedActivate(CustomerPro customer, float delay)
    {
        yield return new WaitForSeconds(delay);
        customer.Activate();
    }

    IEnumerator NextCustomerRoutine()
    {
        yield return new WaitForSeconds(4f);
        ActivateNextCustomer();
    }

    IEnumerator WinRoutine()
    {
        yield return new WaitForSeconds(1.6f);
        AudioPro.Play(AudioPro.Sfx.Win);
        OnWin?.Invoke(Money);
        string levelTitle = IsSandwichMode ? "Sandwich Wrap Kitchen" : "Fried Chicken Kitchen";
        KitchenLevelMenuManager.NotifyLevelCompleted(levelTitle, "You served all customers! Total earned: $" + Money);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
