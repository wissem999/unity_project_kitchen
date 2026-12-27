using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>Déplacement + regard à la première personne (placeholder du joueur VR).</summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        public Transform cameraTransform;
        public float walkSpeed = 3.2f;
        public float sprintSpeed = 5f;
        public float lookSensitivity = 1f;
        public float gravity = -20f;

        public static bool CursorLocked { get; private set; }

        CharacterController cc;
        float pitch;
        float verticalSpeed;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
        }

        void Start()
        {
            SetCursorLocked(true);
        }

        void SetCursorLocked(bool locked)
        {
            CursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void Update()
        {
            if (InputShim.EscapeDown) SetCursorLocked(!CursorLocked);
            if (!CursorLocked)
            {
                if (InputShim.LeftClickDown) SetCursorLocked(true);
                return;
            }

            // Regard : rotation du corps (yaw) + de la caméra (pitch)
            Vector2 look = InputShim.Look * lookSensitivity;
            transform.Rotate(0f, look.x, 0f);
            pitch = Mathf.Clamp(pitch - look.y, -80f, 80f);
            cameraTransform.localEulerAngles = new Vector3(pitch, 0f, 0f);

            // Déplacement
            Vector2 m = InputShim.Move;
            Vector3 dir = transform.right * m.x + transform.forward * m.y;
            dir = Vector3.ClampMagnitude(dir, 1f) * (InputShim.Sprint ? sprintSpeed : walkSpeed);

            if (cc.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
            verticalSpeed += gravity * Time.deltaTime;
            dir.y = verticalSpeed;

            cc.Move(dir * Time.deltaTime);
        }
    }
}
