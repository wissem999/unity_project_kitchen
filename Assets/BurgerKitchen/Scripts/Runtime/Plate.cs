using System.Collections.Generic;
using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>
    /// Assiette : empile automatiquement les ingrédients déposés dans sa zone (dans l'ordre),
    /// et place les frites sur le côté.
    /// Règles : le 1er élément doit être le pain du bas ; rien ne s'ajoute après le pain du haut.
    /// </summary>
    public class Plate : MonoBehaviour
    {
        public BoxCollider zone;
        public Transform stackRoot;
        public Transform friesAnchor;

        public List<Ingredient> Items { get; private set; }
        public Ingredient Fries { get; private set; }
        public Grabbable Grab { get; private set; }

        float stackY;

        void Awake()
        {
            Items = new List<Ingredient>();
            Grab = GetComponent<Grabbable>();
        }

        void FixedUpdate()
        {
            foreach (Ingredient ing in Zone.Find<Ingredient>(zone))
                TryAdd(ing);
        }

        public bool CanStack(Ingredient ing)
        {
            if (!ing.IsStackable) return false;
            if (Items.Count == 0) return ing.type == IngredientType.BunBottom;
            if (Items[Items.Count - 1].type == IngredientType.BunTop) return false; // burger déjà fermé
            if (ing.type == IngredientType.BunBottom) return false;
            return true;
        }

        bool TryAdd(Ingredient ing)
        {
            if (ing.OnPlate) return false;
            Grabbable g = ing.GetComponent<Grabbable>();
            if (g != null && g.IsHeld) return false;

            if (ing.type == IngredientType.Fries)
            {
                if (Fries != null) return false;
                Attach(ing, friesAnchor, 0f, ing.height);
                Fries = ing;
                return true;
            }

            if (!CanStack(ing)) return false;

            Attach(ing, stackRoot, stackY, ing.height);
            stackY += ing.height;
            Items.Add(ing);
            return true;
        }

        void Attach(Ingredient ing, Transform anchor, float y, float h)
        {
            ing.OnPlate = true;

            Grabbable g = ing.GetComponent<Grabbable>();
            if (g != null)
            {
                g.enabled = false;
                if (g.Body != null) g.Body.isKinematic = true;
            }
            Rigidbody rb = ing.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;

            foreach (Collider c in ing.GetComponentsInChildren<Collider>()) c.enabled = false;

            ing.transform.SetParent(anchor, false);
            ing.transform.localPosition = new Vector3(0f, y + h * 0.5f, 0f);
            ing.transform.localRotation = Quaternion.Euler(0f, Random.Range(-12f, 12f), 0f);
        }
    }
}
