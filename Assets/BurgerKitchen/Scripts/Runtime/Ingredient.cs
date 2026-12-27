using UnityEngine;

namespace BurgerKitchen
{
    public enum IngredientType
    {
        BunBottom,   // pain du bas
        BunTop,      // pain du haut
        Patty,       // steak haché
        Tomato,      // tomate entière
        TomatoSlice, // rondelle de tomate
        Chili,       // piment entier
        ChiliSlice,  // rondelle de piment
        Potato,      // pomme de terre
        Fries        // frites (portion)
    }

    /// <summary>Identité d'un ingrédient (type, hauteur dans le burger, état de cuisson éventuel).</summary>
    public class Ingredient : MonoBehaviour
    {
        public IngredientType type;
        [Tooltip("Hauteur (m) occupée dans la pile du burger")]
        public float height = 0.03f;

        public bool OnPlate { get; set; }
        public Cookable cookable { get; private set; }

        void Awake()
        {
            cookable = GetComponent<Cookable>();
        }

        /// <summary>Peut-il faire partie de la pile du burger ?</summary>
        public bool IsStackable
        {
            get
            {
                return type == IngredientType.BunBottom || type == IngredientType.BunTop ||
                       type == IngredientType.Patty || type == IngredientType.TomatoSlice ||
                       type == IngredientType.ChiliSlice;
            }
        }
    }
}
