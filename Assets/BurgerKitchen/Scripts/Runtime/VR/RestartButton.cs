using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>Bouton rouge sur l'îlot : recommencer la partie (remplace la touche R en VR).</summary>
    public class RestartButton : Interactable
    {
        public override string GetPrompt()
        {
            return "Recommencer";
        }

        public override void Interact(PlayerInteractor player)
        {
            if (GameManager.Instance != null) GameManager.Instance.Restart();
        }
    }
}
