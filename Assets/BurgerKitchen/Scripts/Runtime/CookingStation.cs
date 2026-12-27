using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>
    /// Poste de cuisson (poêle sur plaque ou friteuse).
    /// Chauffe les Cookable du bon type qui se trouvent dans la zone, tant que le poste est allumé.
    /// </summary>
    public class CookingStation : MonoBehaviour
    {
        public string displayName = "Plaque";
        public CookStation stationType = CookStation.Pan;
        public BoxCollider zone;
        public bool isOn;

        [Header("Témoin visuel")]
        public Renderer indicator;
        public Material onMat, offMat;

        void Start()
        {
            Refresh();
        }

        public void Toggle()
        {
            isOn = !isOn;
            Refresh();
            GameEvents.RaiseMessage(displayName + (isOn ? " allumée" : " éteinte"));
        }

        void Refresh()
        {
            if (indicator != null) indicator.sharedMaterial = isOn ? onMat : offMat;
        }

        void FixedUpdate()
        {
            if (!isOn) return;

            foreach (Cookable c in Zone.Find<Cookable>(zone))
            {
                if (!c.enabled || c.station != stationType) continue;
                Grabbable g = c.GetComponent<Grabbable>();
                if (g != null && g.IsHeld) continue;
                c.AddHeat(Time.fixedDeltaTime);
            }
        }
    }
}
