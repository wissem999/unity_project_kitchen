using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace KitchenVR
{
    public class VRCameraHeightPro : MonoBehaviour
    {
        public float extraHeight = 0.3f;

        Transform cam;

        void LateUpdate()
        {
            if (cam == null)
            {
                Camera main = Camera.main;
                if (main == null) return;
                cam = main.transform;
            }
            cam.position += Vector3.up * extraHeight;
        }
    }
}
