using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Pont entre le jeu et XR Interaction Toolkit.
// Quand un ingredient est cree en mode VR, on lui ajoute un XR Grab Interactable :
// il peut alors etre saisi avec la gachette/grip d'un controleur (ou de la main simulee).
public static class XRBridge
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        Ingredient.Created -= OnIngredientCreated;
        Ingredient.Created += OnIngredientCreated;
    }

    private static void OnIngredientCreated(Ingredient ing)
    {
        if (!IngredientSpawner.XRMode) return;
        ing.mouseDrag = false;                              // plus de souris
        ing.gameObject.AddComponent<XRGrabInteractable>();  // saisie VR (Rigidbody + Collider deja presents)
    }
}
