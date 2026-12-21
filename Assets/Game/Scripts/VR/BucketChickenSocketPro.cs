using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class BucketChickenSocketPro : MonoBehaviour
{
    public BucketPro bucket;

    readonly HashSet<ChickenPro> attempted = new HashSet<ChickenPro>();

    void Reset()
    {
        bucket = GetComponentInParent<BucketPro>();
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    void Awake()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
        if (bucket == null) bucket = GetComponentInParent<BucketPro>();
    }

    void OnTriggerEnter(Collider other) => Attempt(other);
    void OnTriggerStay(Collider other) => Attempt(other);

    void OnTriggerExit(Collider other)
    {
        ChickenPro chicken = other.GetComponentInParent<ChickenPro>();
        if (chicken != null) attempted.Remove(chicken);
    }

    void Attempt(Collider other)
    {
        if (bucket == null) return;
        ChickenPro chicken = other.GetComponentInParent<ChickenPro>();
        if (chicken == null) return;
        if (attempted.Contains(chicken)) return;

        ChickenGrabBridgePro bridge = chicken.GetComponent<ChickenGrabBridgePro>();
        if (bridge != null && bridge.IsHeld) return;

        if (bucket.TryAddChicken(chicken, out string message))
        {
            attempted.Add(chicken);
            if (bridge != null) bridge.Consume();
        }
        else if (!string.IsNullOrEmpty(message))
        {
            attempted.Add(chicken);
            GameManagerPro.Instance?.Notify(message);
        }
        else
        {
            attempted.Add(chicken);
        }
    }
}
