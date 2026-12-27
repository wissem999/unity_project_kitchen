using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>
    /// Objet physique que le joueur peut prendre, poser et lancer.
    /// Deux façons d'être tenu :
    ///  - mode clavier/souris : Rigidbody kinematic + parenté au "HoldPoint" (Grab / Release) ;
    ///  - mode VR : c'est le XR Grab Interactable qui déplace l'objet ; le VRGrabBridge prévient
    ///    ce script avec SetHeldExternally(true/false).
    /// Les autres scripts (assiette, cuisson, service...) utilisent simplement IsHeld.
    /// </summary>
    public class Grabbable : MonoBehaviour
    {
        public string displayName = "Objet";
        [Tooltip("Position locale par rapport au HoldPoint quand l'objet est tenu")]
        public Vector3 holdLocalPosition = Vector3.zero;
        [Tooltip("Rotation locale (Euler) par rapport au HoldPoint quand l'objet est tenu")]
        public Vector3 holdLocalEuler = Vector3.zero;

        /// <summary>Tenu par le joueur (clavier ou VR).</summary>
        public bool IsHeld { get { return heldByPlayer || heldExternally; } }
        /// <summary>Tenu par une main VR (pas par un socket).</summary>
        public bool IsHeldExternally { get { return heldExternally; } }
        public Rigidbody Body { get; private set; }

        bool heldByPlayer;
        bool heldExternally;
        Collider[] myColliders;
        Collider[] ignoredColliders;

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            myColliders = GetComponentsInChildren<Collider>();
        }

        // ---------- Mode clavier / souris ----------
        public void Grab(Transform holdPoint, Collider[] playerColliders)
        {
            heldByPlayer = true;
            Body.isKinematic = true;
            transform.SetParent(holdPoint, true);

            // Pour que l'objet tenu ne pousse pas le joueur.
            ignoredColliders = playerColliders;
            SetIgnoredColliders(ignoredColliders, true);
        }

        public void Release(Vector3 velocityChange)
        {
            heldByPlayer = false;
            transform.SetParent(null, true);
            Body.isKinematic = false;
            SetIgnoredColliders(ignoredColliders, false);
            if (velocityChange != Vector3.zero)
                Body.AddForce(velocityChange, ForceMode.VelocityChange);
            Body.WakeUp();
        }

        // ---------- Mode VR (XR Grab Interactable) ----------
        public void SetHeldExternally(bool held)
        {
            heldExternally = held;
        }

        public void SetIgnoredColliders(Collider[] others, bool ignore)
        {
            if (others == null || myColliders == null) return;
            foreach (Collider mine in myColliders)
            {
                if (mine == null) continue;
                foreach (Collider other in others)
                {
                    if (other != null) Physics.IgnoreCollision(mine, other, ignore);
                }
            }
        }

        void Update()
        {
            if (!heldByPlayer) return;
            // Transformation géométrique : l'objet glisse en douceur vers la main.
            float k = 12f * Time.deltaTime;
            transform.localPosition = Vector3.Lerp(transform.localPosition, holdLocalPosition, k);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.Euler(holdLocalEuler), k);
        }
    }
}
