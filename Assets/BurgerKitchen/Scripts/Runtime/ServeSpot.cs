using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>
    /// Emplacement du comptoir (passe-plat) associé à un siège client.
    /// Quand le client est en attente et qu'une assiette est posée dans la zone : service.
    /// </summary>
    public class ServeSpot : MonoBehaviour
    {
        public BoxCollider zone;
        public Transform seat;

        public Customer Customer { get; set; }
        public bool IsFree { get { return Customer == null; } }

        void FixedUpdate()
        {
            if (Customer == null || !Customer.IsWaiting) return;

            foreach (Plate plate in Zone.Find<Plate>(zone))
            {
                if (plate.Grab != null && plate.Grab.IsHeld) continue;
                Customer.Serve(plate);
                Destroy(plate.gameObject); // l'assiette (et son contenu) part avec le client
                break;
            }
        }
    }
}
