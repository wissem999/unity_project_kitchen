using System.Collections.Generic;
using UnityEngine;

namespace BurgerKitchen
{
    public struct OrderResult
    {
        public int points;
        public int maxPoints;
        public string feedback;
        public bool IsPerfect { get { return points == maxPoints; } }
    }

    /// <summary>Commande d'un client : burger (pain + steak cuit) + options tomate / piment / frites.</summary>
    public class Order
    {
        public bool tomato;
        public bool chili;
        public bool fries;

        public static Order CreateRandom()
        {
            return new Order
            {
                tomato = Random.value < 0.7f,
                chili = Random.value < 0.5f,
                fries = Random.value < 0.6f
            };
        }

        public string Describe()
        {
            List<string> parts = new List<string>();
            parts.Add(tomato ? "avec tomate" : "sans tomate");
            parts.Add(chili ? "avec piment" : "sans piment");
            parts.Add(fries ? "+ frites" : "sans frites");
            return "BURGER\n" + string.Join(", ", parts);
        }

        public OrderResult Evaluate(Plate plate)
        {
            OrderResult r = new OrderResult();
            r.maxPoints = 120;

            List<Ingredient> items = plate.Items;
            if (items.Count == 0 && plate.Fries == null)
            {
                r.feedback = "assiette vide";
                return r;
            }

            List<string> problems = new List<string>();
            int pts = 0;

            // Structure du burger
            if (items.Count > 0 && items[0].type == IngredientType.BunBottom) pts += 20; else problems.Add("pain du bas manquant");
            if (items.Count > 0 && items[items.Count - 1].type == IngredientType.BunTop) pts += 20; else problems.Add("burger pas fermé");

            int patties = 0, cookedPatties = 0, tomatoSlices = 0, chiliSlices = 0;
            foreach (Ingredient it in items)
            {
                switch (it.type)
                {
                    case IngredientType.Patty:
                        patties++;
                        if (it.cookable != null && it.cookable.State == CookState.Cooked) cookedPatties++;
                        break;
                    case IngredientType.TomatoSlice: tomatoSlices++; break;
                    case IngredientType.ChiliSlice: chiliSlices++; break;
                }
            }

            // Viande
            if (patties == 0) problems.Add("pas de viande");
            else if (cookedPatties == 0) { pts += 8; problems.Add("viande mal cuite"); }
            else { pts += 30; if (patties > 1) { pts -= 10; problems.Add("trop de steaks"); } }

            // Options
            if (tomato == (tomatoSlices > 0)) pts += 15; else problems.Add(tomato ? "tomate manquante" : "tomate non demandée");
            if (chili == (chiliSlices > 0)) pts += 15; else problems.Add(chili ? "piment manquant" : "piment non demandé");

            bool hasFries = plate.Fries != null;
            if (fries == hasFries)
            {
                if (!hasFries) pts += 20;
                else if (plate.Fries.cookable != null && plate.Fries.cookable.State == CookState.Cooked) pts += 20;
                else { pts += 8; problems.Add("frites mal cuites"); }
            }
            else problems.Add(fries ? "frites manquantes" : "frites non demandées");

            r.points = Mathf.Max(0, pts);
            r.feedback = problems.Count == 0 ? "parfait !" : string.Join(", ", problems);
            return r;
        }
    }
}
