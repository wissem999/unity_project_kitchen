using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BurgerKitchen
{
    /// <summary>
    /// Plan B pour tester SANS casque : flèches = marcher, A/E non utilisés par le simulateur => on utilise
    /// les flèches gauche/droite + Maj droite pour tourner. S'ajoute tout seul à l'XR Origin au lancement.
    /// (Avec un vrai casque, rien ne change : le joystick des manettes fait le travail.)
    /// </summary>
    public class VRKeyboardFallback : MonoBehaviour
    {
        public float speed = 2f;
        public float turnSpeed = 90f;
        Transform cam;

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
            if (avatar != null && avatar.GetComponent<VRKeyboardFallback>() == null)
                avatar.gameObject.AddComponent<VRKeyboardFallback>();
        }

        void Start()
        {
            Camera c = GetComponentInChildren<Camera>();
            cam = c != null ? c.transform : transform;
        }

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current;
            if (k == null) return;
            float fwd = (k.upArrowKey.isPressed ? 1f : 0f) - (k.downArrowKey.isPressed ? 1f : 0f);
            float turn = (k.rightArrowKey.isPressed ? 1f : 0f) - (k.leftArrowKey.isPressed ? 1f : 0f);
#else
            float fwd = Input.GetKey(KeyCode.UpArrow) ? 1f : Input.GetKey(KeyCode.DownArrow) ? -1f : 0f;
            float turn = Input.GetKey(KeyCode.RightArrow) ? 1f : Input.GetKey(KeyCode.LeftArrow) ? -1f : 0f;
#endif
            // La marche suit la direction du regard (à plat) ; on déplace le RIG, jamais la caméra.
            Vector3 dir = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            transform.position += dir * (fwd * speed * Time.deltaTime);
            transform.Rotate(0f, turn * turnSpeed * Time.deltaTime, 0f);
        }
    }
}
