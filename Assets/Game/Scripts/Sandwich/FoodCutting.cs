using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class FoodCutting : MonoBehaviour
{
    private void OnCollisionEnter(Collision collision)
    {
        // Check if the object hitting the board is tagged as Food
        if (collision.gameObject.CompareTag("food"))
        {
            // Check if this specific food has its chopped prefab assigned
            FoodItem foodComponent = collision.gameObject.GetComponent<FoodItem>();
            if (foodComponent != null && foodComponent.choppedVersionPrefab != null)
            {
                Vector3 baseSpawnPosition = collision.transform.position + new Vector3(0f, 0.15f, 0f);

                // Spawn a cluster of pieces in a small random radius
                for (int i = 0; i < foodComponent.pieceCount; i++)
                {
                    Vector3 randomOffset = new Vector3(
                        Random.Range(-0.15f, 0.15f),
                        Random.Range(0.05f, 0.15f),
                        Random.Range(-0.15f, 0.15f)
                    );

                    GameObject piece = Instantiate(foodComponent.choppedVersionPrefab, baseSpawnPosition + randomOffset, Random.rotation);
                    piece.tag = "food";

                    // Set continuous collision detection so cubes don't fall through the table
                    Rigidbody pieceRb = piece.GetComponent<Rigidbody>();
                    if (pieceRb != null)
                    {
                        pieceRb.collisionDetectionMode = CollisionDetectionMode.Continuous;
                        pieceRb.linearVelocity = Vector3.zero;
                    }

                    // Ensure spawned pieces are grabbable in VR
                    if (piece.GetComponent<XRGrabInteractable>() == null)
                        piece.AddComponent<XRGrabInteractable>();
                    if (piece.GetComponent<XRFoodItem>() == null)
                        piece.AddComponent<XRFoodItem>();
                }

                // Only destroy the original food item if chopping actually succeeded
                Destroy(collision.gameObject);
            }
            // If no chopped prefab is assigned, DON'T destroy the item – just let it bounce off
        }
    }
}
