using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Recette : Pate -> Sauce -> Fromage -> (four) -> Pizza prete.
// Responsabilite unique : suivre l'etat de la recette et prevenir les autres par EVENEMENTS C#.
public class RecipeManager : MonoBehaviour
{
    public static RecipeManager Instance { get; private set; }
    public static event Action OnPizzaAssembled; // pate + sauce + fromage poses
    public static event Action OnPizzaReady;     // pizza cuite

    public Text recipeText;
    public Transform plate;            // centre de la zone de montage (assiette)
    public float acceptRadius = 0.55f; // distance max horizontale pour poser un ingredient

    private int currentStep;
    private float stackHeight;         // hauteur cumulee de la pile sur l'assiette
    private readonly System.Collections.Generic.List<GameObject> placed = new System.Collections.Generic.List<GameObject>();

    public int CurrentStep => currentStep;
    public bool IsAssembled => currentStep == 3;
    public bool IsReady => currentStep == 4;

    void Awake() { Instance = this; }
    void Start() { SetText("Etape 1 : ajoutez la Pate (touche 1)"); }
    void OnDestroy() { if (Instance == this) Instance = null; }

    // Appelee par Ingredient a la fin d'un glisser-deposer
    public bool TryPlace(Ingredient ing)
    {
        if (plate == null || currentStep >= 3) return false;

        Vector3 p = ing.transform.position;
        Vector3 c = plate.position;
        bool overPlate = new Vector2(p.x - c.x, p.z - c.z).magnitude < acceptRadius && p.y < c.y + 1f;
        if (!overPlate) return false; // lache ailleurs : la physique s'en occupe

        if ((int)ing.type != currentStep)
        {
            SetText("Mauvais ordre ! Il faut : Pate, puis Sauce, puis Fromage");
            Destroy(ing.gameObject);
            return false;
        }

        // Accepte : on le pose proprement sur la pile
        float thickness = ing.transform.localScale.y;       // cylindre : hauteur = 2 * scale.y
        stackHeight += thickness;
        Rigidbody rb = ing.GetComponent<Rigidbody>();
        rb.isKinematic = true;
        ing.transform.position = new Vector3(c.x, c.y + stackHeight, c.z);
        stackHeight += thickness;
        ing.Placed = true;
        placed.Add(ing.gameObject);

        currentStep++;
        if (currentStep == 1) SetText("Etape 2 : ajoutez la Sauce (touche 2)");
        else if (currentStep == 2) SetText("Etape 3 : ajoutez le Fromage (touche 3)");
        else
        {
            SetText("Pizza assemblee ! Allez au four, ouvrez-le et cuisez-la");
            OnPizzaAssembled?.Invoke();
        }
        return true;
    }

    public void MarkBaked()
    {
        if (currentStep != 3) return;
        currentStep = 4;
        SetText("Pizza prete ! Un client l'attend au comptoir");
        OnPizzaReady?.Invoke();
    }

    public void ResetOrder(float delay) { StartCoroutine(ResetRoutine(delay)); }

    private IEnumerator ResetRoutine(float delay)
    {
        yield return new WaitForSeconds(delay);
        foreach (GameObject g in placed) if (g != null) Destroy(g);
        placed.Clear();
        stackHeight = 0f;
        currentStep = 0;
        SetText("Etape 1 : ajoutez la Pate (touche 1)");
    }

    private void SetText(string s) { if (recipeText != null) recipeText.text = s; }
}
