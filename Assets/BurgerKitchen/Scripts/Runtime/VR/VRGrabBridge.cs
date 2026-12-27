using System.Collections;
using System.Reflection;
using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>
    /// Pont entre le XR Grab Interactable (saisie VR) et notre script Grabbable.
    /// Il observe l'interactable : "est-il saisi par une MAIN ?" (un socket compte comme "posé", pas "tenu")
    /// et prévient Grabbable.SetHeldExternally. Ainsi l'assiette, la cuisson, le service, etc. continuent
    /// de fonctionner sans rien savoir de la VR.
    /// (Lecture par réflexion : le script compile quelle que soit la version de XRI.)
    /// </summary>
    public class VRGrabBridge : MonoBehaviour
    {
        Grabbable grabbable;
        Behaviour interactable;
        PropertyInfo isSelectedProp;
        PropertyInfo selectingProp;
        Collider[] playerColliders;
        bool wasHeld;

        void Awake()
        {
            grabbable = GetComponent<Grabbable>();
            interactable = GetComponent("XRGrabInteractable") as Behaviour;
            if (grabbable == null || interactable == null)
            {
                enabled = false;
                return;
            }

            System.Type t = interactable.GetType();
            isSelectedProp = t.GetProperty("isSelected");
            selectingProp = t.GetProperty("interactorsSelecting");
            if (isSelectedProp == null)
            {
                Debug.LogWarning("[VRGrabBridge] Propriété 'isSelected' introuvable sur XRGrabInteractable.");
                enabled = false;
            }
        }

        void Update()
        {
            // L'objet est posé sur une assiette (Grabbable désactivé) ou jeté : on coupe aussi l'interactable XR.
            if (!grabbable.enabled)
            {
                SetHeld(false);
                interactable.enabled = false;
                enabled = false;
                return;
            }

            SetHeld(IsHeldByHand());
        }

        void SetHeld(bool held)
        {
            if (held == wasHeld) return;
            wasHeld = held;
            grabbable.SetHeldExternally(held);

            // Pendant qu'on le tient, l'objet ne doit pas heurter le corps du joueur.
            if (playerColliders == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                playerColliders = p != null ? p.GetComponentsInChildren<Collider>() : new Collider[0];
            }
            grabbable.SetIgnoredColliders(playerColliders, held);
        }

        bool IsHeldByHand()
        {
            if (!(bool)isSelectedProp.GetValue(interactable, null)) return false;
            if (selectingProp == null) return true;

            IEnumerable selectors = selectingProp.GetValue(interactable, null) as IEnumerable;
            if (selectors == null) return true;
            foreach (object s in selectors)
            {
                // Un XRSocketInteractor = ancrage (objet posé), pas une main.
                if (!s.GetType().Name.Contains("Socket")) return true;
            }
            return false;
        }
    }
}
