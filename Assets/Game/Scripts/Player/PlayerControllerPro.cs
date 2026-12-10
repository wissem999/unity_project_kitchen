using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerControllerPro : MonoBehaviour
{
    // Matched to the character clips: normal movement uses the walk cycle (2 m/s),
    // hold Shift for the run cycle (6 m/s). Faster than this and the feet just slide.
    public float walkSpeed = 2f;
    public float sprintSpeed = 6f;
    public float jumpHeight = 1.1f;
    public float mouseSensitivity = 2.2f;
    public Transform cameraPivot;
    public float gravity = -18f;
    public bool IsThirdPerson => view != ViewMode.FirstPerson;
    public bool IsFaceView => view == ViewMode.Face;

    public enum ViewMode { FirstPerson, ThirdPerson, Face }

    float pitch = 0f;
    float verticalVelocity = 0f;
    CharacterController controller;
    Camera viewCamera;
    ChefPro chef;
    PlayerInteractorPro interactor;
    ViewMode view = ViewMode.FirstPerson;
    ViewMode normalView = ViewMode.FirstPerson;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        gameObject.layer = 2;
        if (GetComponent<ChefPro>() == null) gameObject.AddComponent<ChefPro>();
        chef = GetComponent<ChefPro>();
        if (cameraPivot != null) viewCamera = cameraPivot.GetComponentInChildren<Camera>(true);
    }

    void Start()
    {
        LockCursor(true);
        interactor = GetComponent<PlayerInteractorPro>();
        ApplyView();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            GameUIPro.Instance?.TogglePause();
            return;
        }

        if (Time.timeScale <= 0f) return;

        if (Input.GetKeyDown(KeyCode.V))
        {
            normalView = view == ViewMode.ThirdPerson ? ViewMode.FirstPerson : ViewMode.ThirdPerson;
            view = normalView;
            ApplyView();
        }

        if (Input.GetKeyDown(KeyCode.C))
        {
            if (view == ViewMode.Face)
            {
                view = normalView;
            }
            else
            {
                normalView = view;
                view = ViewMode.Face;
            }
            ApplyView();
        }

        float mx = Input.GetAxis("Mouse X") * mouseSensitivity;
        float my = Input.GetAxis("Mouse Y") * mouseSensitivity;

        // The face camera looks back at the player, so only its pitch axis needs mirroring.
        // Yaw is left alone so mouse-right still turns the view right, like first person.
        if (view == ViewMode.Face)
            my = -my;

        transform.Rotate(Vector3.up * mx);
        pitch = Mathf.Clamp(pitch - my, -80f, 80f);
        if (cameraPivot != null)
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);

        float x = Input.GetAxisRaw("Horizontal");
        float z = Input.GetAxisRaw("Vertical");
        Vector3 move = transform.right * x + transform.forward * z;
        if (move.sqrMagnitude > 1f) move.Normalize();

        bool sprinting = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        float speed = sprinting ? sprintSpeed : walkSpeed;

        if (controller.isGrounded)
        {
            verticalVelocity = -2f;
            if (Input.GetKeyDown(KeyCode.Space))
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }

        Vector3 velocity = move * speed + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);
    }

    void ApplyView()
    {
        if (viewCamera != null)
        {
            switch (view)
            {
                case ViewMode.ThirdPerson:
                    viewCamera.transform.localPosition = new Vector3(0.62f, 0.6f, -2.4f);
                    viewCamera.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
                    break;

                case ViewMode.Face:
                    // Camera in front of the elf, turned around to look back at his face.
                    viewCamera.transform.localPosition = new Vector3(0.3f, 0.12f, 1.9f);
                    viewCamera.transform.localRotation = Quaternion.Euler(6f, 180f, 0f);
                    break;

                default:
                    viewCamera.transform.localPosition = Vector3.zero;
                    viewCamera.transform.localRotation = Quaternion.identity;
                    break;
            }
        }
        // The centre crosshair only makes sense when aiming, so hide it while admiring yourself.
        GameUIPro.Instance?.SetCrosshairVisible(view != ViewMode.Face);
        if (chef != null) chef.SetVisible(view != ViewMode.FirstPerson);
        if (interactor != null && interactor.holdPoint != null)
            interactor.holdPoint.localPosition = view != ViewMode.FirstPerson ? new Vector3(-0.27f, -0.7f, 2.66f) : Vector3.zero;
    }

    public static void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
