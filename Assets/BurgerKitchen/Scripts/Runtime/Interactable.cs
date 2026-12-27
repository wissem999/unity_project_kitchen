using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>Objet fixe avec lequel on interagit en appuyant sur E (caisses, boutons de cuisson...).</summary>
    public abstract class Interactable : MonoBehaviour
    {
        public abstract string GetPrompt();
        public abstract void Interact(PlayerInteractor player);
    }
}
