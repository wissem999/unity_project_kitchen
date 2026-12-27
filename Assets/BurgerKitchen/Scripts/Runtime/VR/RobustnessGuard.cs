using System.Collections.Generic;
using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>
    /// Robustesse (AA5.C4) : en VR on lâche, on jette, on rate. Ce garde-fou évite les parties bloquées :
    ///  - un objet qui tombe sous le sol ou sort de la pièce revient à sa position de départ ;
    ///  - un objet qui tombe sur le sol (hors de portée) n'est pas perdu : il est remis sur l'îlot de montage.
    /// Ajouté tout seul à la scène au lancement.
    /// </summary>
    public class RobustnessGuard : MonoBehaviour
    {
        public float killY = -1f;
        public float roomHalfX = 12f;
        public float roomMinZ = -9f, roomMaxZ = 12f;
        public Vector3 fallbackPoint = new Vector3(0.8f, 1.3f, -1f);

        readonly Dictionary<Grabbable, Vector3> home = new Dictionary<Grabbable, Vector3>();
        float next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void RegisterSceneHook()
        {
            AutoAttach();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            AutoAttach();
        }

        static void AutoAttach()
        {
            if (Object.FindAnyObjectByType<GameManager>() != null && Object.FindAnyObjectByType<RobustnessGuard>() == null)
                new GameObject("RobustnessGuard").AddComponent<RobustnessGuard>();
        }

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 0.5f;

            foreach (Grabbable g in Object.FindObjectsByType<Grabbable>(FindObjectsSortMode.None))
            {
                if (g == null || !g.enabled || g.IsHeld) continue;       // posé sur une assiette ou en main : on ne touche pas

                Vector3 p = g.transform.position;
                if (!home.ContainsKey(g)) home[g] = p.y > 0.3f ? p : fallbackPoint; // 1re position vue = "maison"

                bool lost = p.y < killY || Mathf.Abs(p.x) > roomHalfX || p.z < roomMinZ || p.z > roomMaxZ;
                if (!lost) continue;

                Rigidbody rb = g.Body;
                if (rb != null && !rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
                g.transform.position = home[g] + Vector3.up * 0.1f;
                GameEvents.RaiseMessage("Objet perdu : " + g.displayName + " est revenu sur le plan de travail", 2.5f);
            }
        }
    }
}
