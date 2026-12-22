using UnityEngine;

// Porte du four : s'ouvre / se ferme en douceur (Slerp).
// Clic souris sur la porte (Raycast) ou appel de SetOpen() par OvenController.
public class OvenDoor : MonoBehaviour
{
    public float openAngle = 90f; // angle d'ouverture (vers le bas)
    public float speed = 5f;

    private bool isOpen = false;
    private Quaternion closedRotation;
    private Quaternion openRotation;
    private Camera cam;

    public bool IsOpen => isOpen;

    void Start()
    {
        cam = Camera.main;
        closedRotation = transform.rotation;
        openRotation = Quaternion.Euler(transform.eulerAngles + new Vector3(openAngle, 0, 0));
    }

    public void SetOpen(bool open) { isOpen = open; }
    public void Toggle() { isOpen = !isOpen; }

    void Update()
    {
        // Clic sur la porte (la collision est sur un enfant du pivot -> on teste IsChildOf)
        if (!GameSession.IsPaused && Inp.MouseDown)
        {
            if (cam == null) cam = Camera.main;
            if (cam != null)
            {
                Ray ray = cam.ScreenPointToRay(Inp.MousePos);
                if (Physics.Raycast(ray, out RaycastHit hit, 50f) && hit.transform.IsChildOf(transform))
                    Toggle();
            }
        }

        Quaternion target = isOpen ? openRotation : closedRotation;
        transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * speed);
    }
}
