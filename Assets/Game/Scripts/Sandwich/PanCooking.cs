using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PanCooking : MonoBehaviour
{
    [Header("Cooking Settings")]
    public float cookDuration = 5.0f;
    public float cookingRadius = 1.2f;

    [Header("UI Progress Bar")]
    public GameObject uiContainer;
    public Image fillImage;
    public TextMeshProUGUI statusText;

    private CookableMeat currentMeat = null;
    private float cookTimer = 0f;
    private bool isFinished = false;

    public bool IsCooking => currentMeat != null && !currentMeat.isCooked;
    public int ProgressPercent => Mathf.RoundToInt(Mathf.Clamp01(cookTimer / cookDuration) * 100f);
    public bool HasCookedMeat => isFinished && currentMeat != null;

    void Start()
    {
        if (uiContainer == null)
        {
            BuildFloatingUI();
        }

        if (uiContainer != null)
        {
            uiContainer.SetActive(false);
        }
    }

    void Update()
    {
        // 1. Detect if meat is resting in/near the pan
        DetectMeatInPan();

        // 2. If meat is in pan and uncooked, cook it
        if (currentMeat != null && !currentMeat.isCooked)
        {
            if (uiContainer != null) uiContainer.SetActive(true);

            cookTimer += Time.deltaTime;
            float progress = Mathf.Clamp01(cookTimer / cookDuration);

            if (fillImage != null)
            {
                fillImage.fillAmount = progress;
                fillImage.color = Color.Lerp(new Color(1f, 0.5f, 0f), new Color(0.2f, 0.9f, 0.2f), progress);
            }

            if (statusText != null)
            {
                statusText.text = $"Cooking Meat: {Mathf.RoundToInt(progress * 100f)}%";
            }

            // Finished cooking!
            if (cookTimer >= cookDuration)
            {
                currentMeat.Cook();
                isFinished = true;

                if (statusText != null)
                {
                    statusText.text = "Cooked! Ready to cut";
                }
            }
        }
        else if (isFinished && currentMeat != null)
        {
            if (uiContainer != null) uiContainer.SetActive(true);
        }
        else
        {
            cookTimer = 0f;
            isFinished = false;
            if (uiContainer != null) uiContainer.SetActive(false);
        }

        // 3. Keep UI hovering directly above the pan and billboard towards main camera
        if (uiContainer != null && uiContainer.activeSelf && Camera.main != null)
        {
            Vector3 center = transform.position;
            Renderer rend = GetComponentInChildren<Renderer>();
            if (rend != null) center = rend.bounds.center;
            uiContainer.transform.position = center + Vector3.up * 0.5f;

            Vector3 dir = uiContainer.transform.position - Camera.main.transform.position;
            if (dir.sqrMagnitude > 0.001f)
            {
                uiContainer.transform.rotation = Quaternion.LookRotation(dir);
            }
        }
    }

    private void DetectMeatInPan()
    {
        Vector3 center = transform.position;
        Renderer rend = GetComponentInChildren<Renderer>();
        if (rend != null)
        {
            center = rend.bounds.center;
        }

        Collider[] hits = Physics.OverlapSphere(center, cookingRadius);
        CookableMeat found = null;

        foreach (var hit in hits)
        {
            CookableMeat meat = hit.GetComponentInParent<CookableMeat>();
            if (meat != null)
            {
                // Ensure meat is not being held by player (desktop or VR)
                XRFoodItem xrFood = meat.GetComponent<XRFoodItem>();
                bool heldByXR = xrFood != null && xrFood.IsHeld;
                if (meat.transform.parent == null && !heldByXR)
                {
                    found = meat;
                    break;
                }
            }
        }

        if (found != currentMeat)
        {
            if (found != null)
            {
                Debug.Log($"[PanCooking] Detected meat: {found.name}, isCooked={found.isCooked}");
            }
            currentMeat = found;
            if (currentMeat == null || currentMeat.isCooked)
            {
                cookTimer = 0f;
            }
        }
    }

    private void OnCollisionStay(Collision collision)
    {
        if (currentMeat != null) return;
        CookableMeat meat = collision.gameObject.GetComponentInParent<CookableMeat>();
        if (meat != null && meat.transform.parent == null)
        {
            XRFoodItem xrFood = meat.GetComponent<XRFoodItem>();
            if (xrFood == null || !xrFood.IsHeld)
                currentMeat = meat;
        }
    }

    private void BuildFloatingUI()
    {
        GameObject canvasObj = new GameObject("CookingCanvas");
        canvasObj.transform.SetParent(transform, false);

        // Position above the pan in local coordinates
        canvasObj.transform.localPosition = new Vector3(0f, 0.45f, 0f);

        // Counter-scale so lossyScale is always around 0.0035 in world space
        float parentScale = Mathf.Max(0.01f, transform.lossyScale.y);
        float targetLocalScale = 0.0035f / parentScale;
        canvasObj.transform.localScale = Vector3.one * targetLocalScale;

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasObj.AddComponent<CanvasScaler>();

        RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(320, 110);

        // Background Box
        GameObject bgObj = new GameObject("BG");
        bgObj.transform.SetParent(canvasObj.transform, false);
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0.08f, 0.08f, 0.08f, 0.9f);
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.sizeDelta = new Vector2(280, 50);

        // Progress Bar Fill
        GameObject fillObj = new GameObject("Fill");
        fillObj.transform.SetParent(bgObj.transform, false);
        fillImage = fillObj.AddComponent<Image>();
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillAmount = 0f;
        fillImage.color = new Color(1f, 0.5f, 0f);
        RectTransform fillRect = fillObj.GetComponent<RectTransform>();
        fillRect.anchorMin = new Vector2(0.03f, 0.15f);
        fillRect.anchorMax = new Vector2(0.97f, 0.85f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        // Text
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(canvasObj.transform, false);
        statusText = textObj.AddComponent<TextMeshProUGUI>();
        statusText.text = "Cooking Meat: 0%";
        statusText.fontSize = 24;
        statusText.alignment = TextAlignmentOptions.Center;
        statusText.color = Color.white;
        if (TMP_Settings.defaultFontAsset != null)
        {
            statusText.font = TMP_Settings.defaultFontAsset;
        }

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchoredPosition = new Vector2(0, 48);
        textRect.sizeDelta = new Vector2(320, 45);

        uiContainer = canvasObj;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 center = transform.position;
        Renderer rend = GetComponentInChildren<Renderer>();
        if (rend != null) center = rend.bounds.center;
        Gizmos.DrawWireSphere(center, cookingRadius);
    }
}
