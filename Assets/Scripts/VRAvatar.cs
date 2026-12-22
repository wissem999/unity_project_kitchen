using UnityEngine;

// Representation de l'utilisateur en VR : tete + torse + deux mains.
//  - la tete suit le casque (Camera.main), cachee a la camera du joueur (couche headLayer)
//  - le torse reste sous la tete et tourne avec elle (yaw)
//  - les mains suivent les controleurs "Left Controller" / "Right Controller" du XR Origin
public class VRAvatar : MonoBehaviour
{
    public int headLayer = 8;
    public Color skinColor = new Color(1f, 0.8f, 0.65f);
    public Color clothColor = Color.white;

    private Camera cam;
    private Transform headVis, torso, leftVis, rightVis;
    private Transform leftCtrl, rightCtrl;
    private float nextSearch;

    void Start()
    {
        headVis = Make(PrimitiveType.Sphere, "Head", new Vector3(0.22f, 0.26f, 0.24f), skinColor, headLayer);
        torso = Make(PrimitiveType.Capsule, "Torso", new Vector3(0.40f, 0.35f, 0.24f), clothColor, 0);
        leftVis = Make(PrimitiveType.Sphere, "LeftHand", Vector3.one * 0.09f, skinColor, 0);
        rightVis = Make(PrimitiveType.Sphere, "RightHand", Vector3.one * 0.09f, skinColor, 0);
        leftVis.gameObject.SetActive(false);
        rightVis.gameObject.SetActive(false);
    }

    private Transform Make(PrimitiveType type, string n, Vector3 scale, Color c, int layer)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = n;
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(transform, false);
        g.transform.localScale = scale;
        g.layer = layer;
        g.GetComponent<MeshRenderer>().material.color = c;
        return g.transform;
    }

    void LateUpdate()
    {
        if (cam == null)
        {
            cam = Camera.main;
            if (cam == null) return;
            cam.cullingMask &= ~(1 << headLayer);   // le joueur ne voit pas l'interieur de sa propre tete
        }

        if (Time.time > nextSearch && (leftCtrl == null || rightCtrl == null))
        {
            nextSearch = Time.time + 1f;
            FindControllers();
        }

        Transform head = cam.transform;
        headVis.position = head.position;
        headVis.rotation = head.rotation;

        Vector3 fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        if (fwd.sqrMagnitude < 0.001f) fwd = transform.forward;
        torso.position = head.position + Vector3.down * 0.52f;
        torso.rotation = Quaternion.LookRotation(fwd.normalized, Vector3.up);

        Follow(leftVis, leftCtrl);
        Follow(rightVis, rightCtrl);
    }

    private void Follow(Transform vis, Transform ctrl)
    {
        if (ctrl == null) return;
        if (!vis.gameObject.activeSelf) vis.gameObject.SetActive(true);
        vis.position = ctrl.position;
        vis.rotation = ctrl.rotation;
    }

    private void FindControllers()
    {
        if (cam == null) return;
        foreach (Transform t in cam.transform.root.GetComponentsInChildren<Transform>(true))
        {
            string n = t.name.ToLowerInvariant();
            if (leftCtrl == null && n.StartsWith("left") && n.Contains("controller")) leftCtrl = t;
            if (rightCtrl == null && n.StartsWith("right") && n.Contains("controller")) rightCtrl = t;
        }
    }
}
