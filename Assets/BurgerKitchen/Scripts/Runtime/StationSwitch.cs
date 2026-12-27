using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>Bouton de la plaque / friteuse (touche E). Fait tourner le bouton de 90°.</summary>
    public class StationSwitch : Interactable
    {
        public CookingStation station;
        public Transform knob;

        public override string GetPrompt()
        {
            return (station.isOn ? "Éteindre " : "Allumer ") + station.displayName;
        }

        public override void Interact(PlayerInteractor player)
        {
            station.Toggle();
            if (knob != null) knob.localRotation = Quaternion.Euler(0f, 0f, station.isOn ? -90f : 0f);
        }
    }
}
