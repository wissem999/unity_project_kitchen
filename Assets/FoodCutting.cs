using UnityEngine;

public class FoodCutting : MonoBehaviour
{
    private void OnCollisionEnter(Collision collision)
    {
        // Check if the object hitting the board is tagged as Food
        if (collision.gameObject.CompareTag("food"))
        {
            Vector3 baseSpawnPosition = collision.transform.position + new Vector3(0f, 0.3f, 0f);

            // Check if this specific food has its chopped prefab assigned
            FoodItem foodComponent = collision.gameObject.GetComponent<FoodItem>();
            if (foodComponent != null && foodComponent.choppedVersionPrefab != null)
            {
                // Spawn a cluster of pieces in a small random radius
                for (int i = 0; i < foodComponent.pieceCount; i++)
                {
                    Vector3 randomOffset = new Vector3(
                        Random.Range(-0.2f, 0.2f), 
                        Random.Range(0f, 0.1f), 
                        Random.Range(-0.2f, 0.2f)
                    );

                    Instantiate(foodComponent.choppedVersionPrefab, baseSpawnPosition + randomOffset, Random.rotation);
                }
            }
            else
            {
                Debug.LogWarning("Forgot to assign the chopped prefab in the FoodItem script!");
            }

            // Destroy the whole food item
            Destroy(collision.gameObject);
        }
    }
}