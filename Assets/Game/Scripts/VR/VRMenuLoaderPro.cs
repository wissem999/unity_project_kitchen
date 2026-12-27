using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class VRMenuLoaderPro : MonoBehaviour
{
    public string sceneName = "FriedChicken_VR";
    public Transform menuRoot;
    public float distance = 1.25f;

    void Awake()
    {
        if (menuRoot == null) menuRoot = transform;
        foreach (GraphicRaycaster raycaster in GetComponentsInChildren<GraphicRaycaster>(true))
            raycaster.ignoreReversedGraphics = false;
    }

    void LateUpdate()
    {
        PlaceInFrontOfPlayer();
    }

    void PlaceInFrontOfPlayer()
    {
        Camera cam = Camera.main;
        if (cam == null || menuRoot == null) return;

        Vector3 forward = cam.transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.01f)
        {
            forward = cam.transform.up;
            forward.y = 0f;
        }
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
        forward.Normalize();

        Vector3 pos = cam.transform.position + forward * distance;
        pos.y = cam.transform.position.y - 0.05f;
        menuRoot.SetPositionAndRotation(pos, Quaternion.LookRotation(forward, Vector3.up));
    }

    public void LoadGame()
    {
        if (KitchenLevelMenuManager.Instance != null)
        {
            KitchenLevelMenuManager.OpenMenu();
            return;
        }
        SceneManager.LoadScene(sceneName);
    }
}
