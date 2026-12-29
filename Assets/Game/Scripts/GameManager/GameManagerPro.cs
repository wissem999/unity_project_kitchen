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

    [Header("Unified Kitchen Mode")]
    public KitchenDishMode dishMode = KitchenDishMode.Auto;

    [Header("Sandwich Dish")]
    public GameObject emptyWrapPrefab;
    public Vector3 wrapSpawnPosition;

    public KitchenDishMode ActiveDishMode
    {
        get
        {
            if (dishMode != KitchenDishMode.Auto) return dishMode;
            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName.IndexOf("Pizza", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return KitchenDishMode.PizzaOven;
            if (sceneName.IndexOf("Burger", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return KitchenDishMode.BurgerKitchen;
            if (emptyWrapPrefab != null || sceneName.IndexOf("Sandwich", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return KitchenDishMode.SandwichWrap;
            return KitchenDishMode.FriedChicken;
        }
    }

    public bool IsSandwichMode => ActiveDishMode == KitchenDishMode.SandwichWrap;
    public bool IsPizzaMode => ActiveDishMode == KitchenDishMode.PizzaOven;
    public bool IsBurgerMode => ActiveDishMode == KitchenDishMode.BurgerKitchen;

    public string CurrentRecipeStatus { get; private set; } = "";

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
        switch (ActiveDishMode)
        {
            case KitchenDishMode.SandwichWrap:
                Notify("Welcome to the kitchen! Prepare a wrap sandwich for the customer.");
                break;
            case KitchenDishMode.PizzaOven:
                Notify("Welcome to the kitchen! Assemble Dough, Sauce & Cheese, bake in the oven, and serve!");
                break;
            case KitchenDishMode.BurgerKitchen:
                Notify("Welcome to the kitchen! Grill patty, slice tomato, stack the burger, and serve!");
                break;
            default:
                Notify("Welcome to the kitchen! Prepare four crispy chicken pieces.");
                break;
        }
        ActivateNextCustomer();
    }

    public void WaitForStart() { GameStarted = false; }

    public void BeginGame() { GameStarted = true; }

    public void Notify(string message)
    {
        OnNotify?.Invoke(message);
    }

    public void SetRecipeStatus(string status)
    {
        CurrentRecipeStatus = status ?? "";
        OnStatsChanged?.Invoke();
    }

    public void PieceCooked()
    {
        CookedPiecesThisOrder++;
        UnifiedVRHapticsPro.PulseCookStep();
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
            UnifiedVRHapticsPro.PulseError();
            Notify("The order is not ready yet. The bucket needs four cooked pieces.");
            return false;
        }
        if (activeCustomer == null || !activeCustomer.IsWaiting)
        {
            UnifiedVRHapticsPro.PulseError();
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
        UnifiedVRHapticsPro.PulseServeSuccess();
        Notify("Thank you! $" + moneyPerBucket + " earned.");
        OnStatsChanged?.Invoke();

        if (CustomersServed >= 2)
        {
            GameOver = true;
            StartCoroutine(WinRoutine());
        }
        else
        {
            StartCoroutine(NextCustomerRoutine());
        }
        return true;
    }

    public bool TryServeSandwich(GameObject sandwich)
    {
        return TryServeDish(sandwich, "Sandwich Wrap");
    }

    public bool TryServeDish(GameObject dishObject, string dishLabel)
    {
        if (GameOver) return false;
        if (activeCustomer == null || !activeCustomer.IsWaiting)
        {
            UnifiedVRHapticsPro.PulseError();
            Notify("There is no customer waiting right now.");
            return false;
        }

        Money += moneyPerBucket;
        CustomersServed++;
        activeCustomer.ReceiveOrder();
        activeCustomer = null;

        if (dishObject != null) Destroy(dishObject);

        AudioPro.Play(AudioPro.Sfx.Cash);
        UnifiedVRHapticsPro.PulseServeSuccess();
        Notify(dishLabel + " served! $" + moneyPerBucket + " earned.");
        OnStatsChanged?.Invoke();

        if (CustomersServed >= 2)
        {
            GameOver = true;
            StartCoroutine(WinRoutine());
        }
        else
        {
            if (IsSandwichMode && emptyWrapPrefab != null)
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
        UnifiedVRHapticsPro.PulseServeSuccess();
        OnWin?.Invoke(Money);
        string levelTitle;
        switch (ActiveDishMode)
        {
            case KitchenDishMode.SandwichWrap: levelTitle = "Sandwich Wrap Kitchen"; break;
            case KitchenDishMode.PizzaOven: levelTitle = "Pizza Oven Kitchen"; break;
            case KitchenDishMode.BurgerKitchen: levelTitle = "Burger Kitchen"; break;
            default: levelTitle = "Fried Chicken Kitchen"; break;
        }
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
