using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace KitchenVR
{
    public class VRCameraHeightPro : MonoBehaviour
    {
        public float extraHeight = 1.45f;

        void Start()
        {
            var origin = GetComponent<Unity.XR.CoreUtils.XROrigin>();
            if (origin != null && origin.CameraFloorOffsetObject != null)
            {
                Vector3 p = origin.CameraFloorOffsetObject.transform.localPosition;
                if (p.y < extraHeight)
                {
                    p.y = extraHeight;
                    origin.CameraFloorOffsetObject.transform.localPosition = p;
                }
            }
        }
    }
}
