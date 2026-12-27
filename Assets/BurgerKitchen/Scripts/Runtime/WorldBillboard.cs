using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>Oriente un objet (bulle de commande) vers la caméra principale.</summary>
    public class WorldBillboard : MonoBehaviour
    {
        Transform cam;

        void LateUpdate()
        {
            if (cam == null)
            {
                if (Camera.main == null) return;
                cam = Camera.main.transform;
            }
            Vector3 away = transform.position - cam.position;
            if (away.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(away);
        }
    }
}
