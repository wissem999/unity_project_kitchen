using UnityEngine;
using TMPro; // Needed for TextMeshPro

public class PlayerInteraction : MonoBehaviour
{
    public float reach = 3f;
    private GameObject heldObject = null;

    [Header("UI Prompt Settings")]
    public TextMeshProUGUI promptText; // Drag your UI text here in the Inspector

    void Update()
    {
        // --- 1. HANDLE LOOK-AT UI PROMPTS EVERY FRAME ---
        UpdateInteractionPrompt();

        // --- 2. HANDLE PICK UP / DROP INPUT ---
        // Press 'E' to pick up or drop items
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (heldObject == null)
            {
                // Try to pick up an object in front of the camera
                Ray ray = new Ray(transform.position, transform.forward);
                if (Physics.Raycast(ray, out RaycastHit hit, reach))
                {
                    // Check if what we hit is Food or a Pan
                    if (hit.collider.CompareTag("food") || hit.collider.CompareTag("pan"))
                    {
                        heldObject = hit.collider.gameObject;
                        
                        // Disable gravity/physics while holding
                        if (heldObject.GetComponent<Rigidbody>() != null)
                        {
                            heldObject.GetComponent<Rigidbody>().isKinematic = true;
                        }

                        // Attach it to the camera so it follows your view
                        heldObject.transform.SetParent(transform);
                        heldObject.transform.localPosition = new Vector3(0.5f, -0.3f, 1.5f);
                        heldObject.transform.localRotation = Quaternion.identity;
                    }
                }
            }
            else
            {
                // Drop the currently held object
                if (heldObject.GetComponent<Rigidbody>() != null)
                {
                    heldObject.GetComponent<Rigidbody>().isKinematic = false;
                }

                heldObject.transform.SetParent(null);
                heldObject = null;
            }
        }
    }

    void UpdateInteractionPrompt()
{
    // Hide the prompt by default
    if (promptText != null)
    {
        promptText.gameObject.SetActive(false);
    }

    if (promptText != null)
    {
        Ray ray = new Ray(transform.position, transform.forward);
        RaycastHit hit;
        
        if (Physics.Raycast(ray, out hit, reach))
        {
            // If you look at the cutting board ("knife"), ALWAYS show this text (even while holding food)
            if (hit.collider.CompareTag("knife"))
            {
                promptText.text = "throw here to cut";
                promptText.gameObject.SetActive(true);
            }
            // If you aren't holding anything, show the pick up text for food/pan
            else if (heldObject == null)
            {
                if (hit.collider.CompareTag("food") || hit.collider.CompareTag("pan"))
                {
                    promptText.text = "Press E to pick up";
                    promptText.gameObject.SetActive(true);
                }
            }
        }
    }
}
}