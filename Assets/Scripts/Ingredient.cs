using UnityEngine;

public enum IngredientType { Dough = 0, Sauce = 1, Cheese = 2 }

// Un ingredient que l'on saisit a la souris (clic-glisser) puis que l'on lache.
// PHYSIQUE : Rigidbody (gravite), BoxCollider, Raycast souris, OnCollisionEnter (sol).
// A la fin du glisser, RecipeManager decide si l'ingredient est accepte sur la pizza.
[RequireComponent(typeof(Rigidbody))]
public class Ingredient : MonoBehaviour
{
    public IngredientType type;
    public float despawnDelayOnFloor = 3f;

    public bool Placed { get; set; }   // deja pose sur la pizza (ne bouge plus)

    // Mode bureau : glisser a la souris. Mode VR : desactive (XR Grab Interactable prend le relais).
    public bool mouseDrag = true;

    // Evenement envoye par le spawner quand un ingredient vient d'etre cree (utilise par XRBridge)
    public static event System.Action<Ingredient> Created;
    public static void NotifyCreated(Ingredient i) { Created?.Invoke(i); }

    private Rigidbody rb;
    private Camera cam;
    private bool dragging;
    private float dragHeight;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        cam = Camera.main;
    }

    void Update()
    {
        // Securite : tombe hors de la scene
        if (transform.position.y < -10f) { Destroy(gameObject); return; }

        if (!mouseDrag || GameSession.IsPaused || Placed) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        if (Inp.MouseDown && !dragging)
        {
            Ray ray = cam.ScreenPointToRay(Inp.MousePos);
            if (Physics.Raycast(ray, out RaycastHit hit, 50f) && hit.transform == transform)
                BeginDrag();
        }

        if (dragging)
        {
            // On deplace l'objet sur un plan horizontal a hauteur constante (intersection rayon / plan)
            Ray ray = cam.ScreenPointToRay(Inp.MousePos);
            Plane plane = new Plane(Vector3.up, new Vector3(0f, dragHeight, 0f));
            if (plane.Raycast(ray, out float d)) transform.position = ray.GetPoint(d);

            if (Inp.MouseUp || !Inp.MouseHeld) EndDrag();
        }
    }

    private void BeginDrag()
    {
        dragging = true;
        dragHeight = Mathf.Max(transform.position.y, 1.3f);
        rb.isKinematic = true;
    }

    private void EndDrag()
    {
        dragging = false;
        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;

        RecipeManager rm = RecipeManager.Instance;
        if (rm != null) rm.TryPlace(this);
    }

    // PHYSIQUE : un ingredient qui touche le sol disparait apres quelques secondes
    void OnCollisionEnter(Collision c)
    {
        if (c.gameObject.name == "Floor") Invoke(nameof(DestroySelf), despawnDelayOnFloor);
    }

    private void DestroySelf() { if (this != null && !Placed) Destroy(gameObject); }
}
