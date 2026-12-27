using System.Collections.Generic;
using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>
    /// Détection de collisions par volume (Physics.OverlapBox).
    /// Utilisé par les postes (planche, poêle, friteuse, assiette, passe-plat) :
    /// plus fiable que OnTriggerStay, qui ne s'appelle plus quand un Rigidbody s'endort.
    /// </summary>
    public static class Zone
    {
        /// <summary>Renvoie tous les composants de type T présents (sans doublon) dans la BoxCollider.</summary>
        public static List<T> Find<T>(BoxCollider box) where T : Component
        {
            List<T> result = new List<T>();
            if (box == null) return result;

            Transform t = box.transform;
            Vector3 s = t.lossyScale;
            Vector3 center = t.TransformPoint(box.center);
            Vector3 half = Vector3.Scale(box.size * 0.5f, new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)));

            Collider[] cols = Physics.OverlapBox(center, half, t.rotation, ~0, QueryTriggerInteraction.Ignore);
            foreach (Collider c in cols)
            {
                T comp = c.GetComponentInParent<T>();
                if (comp != null && !result.Contains(comp)) result.Add(comp);
            }
            return result;
        }
    }
}
