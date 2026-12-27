using UnityEngine;

// Chef : deplacement PHYSIQUE (Rigidbody) a la premiere personne.
// WASD = avancer/reculer/decaler, Q/E = tourner, Espace = sauter.
// Placé sur l'objet "Chef" (Rigidbody + CapsuleCollider). La camera est son enfant.
[RequireComponent(typeof(Rigidbody))]
public class ChefController : MonoBehaviour
{
    public float moveSpeed = 4f;
    public float turnSpeed = 90f;
    public float jumpSpeed = 5f;

    private Rigidbody rb;
    private float turnInput;
    private Vector3 moveInput;
    private bool jumpRequested;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    // Les ENTREES se lisent dans Update...
    void Update()
    {
        if (GameSession.IsPaused) { moveInput = Vector3.zero; turnInput = 0f; return; }

        float x = (Inp.GetKey(KeyCode.D) ? 1f : 0f) - (Inp.GetKey(KeyCode.A) ? 1f : 0f);
        float z = (Inp.GetKey(KeyCode.W) ? 1f : 0f) - (Inp.GetKey(KeyCode.S) ? 1f : 0f);
        moveInput = new Vector3(x, 0f, z).normalized;
        turnInput = (Inp.GetKey(KeyCode.E) ? 1f : 0f) - (Inp.GetKey(KeyCode.Q) ? 1f : 0f);
        if (Inp.GetKeyDown(KeyCode.Space)) jumpRequested = true;
    }

    // ...et la PHYSIQUE s'applique dans FixedUpdate.
    void FixedUpdate()
    {
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, turnInput * turnSpeed * Time.fixedDeltaTime, 0f));

        Vector3 dir = transform.TransformDirection(moveInput) * moveSpeed;
        Vector3 v = rb.linearVelocity;
        rb.linearVelocity = new Vector3(dir.x, v.y, dir.z);

        if (jumpRequested && IsGrounded())
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, jumpSpeed, rb.linearVelocity.z);
        jumpRequested = false;
    }

    private bool IsGrounded()
    {
        return Physics.Raycast(transform.position, Vector3.down, 1.1f);
    }
}
