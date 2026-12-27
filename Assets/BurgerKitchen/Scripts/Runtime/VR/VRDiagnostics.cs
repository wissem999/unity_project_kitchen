using System.Text;
using UnityEngine;
using UnityEngine.XR;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BurgerKitchen
{
    /// <summary>
    /// Outil de diagnostic VR (AA4) : méthode "symptôme -> hypothèse -> cause -> correction -> vérification".
    /// - Au lancement : contrôle automatique des erreurs classiques (plusieurs caméras / AudioListener,
    ///   échelle du rig, absence de XR Interaction Manager, mode de suivi, sol...) -> avertissements dans la Console.
    /// - Touche F1 : panneau d'état en direct (suivi casque/manettes, hauteur de tête, objet tenu, FPS, ...).
    /// </summary>
    public class VRDiagnostics : MonoBehaviour
    {
        bool show;
        Transform head;
        float fps;
        GUIStyle style;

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
            VRAvatar avatar = Object.FindAnyObjectByType<VRAvatar>();
            if (avatar != null && avatar.GetComponent<VRDiagnostics>() == null)
                avatar.gameObject.AddComponent<VRDiagnostics>();
        }

        void Start()
        {
            Camera c = GetComponentInChildren<Camera>();
            head = c != null ? c.transform : null;
            RunChecks();
        }

        void RunChecks()
        {
            int problems = 0;

            int listeners = Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length;
            if (listeners != 1) { problems++; Debug.LogWarning("[Diag] " + listeners + " AudioListener actifs (il en faut 1) : sons doublés ou absents."); }

            int mainCams = 0;
            foreach (Camera cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (cam.enabled && cam.gameObject.activeInHierarchy && cam.CompareTag("MainCamera")) mainCams++;
            if (mainCams != 1) { problems++; Debug.LogWarning("[Diag] " + mainCams + " caméras MainCamera actives (il en faut 1) : vue ou suivi incohérent."); }

            if (transform.lossyScale != Vector3.one)
            { problems++; Debug.LogWarning("[Diag] L'XR Origin n'est pas à l'échelle (1,1,1) : le monde paraît trop grand ou trop petit. Ne jamais mettre à l'échelle le rig."); }

            System.Type mgr = null;
            foreach (System.Reflection.Assembly a in System.AppDomain.CurrentDomain.GetAssemblies())
                if (a.GetName().Name.StartsWith("Unity.XR")) { mgr = a.GetType("UnityEngine.XR.Interaction.Toolkit.XRInteractionManager"); if (mgr != null) break; }
            if (mgr != null && Object.FindAnyObjectByType(mgr) == null)
            { problems++; Debug.LogWarning("[Diag] Aucun XR Interaction Manager : rien ne sera saisissable."); }

            if (Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Length > 0)
            {
                foreach (Grabbable g in Object.FindObjectsByType<Grabbable>(FindObjectsSortMode.None))
                    if (g.GetComponent<Collider>() == null && g.GetComponentInChildren<Collider>() == null)
                    { problems++; Debug.LogWarning("[Diag] " + g.name + " n'a aucun Collider : impossible à saisir.", g); }
            }

            Debug.Log(problems == 0 ? "[Diag] Contrôle VR : aucun problème de configuration détecté." : "[Diag] Contrôle VR : " + problems + " problème(s) signalé(s) ci-dessus.");
        }

        void Update()
        {
            fps = Mathf.Lerp(fps, 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f), 0.1f);
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) show = !show;
#endif
        }

        void OnGUI()
        {
            if (!show) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 14, richText = true };
            }

            StringBuilder sb = new StringBuilder("<b>DIAGNOSTIC VR</b>  (F1 pour fermer)\n");
            sb.AppendLine("FPS : " + fps.ToString("0") + (fps < 72f ? "  <color=orange>(< 72 : risque d'inconfort en casque)</color>" : ""));

            UnityEngine.XR.InputDevice hmd = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.Head);
            sb.AppendLine("Casque détecté : " + (hmd.isValid ? "<color=lime>oui</color>" : "non (simulateur ?)"));
            sb.AppendLine("Manette G : " + (UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.LeftHand).isValid ? "ok" : "non") +
                          "   Manette D : " + (UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.RightHand).isValid ? "ok" : "non"));

            if (head != null)
            {
                sb.AppendLine("Position tête (monde) : " + head.position.ToString("F2"));
                sb.AppendLine("Hauteur tête / sol rig : " + (head.position.y - transform.position.y).ToString("F2") + " m");
                sb.AppendLine("Direction du regard : " + head.forward.ToString("F2"));
            }
            sb.AppendLine("Échelle du rig : " + transform.lossyScale.ToString("F2"));

            int held = 0; string heldNames = "";
            foreach (Grabbable g in Object.FindObjectsByType<Grabbable>(FindObjectsSortMode.None))
                if (g.IsHeld) { held++; heldNames += g.displayName + " "; }
            sb.AppendLine("Objets tenus : " + held + (held > 0 ? " (" + heldNames.Trim() + ")" : ""));

            Vector2 size = style.CalcSize(new GUIContent(sb.ToString()));
            GUI.Box(new Rect(10, 10, size.x + 16, size.y + 10), sb.ToString(), style);
        }
    }
}
