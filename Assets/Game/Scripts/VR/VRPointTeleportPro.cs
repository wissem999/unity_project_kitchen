using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace KitchenVR
{
    public class VRPointTeleportPro : MonoBehaviour
    {
        public float doubleClickWindow = 0.45f;
        public float maxDistance = 20f;
        public float minGroundNormalY = 0.55f;

        XRBaseInputInteractor interactor;
        IXRRayProvider rayProvider;
        XROrigin origin;
        TeleportationProvider provider;
        float lastClickTime = -10f;

        void Awake()
        {
            origin = GetComponentInParent<XROrigin>();
            provider = FindAnyObjectByType<TeleportationProvider>();

            XRBaseInputInteractor[] interactors = GetComponentsInChildren<XRBaseInputInteractor>(true);
            foreach (XRBaseInputInteractor candidate in interactors)
            {
                if (candidate is NearFarInteractor)
                {
                    interactor = candidate;
                    break;
                }
            }
            if (interactor == null)
            {
                foreach (XRBaseInputInteractor candidate in interactors)
                {
                    if (candidate is IXRRayProvider)
                    {
                        interactor = candidate;
                        break;
                    }
                }
            }
            if (interactor == null && interactors.Length > 0) interactor = interactors[0];
            rayProvider = interactor as IXRRayProvider;

            Debug.Log("TELE ready on " + name + " interactor=" + (interactor != null ? interactor.name : "none"));
        }

        void OnEnable()
        {
            if (interactor != null) interactor.selectEntered.AddListener(OnSelect);
        }

        void OnDisable()
        {
            if (interactor != null) interactor.selectEntered.RemoveListener(OnSelect);
        }

        void OnSelect(SelectEnterEventArgs args)
        {
            if (Time.time - lastClickTime > doubleClickWindow)
            {
                lastClickTime = Time.time;
                Debug.Log("TELE click 1");
                return;
            }
            lastClickTime = -10f;
            Debug.Log("TELE click 2");

            if (provider == null) provider = FindAnyObjectByType<TeleportationProvider>();
            if (provider == null || origin == null) { Debug.Log("TELE missing provider/origin"); return; }

            RaycastHit hit;
            if (!TryGetGroundPoint(out hit)) { Debug.Log("TELE no ground hit"); return; }

            provider.QueueTeleportRequest(new TeleportRequest
            {
                destinationPosition = hit.point,
                destinationRotation = Quaternion.Euler(0f, origin.transform.eulerAngles.y, 0f),
                matchOrientation = MatchOrientation.None,
                requestTime = Time.time
            });
            Debug.Log("TELE queued to " + hit.point);
        }

        bool TryGetGroundPoint(out RaycastHit hit)
        {
            hit = default;

            if (rayProvider != null)
            {
                Vector3 start = rayProvider.GetOrCreateRayOrigin().position;
                Vector3 end = rayProvider.rayEndPoint;
                Vector3 delta = end - start;
                if (delta.sqrMagnitude > 0.01f &&
                    Physics.Raycast(start, delta.normalized, out hit, Mathf.Min(delta.magnitude + 0.5f, maxDistance), ~0, QueryTriggerInteraction.Ignore) &&
                    IsGround(hit))
                    return true;
            }

            Camera main = Camera.main;
            if (main != null &&
                Physics.Raycast(main.transform.position, main.transform.forward, out hit, maxDistance, ~0, QueryTriggerInteraction.Ignore) &&
                IsGround(hit))
                return true;

            if (Physics.Raycast(transform.position, transform.forward, out hit, maxDistance, ~0, QueryTriggerInteraction.Ignore) &&
                IsGround(hit))
                return true;

            return false;
        }

        bool IsGround(RaycastHit hit)
        {
            if (hit.collider == null || hit.collider.isTrigger) return false;
            if (hit.distance < 0.4f) return false;
            return hit.normal.y >= minGroundNormalY;
        }
    }
}
