using UnityEngine;
using System.Collections;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class GameUIPro : MonoBehaviour
{
    public static GameUIPro Instance { get; private set; }

    [Header("HUD")]
    public TextMeshProUGUI moneyText;
    public TextMeshProUGUI customerText;
    public TextMeshProUGUI preparedText;
    public TextMeshProUGUI bucketText;
    public TextMeshProUGUI objectiveText;
    public TextMeshProUGUI promptText;
    public TextMeshProUGUI notificationText;

    [Header("Panels")]
    public GameObject pausePanel;
    public GameObject victoryPanel;

    [Header("Victory")]
    public TextMeshProUGUI victoryMoneyText;
    public TextMeshProUGUI victorySubText;

    Coroutine notifyRoutine;
    bool paused;
    bool crosshairAllowed = true;
    GameObject crosshair;
    Image[] crosshairParts;

    static readonly Color crosshairIdle = new Color(1f, 0.85f, 0.2f, 0.95f);
    static readonly Color crosshairActive = new Color(0.35f, 1f, 0.45f, 1f);

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (GameManagerPro.Instance != null)
        {
            GameManagerPro.Instance.OnStatsChanged += Refresh;
            GameManagerPro.Instance.OnNotify += Notify;
            GameManagerPro.Instance.OnWin += ShowVictory;
        }

        if (pausePanel != null) pausePanel.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (promptText != null) promptText.gameObject.SetActive(false);
        if (notificationText != null) notificationText.gameObject.SetActive(false);
        CreateCrosshair();
        SetPrompt("");

        Refresh();
    }

    void OnDestroy()
    {
        if (GameManagerPro.Instance != null)
        {
            GameManagerPro.Instance.OnStatsChanged -= Refresh;
            GameManagerPro.Instance.OnNotify -= Notify;
            GameManagerPro.Instance.OnWin -= ShowVictory;
        }
    }

    public void Refresh()
    {
        GameManagerPro gm = GameManagerPro.Instance;
        if (gm == null) return;

        if (moneyText != null) moneyText.text = "MONEY: $" + gm.Money;
        if (customerText != null) customerText.text = "CUSTOMER: " + Mathf.Clamp(gm.CustomersServed + 1, 1, 2) + "/2";

        switch (gm.ActiveDishMode)
        {
            case KitchenDishMode.SandwichWrap:
                if (preparedText != null) preparedText.text = "SANDWICHES SERVED: " + gm.CustomersServed + "/2";
                if (bucketText != null) bucketText.text = "RECIPE: 2 Veggies + 2 Meat";
                if (objectiveText != null)
                    objectiveText.text = "OBJECTIVE: Cook meat, cut meat & veggies, assemble wrap, and serve!";
                break;

            case KitchenDishMode.PizzaOven:
                if (preparedText != null) preparedText.text = "PIZZAS SERVED: " + gm.CustomersServed + "/2";
                if (bucketText != null)
                    bucketText.text = string.IsNullOrEmpty(gm.CurrentRecipeStatus)
                        ? "RECIPE: Dough -> Sauce -> Cheese -> Oven"
                        : gm.CurrentRecipeStatus;
                if (objectiveText != null)
                    objectiveText.text = "OBJECTIVE: Assemble Dough, Sauce & Cheese on plate, bake in oven, and serve!";
                break;

            case KitchenDishMode.BurgerKitchen:
                if (preparedText != null) preparedText.text = "BURGERS SERVED: " + gm.CustomersServed + "/2";
                if (bucketText != null)
                    bucketText.text = string.IsNullOrEmpty(gm.CurrentRecipeStatus)
                        ? "RECIPE: Bun -> Cooked Patty -> Cheese -> Tomato -> Top Bun"
                        : gm.CurrentRecipeStatus;
                if (objectiveText != null)
                    objectiveText.text = "OBJECTIVE: Grill patty, slice tomato, stack burger on plate, and serve!";
                break;

            default:
                if (preparedText != null) preparedText.text = "CHICKEN PREPARED: " + Mathf.Min(gm.CookedPiecesThisOrder, 4) + "/4";
                if (bucketText != null) bucketText.text = "BUCKET: " + gm.BucketCount + "/4";
                if (objectiveText != null)
                {
                    objectiveText.text = gm.BucketReady
                        ? "OBJECTIVE: Order ready — carry the bucket to the customer!"
                        : "OBJECTIVE: Prepare 4 crispy chicken pieces and serve the customer.";
                }
                break;
        }
    }

    void CreateCrosshair()
    {
        if (crosshair != null) return;
        Transform canvas = transform.parent != null ? transform.parent : transform;
        GameObject go = new GameObject("Crosshair", typeof(RectTransform));
        go.transform.SetParent(canvas, false);
        RectTransform root = go.GetComponent<RectTransform>();
        root.anchorMin = new Vector2(0.5f, 0.5f);
        root.anchorMax = new Vector2(0.5f, 0.5f);
        root.pivot = new Vector2(0.5f, 0.5f);
        root.anchoredPosition = Vector2.zero;
        root.sizeDelta = new Vector2(32f, 32f);

        Sprite sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
        crosshairParts = new Image[5];
        crosshairParts[0] = AddCrosshairBar(root, sprite, "Dot", Vector2.zero, new Vector2(3f, 3f));
        crosshairParts[1] = AddCrosshairBar(root, sprite, "Up", new Vector2(0f, 9f), new Vector2(2f, 8f));
        crosshairParts[2] = AddCrosshairBar(root, sprite, "Down", new Vector2(0f, -9f), new Vector2(2f, 8f));
        crosshairParts[3] = AddCrosshairBar(root, sprite, "Left", new Vector2(-9f, 0f), new Vector2(8f, 2f));
        crosshairParts[4] = AddCrosshairBar(root, sprite, "Right", new Vector2(9f, 0f), new Vector2(8f, 2f));
        crosshair = go;
        SetCrosshairColor(crosshairIdle);
    }

    Image AddCrosshairBar(Transform parent, Sprite sprite, string name, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        img.color = crosshairIdle;
        return img;
    }

    public void SetCrosshairVisible(bool visible)
    {
        crosshairAllowed = visible;
        if (crosshair != null) crosshair.SetActive(visible && !paused);
    }

    void SetCrosshairColor(Color color)
    {
        if (crosshairParts == null) return;
        foreach (Image img in crosshairParts)
            if (img != null) img.color = color;
    }

    public void SetPrompt(string msg)
    {
        bool hasPrompt = !string.IsNullOrEmpty(msg);
        SetCrosshairColor(hasPrompt ? crosshairActive : crosshairIdle);
        if (promptText == null) return;
        if (!hasPrompt)
        {
            promptText.gameObject.SetActive(false);
            return;
        }
        promptText.text = msg;
        promptText.gameObject.SetActive(true);
    }

    public void Notify(string msg)
    {
        if (notificationText == null) return;
        if (notifyRoutine != null) StopCoroutine(notifyRoutine);
        notifyRoutine = StartCoroutine(NotifyRoutine(msg));
        AudioPro.Play(AudioPro.Sfx.Notify);
    }

    IEnumerator NotifyRoutine(string msg)
    {
        notificationText.text = msg;
        notificationText.gameObject.SetActive(true);
        Color c = notificationText.color;
        c.a = 1f;
        notificationText.color = c;
        yield return new WaitForSecondsRealtime(1.6f);

        float t = 0f;
        while (t < 0.7f)
        {
            t += Time.unscaledDeltaTime;
            c.a = Mathf.Lerp(1f, 0f, t / 0.7f);
            notificationText.color = c;
            yield return null;
        }
        notificationText.gameObject.SetActive(false);
    }

    public void TogglePause()
    {
        if (victoryPanel != null && victoryPanel.activeSelf) return;
        paused = !paused;
        Time.timeScale = paused ? 0f : 1f;
        if (pausePanel != null) pausePanel.SetActive(paused);
        if (crosshair != null) crosshair.SetActive(!paused && crosshairAllowed);
        PlayerControllerPro.LockCursor(!paused);
    }

    public void ResumeGame()
    {
        if (!paused) return;
        TogglePause();
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        PlayerControllerPro.LockCursor(false);
        GameManagerPro.Instance?.RestartGame();
    }

    public void QuitGame()
    {
        GameManagerPro.Instance?.QuitGame();
    }

    public void PlayAgain()
    {
        Time.timeScale = 1f;
        PlayerControllerPro.LockCursor(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void MainMenu()
    {
        Time.timeScale = 1f;
        PlayerControllerPro.LockCursor(false);
        if (KitchenLevelMenuManager.Instance != null)
        {
            KitchenLevelMenuManager.OpenMenu();
            return;
        }
        SceneManager.LoadScene(0);
    }

    void ShowVictory(int money)
    {
        Time.timeScale = 0f;
        PlayerControllerPro.LockCursor(false);
        if (crosshair != null) crosshair.SetActive(false);
        // When KitchenLevelMenuManager is active, it opens the unified Level Select Menu on completion.
        if (KitchenLevelMenuManager.Instance == null)
        {
            if (victoryPanel != null) victoryPanel.SetActive(true);
            if (victoryMoneyText != null) victoryMoneyText.text = "Total money earned: $" + money;
            if (victorySubText != null) victorySubText.text = "Congratulations! You successfully served both customers.";
        }
    }
}
