using UnityEngine;

namespace BurgerKitchen
{
    public enum CookStation { Pan, Fryer }
    public enum CookState { Raw, Cooked, Burnt }

    /// <summary>Aliment cuisible : cru -> cuit -> brûlé, en fonction du temps passé sur un poste actif.</summary>
    public class Cookable : MonoBehaviour
    {
        public CookStation station = CookStation.Pan;
        public float timeToCook = 10f;
        public float timeToBurn = 22f;

        public Renderer[] renderers;
        public Material rawMat, cookedMat, burntMat;

        public CookState State { get; private set; }
        public float Heat { get; private set; }
        public float Progress { get { return Mathf.Clamp01(Heat / timeToCook); } }

        public void AddHeat(float dt)
        {
            Heat += dt;
            CookState next = Heat >= timeToBurn ? CookState.Burnt : (Heat >= timeToCook ? CookState.Cooked : CookState.Raw);
            if (next == State) return;

            State = next;
            Apply();

            Grabbable g = GetComponent<Grabbable>();
            string n = g != null ? g.displayName : name;
            if (State == CookState.Cooked) GameEvents.RaiseMessage(n + " : cuit !");
            else if (State == CookState.Burnt) GameEvents.RaiseMessage(n + " : brûlé !");
        }

        void Apply()
        {
            Material m = State == CookState.Raw ? rawMat : (State == CookState.Cooked ? cookedMat : burntMat);
            if (m == null || renderers == null) return;
            foreach (Renderer r in renderers) if (r != null) r.sharedMaterial = m;
        }

        public string Describe()
        {
            switch (State)
            {
                case CookState.Cooked: return "cuit";
                case CookState.Burnt: return "brûlé";
                default: return "cru " + Mathf.RoundToInt(Progress * 100f) + "%";
            }
        }
    }
}
