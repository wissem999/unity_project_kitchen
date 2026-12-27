using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BurgerKitchen
{
    /// <summary>
    /// Confort VR (le mal des simulateurs vient d'un conflit entre ce que voient les yeux et ce que ressent l'oreille interne).
    /// 1) Vignettage "tunnel" : pendant la marche ou la rotation, les bords de la vue s'assombrissent
    ///    (le champ de vision périphérique est celui qui perçoit le plus le mouvement).
    /// 2) Rotation par crans (snap turn) ou continue : touche B (simulateur) pour comparer.
    /// 3) Vitesse de marche limitée (2 m/s) : réglable.
    /// Ajouté automatiquement à l'XR Origin au lancement.
    /// </summary>
    public class VRComfort : MonoBehaviour
    {
        public bool vignetteEnabled = true;
        public bool snapTurn = true;
        [Range(0f, 1f)] public float maxVignette = 0.85f;
        public float fullEffectSpeed = 1.8f;      // m/s (ou 90°/s pour la rotation) = effet maximal
        public float smoothing = 6f;

        Transform cam;
        Material vignetteMat;
        Vector3 lastPos;
        float lastYaw;
        float strength;
        readonly List<Behaviour> snapProviders = new List<Behaviour>();
        readonly List<Behaviour> continuousTurnProviders = new List<Behaviour>();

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
            if (avatar != null && avatar.GetComponent<VRComfort>() == null)
                avatar.gameObject.AddComponent<VRComfort>();
        }

        void Start()
        {
            Camera c = GetComponentInChildren<Camera>();
            if (c == null) { enabled = false; return; }
            cam = c.transform;
            lastPos = transform.position;
            lastYaw = transform.eulerAngles.y;
            BuildVignette();

            // Fournisseurs de rotation des Starter Assets (trouvés par nom : indépendant de la version de XRI).
            foreach (MonoBehaviour mb in GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null) continue;
                string n = mb.GetType().Name;
                if (n == "SnapTurnProvider") snapProviders.Add(mb);
                else if (n == "ContinuousTurnProvider") continuousTurnProviders.Add(mb);
            }
            ApplyTurnMode();
        }

        void BuildVignette()
        {
            // Texture radiale : transparente au centre, opaque sur les bords.
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    tex.SetPixel(x, y, new Color(0f, 0f, 0f, Mathf.SmoothStep(0.35f, 1.05f, d)));
                }
            tex.Apply();

            Shader sh = Shader.Find("Sprites/Default");
            if (sh == null) { Debug.LogWarning("[VRComfort] Shader Sprites/Default introuvable : pas de vignettage."); return; }
            vignetteMat = new Material(sh) { mainTexture = tex, color = new Color(1f, 1f, 1f, 0f), renderQueue = 4000 };

            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "ComfortVignette";
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(cam, false);
            q.transform.localPosition = new Vector3(0f, 0f, 0.12f);
            q.transform.localScale = new Vector3(0.5f, 0.5f, 1f);   // plus grand que le champ de vision à 12 cm
            MeshRenderer r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = vignetteMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current;
            if (k != null)
            {
                if (k.vKey.wasPressedThisFrame) { vignetteEnabled = !vignetteEnabled; Say("Vignettage confort : " + (vignetteEnabled ? "ON" : "OFF")); }
                if (k.bKey.wasPressedThisFrame) { snapTurn = !snapTurn; ApplyTurnMode(); Say("Rotation : " + (snapTurn ? "par crans (snap)" : "continue")); }
            }
#endif
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            float speed = Vector3.ProjectOnPlane(transform.position - lastPos, Vector3.up).magnitude / dt;
            float yawRate = Mathf.Abs(Mathf.DeltaAngle(lastYaw, transform.eulerAngles.y)) / dt;
            lastPos = transform.position;
            lastYaw = transform.eulerAngles.y;

            // Le snap turn est instantané (pas de mouvement continu) : on ne l'assombrit pas.
            float rotFactor = snapTurn ? 0f : Mathf.Clamp01(yawRate / 90f);
            float target = vignetteEnabled ? Mathf.Clamp01(Mathf.Max(speed / fullEffectSpeed, rotFactor)) * maxVignette : 0f;
            strength = Mathf.Lerp(strength, target, smoothing * dt);

            if (vignetteMat != null) vignetteMat.color = new Color(1f, 1f, 1f, strength);
        }

        void ApplyTurnMode()
        {
            foreach (Behaviour b in snapProviders) if (b != null) b.enabled = snapTurn;
            foreach (Behaviour b in continuousTurnProviders) if (b != null) b.enabled = !snapTurn;
        }

        static void Say(string msg)
        {
            GameEvents.RaiseMessage(msg, 2.5f);
            Debug.Log("[VRComfort] " + msg);
        }
    }
}
