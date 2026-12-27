using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>
    /// Locomotion cohérente avec la physique : le joueur VR (XR Origin) ne peut pas traverser
    /// les murs ni les meubles. On teste une capsule à la position de la tête ; si elle touche
    /// un collider fixe, on revient à la dernière position valide du rig.
    /// </summary>
    public class VRBodyCollision : MonoBehaviour
    {
        public Transform cameraTransform;
        public float radius = 0.22f;

        Vector3 lastValid;
        bool hasValid;

        void LateUpdate()
        {
            if (cameraTransform == null) return;

            Vector3 feet = new Vector3(cameraTransform.position.x, transform.position.y, cameraTransform.position.z);
            Vector3 low = feet + Vector3.up * 0.35f;   // au-dessus du sol
            Vector3 high = feet + Vector3.up * 1.3f;   // sous la tête

            bool blocked = false;
            foreach (Collider c in Physics.OverlapCapsule(low, high, radius, ~0, QueryTriggerInteraction.Ignore))
            {
                if (c.attachedRigidbody != null) continue;        // objets physiques : pas bloquants
                if (c.transform.IsChildOf(transform)) continue;   // le rig lui-même
                blocked = true;
                break;
            }

            if (!blocked)
            {
                lastValid = transform.position;
                hasValid = true;
            }
            else if (hasValid)
            {
                transform.position = lastValid;
            }
        }
    }
}
