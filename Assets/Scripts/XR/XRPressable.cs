using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Un objet que l'on "appuie" avec un controleur (selection d'un XR Simple Interactable).
// Sert pour : les 3 bacs d'ingredients, la porte du four, le bouton CUIRE.
[RequireComponent(typeof(XRSimpleInteractable))]
public class XRPressable : MonoBehaviour
{
    public enum PressAction { SpawnDough, SpawnSauce, SpawnCheese, ToggleOvenDoor, Bake }

    public PressAction action;
    public float cooldown = 0.6f;

    private XRSimpleInteractable interactable;
    private float lastTime = -10f;

    void Awake() { interactable = GetComponent<XRSimpleInteractable>(); }
    void OnEnable() { interactable.selectEntered.AddListener(OnSelect); }
    void OnDisable() { interactable.selectEntered.RemoveListener(OnSelect); }

    private void OnSelect(SelectEnterEventArgs args)
    {
        if (Time.time - lastTime < cooldown) return;
        lastTime = Time.time;

        switch (action)
        {
            case PressAction.SpawnDough: Spawn(IngredientType.Dough); break;
            case PressAction.SpawnSauce: Spawn(IngredientType.Sauce); break;
            case PressAction.SpawnCheese: Spawn(IngredientType.Cheese); break;
            case PressAction.ToggleOvenDoor:
                OvenDoor d = FindAnyObjectByType<OvenDoor>();
                if (d != null) d.Toggle();
                break;
            case PressAction.Bake:
                OvenController o = FindAnyObjectByType<OvenController>();
                if (o != null) o.RequestBake();
                break;
        }
    }

    private void Spawn(IngredientType type)
    {
        IngredientSpawner sp = FindAnyObjectByType<IngredientSpawner>();
        if (sp != null) sp.SpawnAt(type, transform.position + Vector3.up * 0.3f);
    }
}
