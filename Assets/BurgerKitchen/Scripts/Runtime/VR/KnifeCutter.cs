using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BurgerKitchen
{
    /// <summary>
    /// Découpe en VR : on tient le couteau (main) et on fait un coup de haut en bas sur un aliment posé sur la planche.
    /// Détection physique : vitesse de la pointe de la lame + recouvrement avec un Sliceable.
    /// </summary>
    public class KnifeCutter : MonoBehaviour
    {
        public Transform tip;
        public float minDownSpeed = 0.4f;
        public float hitRadius = 0.05f;
        public float cooldown = 0.4f;

        Grabbable grabbable;
        Knife knife;
        Vector3 lastTip;
        float timer;

        void Awake()
        {
            grabbable = GetComponent<Grabbable>();
            knife = GetComponent<Knife>();
        }

        void Start()
        {
            if (tip != null) lastTip = tip.position;
        }

        void Update()
        {
            if (tip == null || Time.deltaTime <= 0f) return;

            Vector3 velocity = (tip.position - lastTip) / Time.deltaTime;
            lastTip = tip.position;
            timer -= Time.deltaTime;

            // Uniquement quand une main VR tient le couteau, pendant un coup vers le bas.
            if (grabbable == null || !grabbable.IsHeldExternally) return;
            if (timer > 0f) return;

            // Plan B (simulateur) : touche F = coup de couteau sur l'aliment le plus proche de la lame.
            bool keyChop = false;
#if ENABLE_INPUT_SYSTEM
            keyChop = Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
#endif
            if (keyChop)
            {
                foreach (Collider c in Physics.OverlapSphere(tip.position, 0.35f, ~0, QueryTriggerInteraction.Ignore))
                {
                    Sliceable near = c.GetComponentInParent<Sliceable>();
                    if (near != null && near.OnBoard) { near.TryChop(knife); timer = cooldown; return; }
                }
                return;
            }

            if (velocity.y > -minDownSpeed) return;

            Collider[] hits = Physics.OverlapSphere(tip.position, hitRadius, ~0, QueryTriggerInteraction.Ignore);
            foreach (Collider c in hits)
            {
                Sliceable s = c.GetComponentInParent<Sliceable>();
                if (s != null && s.OnBoard)
                {
                    s.TryChop(knife);
                    timer = cooldown;
                    break;
                }
            }
        }
    }
}
