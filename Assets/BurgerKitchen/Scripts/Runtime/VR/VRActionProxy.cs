using System.Reflection;
using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>
    /// Rend un Interactable existant (caisse, bouton de plaque, bouton "recommencer") utilisable en VR :
    /// quand la main le sélectionne (XR Simple Interactable, grip), on appelle Interact() comme avec la touche E.
    /// </summary>
    public class VRActionProxy : MonoBehaviour
    {
        Interactable target;
        Component xr;
        PropertyInfo isSelectedProp;
        bool wasSelected;

        void Awake()
        {
            target = GetComponent<Interactable>();
            xr = GetComponent("XRSimpleInteractable");
            if (target == null || xr == null)
            {
                enabled = false;
                return;
            }
            isSelectedProp = xr.GetType().GetProperty("isSelected");
            if (isSelectedProp == null) enabled = false;
        }

        void Update()
        {
            bool selected = (bool)isSelectedProp.GetValue(xr, null);
            if (selected && !wasSelected) target.Interact(null); // front montant = un "clic"
            wasSelected = selected;
        }
    }
}
