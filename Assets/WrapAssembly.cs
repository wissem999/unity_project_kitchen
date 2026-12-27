using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class WrapAssembly : MonoBehaviour
{
    [Header("Recipe Requirements")]
    public int requiredVeggies = 2;
    public int requiredMeat = 2;

    [Header("Current Progress")]
    public int currentVeggies = 0;
    public int currentMeat = 0;

    [Header("Result Prefab")]
    public GameObject filledSandwichPrefab;

    [Header("Detection")]
    public float absorbRadius = 1.0f;

    [Header("UI Display")]
    public GameObject uiContainer;
    public TextMeshProUGUI recipeText;
    public float uiHeightAboveWrap = 0.55f;

    private bool isAssembled = false;

    public bool IsComplete => isAssembled;

    void Start()
    {
        if (uiContainer == null)
        {
            BuildFloatingUI();
        }
        UpdateUI();
    }

    void Update()
    {
        if (isAssembled) return;

        // Check for nearby dropped ingredients
        DetectAndAbsorbIngredients();

        // Keep UI hovering directly above the wrap and facing player camera
        if (uiContainer != null && Camera.main != null)
        {
            uiContainer.transform.position = transform.position + Vector3.up * uiHeightAboveWrap;
            Vector3 dir = uiContainer.transform.position - Camera.main.transform.position;
            if (dir.sqrMagnitude > 0.001f)
            {
                uiContainer.transform.rotation = Quaternion.LookRotation(dir);
            }
        }
    }

    private void DetectAndAbsorbIngredients()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, absorbRadius);

        foreach (var hit in hits)
        {
            GameObject obj = hit.gameObject;

            // Ingredient must not currently be held by the player (desktop or VR)
            if (obj.transform.parent != null) continue;
            XRFoodItem xrFood = obj.GetComponent<XRFoodItem>();
            if (xrFood != null && xrFood.IsHeld) continue;

            // 1. Check if it's a Meat piece
            bool isMeat = obj.GetComponent<MeatPiece>() != null || obj.GetComponentInParent<MeatPiece>() != null || obj.name.ToLower().Contains("meatcube");

            if (isMeat)
            {
                if (currentMeat < requiredMeat)
                {
                    currentMeat++;
                    Debug.Log($"[WrapAssembly] Absorbed meat piece! ({currentMeat}/{requiredMeat})");
                    Destroy(obj);
                    UpdateUI();
                    CheckCompletion();
                    break;
                }
            }
            // 2. Check if it's a Veggie cube
            else if (obj.CompareTag("food") && (obj.name.ToLower().Contains("cube") || obj.GetComponent<FoodItem>() != null))
            {
                if (obj.GetComponentInParent<CookableMeat>() == null)
                {
                    if (currentVeggies < requiredVeggies)
                    {
                        currentVeggies++;
                        Debug.Log($"[WrapAssembly] Absorbed veggie cube! ({currentVeggies}/{requiredVeggies})");
                        Destroy(obj);
                        UpdateUI();
                        CheckCompletion();
                        break;
                    }
                }
            }
        }
    }

    private void CheckCompletion()
    {
        if (currentVeggies >= requiredVeggies && currentMeat >= requiredMeat)
        {
            isAssembled = true;

            // 1. Immediately hide the empty wrap and its UI so it vanishes instantly without lingering
            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            foreach (var r in renderers) r.enabled = false;

            Collider[] colliders = GetComponentsInChildren<Collider>();
            foreach (var c in colliders) c.enabled = false;

            if (uiContainer != null) uiContainer.SetActive(false);

            // 2. Spawn the finished sandwich cleanly at the exact spot
            if (filledSandwichPrefab != null)
            {
                Vector3 spawnPos = transform.position + new Vector3(0f, 0.15f, 0f);
                Quaternion rot = filledSandwichPrefab.transform.rotation;
                GameObject sandwich = Instantiate(filledSandwichPrefab, spawnPos, rot);
                sandwich.name = "FilledSandwich";

                // Ensure finished sandwich is grabbable in VR
                if (sandwich.GetComponent<XRGrabInteractable>() == null)
                    sandwich.AddComponent<XRGrabInteractable>();
                if (sandwich.GetComponent<XRFoodItem>() == null)
                    sandwich.AddComponent<XRFoodItem>();
            }

            // 3. Destroy this empty wrap station
            Destroy(gameObject);
        }
    }

    public void UpdateUI()
    {
        if (recipeText != null)
        {
            string vegColor = currentVeggies >= requiredVeggies ? "#33FF33" : "#FFFFFF";
            string meatColor = currentMeat >= requiredMeat ? "#33FF33" : "#FFFFFF";

            recipeText.text = $"Wrap Recipe:\n<color={vegColor}>Veggies: {currentVeggies}/{requiredVeggies}</color>  |  <color={meatColor}>Meat: {currentMeat}/{requiredMeat}</color>";
        }
    }

    private void BuildFloatingUI()
    {
        GameObject canvasObj = new GameObject("WrapCanvas");
        canvasObj.transform.SetParent(transform, false);
        canvasObj.transform.position = transform.position + Vector3.up * uiHeightAboveWrap;

        // Counter-scale so lossyScale is always around 0.0035 in world space
        float parentScale = Mathf.Max(0.01f, transform.lossyScale.y);
        float targetLocalScale = 0.0035f / parentScale;
        canvasObj.transform.localScale = Vector3.one * targetLocalScale;

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasObj.AddComponent<CanvasScaler>();

        RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(380, 110);

        // Background
        GameObject bgObj = new GameObject("BG");
        bgObj.transform.SetParent(canvasObj.transform, false);
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0.08f, 0.08f, 0.08f, 0.9f);
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.sizeDelta = new Vector2(360, 90);

        // Text
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(canvasObj.transform, false);
        recipeText = textObj.AddComponent<TextMeshProUGUI>();
        recipeText.fontSize = 22;
        recipeText.alignment = TextAlignmentOptions.Center;
        recipeText.color = Color.white;
        if (TMP_Settings.defaultFontAsset != null)
        {
            recipeText.font = TMP_Settings.defaultFontAsset;
        }

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchoredPosition = Vector2.zero;
        textRect.sizeDelta = new Vector2(350, 80);

        uiContainer = canvasObj;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, absorbRadius);
    }
}
