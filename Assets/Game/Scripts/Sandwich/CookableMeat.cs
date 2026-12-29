using UnityEngine;

public class CookableMeat : MonoBehaviour
{
    [Header("Meat Models")]
    public GameObject rawModel;
    public GameObject cookedModel;

    [Header("Chopped Version (When Cut)")]
    public GameObject choppedPrefab;
    public int choppedCount = 4;

    [Header("Status")]
    public bool isCooked = false;

    void Start()
    {
        gameObject.tag = "food";
        UpdateVisuals();
    }

    public void Cook()
    {
        if (isCooked) return;

        isCooked = true;
        UpdateVisuals();

        // Enable FoodItem component so the cutting board cuts it!
        FoodItem foodItem = GetComponent<FoodItem>();
        if (foodItem == null)
        {
            foodItem = gameObject.AddComponent<FoodItem>();
        }
        foodItem.choppedVersionPrefab = choppedPrefab;
        foodItem.pieceCount = choppedCount;
    }

    private void UpdateVisuals()
    {
        if (rawModel != null)
        {
            rawModel.SetActive(!isCooked);
        }
        if (cookedModel != null)
        {
            cookedModel.SetActive(isCooked);
        }
    }
}

