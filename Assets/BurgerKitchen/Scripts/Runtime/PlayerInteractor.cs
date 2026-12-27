using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>
    /// Interaction du joueur : raycast depuis la caméra, prendre / poser / lancer des objets,
    /// utiliser les objets fixes (E) et découper avec le couteau.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public Camera cam;
        public Transform holdPoint;
        public HUDController hud;
        public float reach = 3f;
        public float throwSpeed = 6f;

        Grabbable held;
        Collider[] myColliders;

        public bool HandEmpty { get { return held == null; } }

        void Awake()
        {
            myColliders = GetComponentsInChildren<Collider>();
            if (cam == null) cam = GetComponentInChildren<Camera>();
            if (holdPoint == null) holdPoint = cam.transform.Find("HoldPoint"); // recherche d'un enfant par nom
        }

        public bool TryGrab(Grabbable g)
        {
            if (held != null || g == null) return false;
            held = g;
            g.Grab(holdPoint, myColliders);
            return true;
        }

        void Update()
        {
            if (held != null && !held.IsHeld) held = null; // l'objet tenu a été détruit / posé ailleurs

            hud.SetHeld(held != null ? "En main : " + held.displayName : "");

            if (!FirstPersonController.CursorLocked)
            {
                hud.SetPrompt("");
                return;
            }

            RaycastHit hit;
            bool hasHit = RaycastIgnoringSelf(out hit);

            Grabbable gTarget = null;
            Interactable iTarget = null;
            Sliceable sTarget = null;
            Cookable cTarget = null;
            if (hasHit)
            {
                gTarget = hit.collider.GetComponentInParent<Grabbable>();
                if (gTarget != null && !gTarget.enabled) gTarget = null;
                iTarget = hit.collider.GetComponentInParent<Interactable>();
                sTarget = hit.collider.GetComponentInParent<Sliceable>();
                cTarget = hit.collider.GetComponentInParent<Cookable>();
            }

            Knife knife = held != null ? held.GetComponent<Knife>() : null;

            // ---------- Aide contextuelle ----------
            string prompt = "";
            if (knife != null && sTarget != null)
            {
                string targetName = gTarget != null ? gTarget.displayName : "l'ingrédient";
                prompt = "[E] Découper " + targetName + " (" + sTarget.Chops + "/" + sTarget.chopsRequired + ")";
            }
            else if (iTarget != null)
            {
                prompt = "[E] " + iTarget.GetPrompt();
            }
            else if (held != null)
            {
                prompt = "[Clic] Poser    [Clic droit] Lancer";
            }
            else if (gTarget != null)
            {
                prompt = "[Clic] Prendre " + gTarget.displayName;
                if (cTarget != null) prompt += " (" + cTarget.Describe() + ")";
            }
            hud.SetPrompt(prompt);

            // ---------- Entrées ----------
            if (InputShim.LeftClickDown)
            {
                if (held != null) Drop(hasHit, hit);
                else if (gTarget != null) TryGrab(gTarget);
            }

            if (InputShim.RightClickDown && held != null)
            {
                Grabbable g = held;
                held = null;
                g.Release(cam.transform.forward * throwSpeed);
            }

            if (InputShim.InteractDown)
            {
                if (knife != null && sTarget != null) sTarget.TryChop(knife);
                else if (iTarget != null) iTarget.Interact(this);
            }
        }

        void Drop(bool hasHit, RaycastHit hit)
        {
            Grabbable g = held;
            held = null;
            g.Release(Vector3.zero);

            // Si on vise une surface horizontale : on pose l'objet dessus, bien droit.
            if (hasHit && hit.normal.y > 0.6f)
            {
                g.transform.position = hit.point + Vector3.up * 0.05f;
                g.transform.rotation = Quaternion.Euler(0f, g.transform.eulerAngles.y, 0f);
            }
        }

        // Raycast qui ignore le joueur lui-même et l'objet qu'il tient.
        bool RaycastIgnoringSelf(out RaycastHit best)
        {
            best = default(RaycastHit);
            RaycastHit[] hits = Physics.RaycastAll(cam.transform.position, cam.transform.forward, reach, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            bool found = false;
            foreach (RaycastHit h in hits)
            {
                Transform t = h.collider.transform;
                if (t.IsChildOf(transform)) continue;
                if (held != null && t.IsChildOf(held.transform)) continue;
                if (h.distance < nearest)
                {
                    nearest = h.distance;
                    best = h;
                    found = true;
                }
            }
            return found;
        }
    }
}
