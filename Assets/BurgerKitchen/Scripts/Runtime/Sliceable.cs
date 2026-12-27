using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>
    /// Ingrédient découpable au couteau (tomate, piment, pomme de terre).
    /// Doit être posé sur la planche à découper. Après N coups : Instantiate des morceaux + Destroy de l'original.
    /// </summary>
    public class Sliceable : MonoBehaviour
    {
        public GameObject slicePrefab;
        public int sliceCount = 4;
        public int chopsRequired = 3;
        public float spread = 0.045f;

        public bool OnBoard { get; set; }
        public int Chops { get; private set; }

        public bool TryChop(Knife knife)
        {
            if (!OnBoard)
            {
                GameEvents.RaiseMessage("Pose-le d'abord sur la planche à découper");
                return false;
            }

            Chops++;
            if (knife != null) knife.PlayChop();
            StartCoroutine(Squash());

            if (Chops >= chopsRequired)
            {
                Slice();
            }
            else
            {
                GameEvents.RaiseMessage("Découpe " + Chops + "/" + chopsRequired);
            }
            return true;
        }

        void Slice()
        {
            for (int i = 0; i < sliceCount; i++)
            {
                float offset = (i - (sliceCount - 1) * 0.5f) * spread;
                Vector3 pos = transform.position + transform.right * offset + Vector3.up * 0.01f;
                Instantiate(slicePrefab, pos, transform.rotation);
            }
            Destroy(gameObject);
        }

        // Petite animation de "coup" : transformation d'échelle.
        System.Collections.IEnumerator Squash()
        {
            Vector3 baseScale = transform.localScale;
            transform.localScale = new Vector3(baseScale.x, baseScale.y * 0.85f, baseScale.z);
            yield return new WaitForSeconds(0.08f);
            if (this != null) transform.localScale = baseScale;
        }
    }
}
