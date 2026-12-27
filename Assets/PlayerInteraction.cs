using UnityEngine;
using TMPro;

// Attach to the Player (or Main Camera) GameObject.
// E = pick up chicken / use station / drop.
public class PlayerInteraction : MonoBehaviour
{
    [Header("Reach")]
    public float reach = 3f;

    [Header("UI")]
    public TextMeshProUGUI promptText;   // "Press E to pick up" / station name
    public GameUI gameUI;                // drag the GameUI component here

    private GameObject _heldObject;
    private ChickenState _heldChicken;

    void Update()
    {
        UpdatePrompt();

        if (Input.GetKeyDown(KeyCode.E))
            HandleInteract();
    }

    void UpdatePrompt()
    {
        if (promptText == null) return;
        promptText.gameObject.SetActive(false);

        if (!TryGetLookHit(out RaycastHit hit)) return;

        if (_heldObject == null)
        {
            ChickenState chicken = hit.collider.GetComponentInParent<ChickenState>();
            if (chicken != null)
                Show($"Press E — Pick up [{chicken.stage} Chicken]");
        }
        else
        {
            CookingStation station = hit.collider.GetComponentInParent<CookingStation>();
            if (station != null)
                Show($"Press E — {GetStationAction(station.stationType)}");
            else
                Show("Press E — Drop");
        }
    }

    void HandleInteract()
    {
        if (GameManager.Instance != null && GameManager.Instance.GameOver) return;

        bool lookingAtSomething = TryGetLookHit(out RaycastHit hit);

        // Not holding anything: try to pick up a chicken
        if (_heldObject == null)
        {
            if (!lookingAtSomething) return;

            ChickenState chicken = hit.collider.GetComponentInParent<ChickenState>();
            if (chicken != null)
                PickUp(chicken.gameObject);

            return;
        }

        // Holding a chicken: use a station if we are looking at one
        if (lookingAtSomething)
        {
            CookingStation station = hit.collider.GetComponentInParent<CookingStation>();

            if (station != null && _heldChicken != null)
            {
                ChickenState chicken = _heldChicken;
                Drop();

                string result = station.ReceiveChicken(chicken);
                gameUI?.ShowStationFeedback(result, chicken);
                return;
            }
        }

        Drop();
    }

    bool TryGetLookHit(out RaycastHit hit)
    {
        Ray ray = Camera.main != null
            ? new Ray(Camera.main.transform.position, Camera.main.transform.forward)
            : new Ray(transform.position, transform.forward);

        return Physics.Raycast(ray, out hit, reach);
    }

    void PickUp(GameObject obj)
    {
        _heldObject = obj;
        _heldChicken = obj.GetComponent<ChickenState>();
        if (_heldChicken == null)
            _heldChicken = obj.GetComponentInParent<ChickenState>();

        Rigidbody rb = obj.GetComponent<Rigidbody>();
        if (rb == null) rb = obj.GetComponentInChildren<Rigidbody>();
        if (rb != null) rb.isKinematic = true;

        // a held item must never block the interaction ray
        foreach (Collider c in obj.GetComponentsInChildren<Collider>()) c.enabled = false;

        Transform cam = Camera.main != null ? Camera.main.transform : transform;
        obj.transform.SetParent(cam);
        obj.transform.localPosition = new Vector3(0.4f, -0.25f, 1.2f);
        obj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        gameUI?.SetTrackedChicken(_heldChicken);
    }

    void Drop()
    {
        if (_heldObject == null) return;

        Rigidbody rb = _heldObject.GetComponent<Rigidbody>();
        if (rb == null) rb = _heldObject.GetComponentInChildren<Rigidbody>();
        if (rb != null) rb.isKinematic = false;

        foreach (Collider c in _heldObject.GetComponentsInChildren<Collider>()) c.enabled = true;

        _heldObject.transform.SetParent(null);
        _heldObject = null;
        _heldChicken = null;

        gameUI?.SetTrackedChicken(null);
    }

    string GetStationAction(CookingStation.StationType type)
    {
        return type switch
        {
            CookingStation.StationType.FlourBowl       => "Dip in FLOUR",
            CookingStation.StationType.BreadcrumbsBowl => "Dip in BREADCRUMBS",
            CookingStation.StationType.DeepFryer       => "Drop in FRYER",
            CookingStation.StationType.KFCBucket       => "Put in KFC BUCKET",
            CookingStation.StationType.Trash           => "THROW AWAY",
            _                                          => "Use"
        };
    }

    void Show(string msg)
    {
        if (promptText == null) return;
        promptText.text = msg;
        promptText.gameObject.SetActive(true);
    }
}
