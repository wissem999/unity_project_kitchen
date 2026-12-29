using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Unified VR Robustness Guard (AA4 / AA5.C4) active across all 4 kitchens.
/// Automatically detects dropped or thrown food/tools that fall under the floor or leave the kitchen
/// and safely returns them to the Prep Table so the player is never soft-locked.
/// </summary>
public class UnifiedVRRobustnessPro : MonoBehaviour
{
    public static UnifiedVRRobustnessPro Instance { get; private set; }
    public static int ItemsRecoveredCount { get; private set; }

    private Vector3 safeReturnPoint = new Vector3(-2.5f, 1.35f, 1.6f);
    private float nextCheckTime;
    private readonly Dictionary<int, Vector3> initialPositions = new Dictionary<int, Vector3>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("UnifiedVRRobustnessPro");
        DontDestroyOnLoad(go);
        go.AddComponent<UnifiedVRRobustnessPro>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        initialPositions.Clear();
        ResolveSafeReturnPoint();
        RecordInitialPositions();
    }

    private void ResolveSafeReturnPoint()
    {
        GameObject prepTable = GameObject.Find("Prep Table");
        if (prepTable != null)
        {
            Collider[] cols = prepTable.GetComponentsInChildren<Collider>();
            float bestTop = float.MinValue;
            Vector3 center = prepTable.transform.position;
            foreach (Collider c in cols)
            {
                if (c != null && c.bounds.size.x > 1.5f && c.bounds.max.y > bestTop)
                {
                    bestTop = c.bounds.max.y;
                    center = c.bounds.center;
                }
            }
            if (bestTop > float.MinValue)
            {
                safeReturnPoint = new Vector3(center.x, bestTop + 0.18f, center.z);
                return;
            }
        }
        safeReturnPoint = new Vector3(-2.5f, 1.25f, 1.6f);
    }

    private void RecordInitialPositions()
    {
        XRGrabInteractable[] grabs = FindObjectsByType<XRGrabInteractable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < grabs.Length; i++)
        {
            if (grabs[i] == null) continue;
            int id = grabs[i].GetInstanceID();
            if (!initialPositions.ContainsKey(id))
            {
                initialPositions[id] = grabs[i].transform.position;
            }
        }
    }

    private void Update()
    {
        if (Time.unscaledTime < nextCheckTime) return;
        nextCheckTime = Time.unscaledTime + 0.6f;

        if (SceneManager.GetActiveScene().name == KitchenLevelMenuManager.HubSceneName) return;

        XRGrabInteractable[] grabs = FindObjectsByType<XRGrabInteractable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < grabs.Length; i++)
        {
            XRGrabInteractable grab = grabs[i];
            if (grab == null || !grab.enabled || grab.isSelected) continue;

            Transform t = grab.transform;
            int id = grab.GetInstanceID();
            if (!initialPositions.ContainsKey(id))
                initialPositions[id] = t.position;

            Vector3 p = t.position;
            bool outOfBounds = p.y < 0.03f || p.y > 6.0f || Vector3.Distance(new Vector3(p.x, safeReturnPoint.y, p.z), safeReturnPoint) > 14f;
            if (!outOfBounds) continue;

            UnifiedDishItemPro dish = grab.GetComponent<UnifiedDishItemPro>();
            if (dish != null)
            {
                if (dish.consumed) continue;
                dish.ResetToHome();
            }
            else
            {
                Vector3 dest = initialPositions.TryGetValue(id, out Vector3 home) && home.y > 0.2f
                    ? home + Vector3.up * 0.12f
                    : safeReturnPoint;
                Rigidbody rb = grab.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                t.position = dest;
            }

            ItemsRecoveredCount++;
            Debug.Log("[UnifiedVRRobustness] Returned dropped item to counter: " + grab.name);
        }
    }
}
