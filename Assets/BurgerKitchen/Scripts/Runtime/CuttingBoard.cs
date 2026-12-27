using System.Collections.Generic;
using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>Planche à découper : signale aux Sliceable posés dessus qu'ils peuvent être découpés.</summary>
    public class CuttingBoard : MonoBehaviour
    {
        public BoxCollider zone;
        List<Sliceable> previous = new List<Sliceable>();

        void FixedUpdate()
        {
            List<Sliceable> now = Zone.Find<Sliceable>(zone);

            foreach (Sliceable s in previous)
                if (s != null && !now.Contains(s)) s.OnBoard = false;

            foreach (Sliceable s in now)
            {
                Grabbable g = s.GetComponent<Grabbable>();
                s.OnBoard = g == null || !g.IsHeld;
            }
            previous = now;
        }
    }
}
