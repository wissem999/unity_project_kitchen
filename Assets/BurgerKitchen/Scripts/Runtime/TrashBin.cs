using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>Poubelle : détruit tout objet lâché dedans (OnTriggerEnter / OnTriggerStay + Destroy).</summary>
    [RequireComponent(typeof(Collider))]
    public class TrashBin : MonoBehaviour
    {
        void OnTriggerEnter(Collider other) { Check(other); }
        void OnTriggerStay(Collider other) { Check(other); }

        void Check(Collider other)
        {
            Grabbable g = other.GetComponentInParent<Grabbable>();
            if (g == null || !g.enabled || g.IsHeld) return;

            g.enabled = false; // évite de traiter le même objet plusieurs fois
            bool wasFood = g.GetComponent<Ingredient>() != null;
            string n = g.displayName;
            Destroy(g.gameObject);

            if (wasFood) GameEvents.RaiseScore(-2, n + " jeté (gaspillage)");
            else GameEvents.RaiseMessage(n + " jeté");
        }
    }
}
