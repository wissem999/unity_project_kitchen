using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// ANCRAGE / EMBOITEMENT : un XR Socket Interactor au centre de l'assiette.
// Quand un ingredient lache pres de l'assiette entre dans le socket :
//   1) on libere l'ingredient du socket, 2) RecipeManager verifie l'ordre et l'empile.
[RequireComponent(typeof(XRSocketInteractor))]
public class PlateSocket : MonoBehaviour
{
    private XRSocketInteractor socket;

    [Tooltip("Filet de securite : distance horizontale (m) a l'assiette pour accepter un ingredient lache")]
    public float fallbackRadius = 0.45f;
    private float nextCheck;

    void Awake() { socket = GetComponent<XRSocketInteractor>(); }

    // Filet de securite : si l'ingredient est lache pres de l'assiette mais que le socket
    // ne l'a pas capte (zone trop petite, couches, etc.), on le traite quand meme.
    void Update()
    {
        if (Time.time < nextCheck) return;
        nextCheck = Time.time + 0.2f;

        RecipeManager rm = RecipeManager.Instance;
        if (rm == null || rm.plate == null) return;
        Vector3 c = rm.plate.position;

        foreach (Ingredient ing in FindObjectsByType<Ingredient>(FindObjectsSortMode.None))
        {
            if (ing == null || ing.Placed) continue;
            XRGrabInteractable g = ing.GetComponent<XRGrabInteractable>();
            if (g == null || g.isSelected) continue;               // encore dans la main
            Vector3 p = ing.transform.position;
            float d = new Vector2(p.x - c.x, p.z - c.z).magnitude;
            if (d < fallbackRadius && p.y > c.y - 0.1f && p.y < c.y + 0.8f)
            {
                if (!rm.TryPlace(ing) && g != null) g.enabled = true;
            }
        }
    }
    void OnEnable() { socket.selectEntered.AddListener(OnSelectEntered); }
    void OnDisable() { socket.selectEntered.RemoveListener(OnSelectEntered); }

    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        StartCoroutine(Handle(args.interactableObject));
    }

    private IEnumerator Handle(IXRSelectInteractable interactable)
    {
        yield return null;   // on laisse le gestionnaire XR finir son traitement

        Transform t = interactable.transform;
        Ingredient ing = t != null ? t.GetComponent<Ingredient>() : null;
        if (ing == null) yield break;

        // Liberer l'objet du socket puis empecher une nouvelle saisie
        if (socket.interactionManager != null)
            socket.interactionManager.SelectExit(socket, interactable);
        XRGrabInteractable grab = t.GetComponent<XRGrabInteractable>();
        if (grab != null) grab.enabled = false;

        yield return null;

        RecipeManager rm = RecipeManager.Instance;
        if (rm == null) yield break;

        // Accepte -> empile sur la pizza ; sinon (mauvais ordre) RecipeManager le detruit
        bool ok = rm.TryPlace(ing);
        if (!ok && ing != null && grab != null)
            grab.enabled = true;   // pas au bon moment : l'ingredient reste saisissable
    }
}