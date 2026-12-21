using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class CustomerServeSocketPro : MonoBehaviour
{
    public CustomerPro customer;

    Transform bucketHomeParent;
    Vector3 bucketHomePosition;
    Quaternion bucketHomeRotation;
    readonly HashSet<BucketPro> attempted = new HashSet<BucketPro>();

    void Awake()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
        if (customer == null) customer = GetComponentInParent<CustomerPro>();

        BucketPro bucket = FindBucket();
        if (bucket != null)
        {
            bucketHomeParent = bucket.transform.parent;
            bucketHomePosition = bucket.transform.position;
            bucketHomeRotation = bucket.transform.rotation;
        }
    }

    static BucketPro FindBucket()
    {
        BucketPro[] all = FindObjectsByType<BucketPro>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        return all.Length > 0 ? all[0] : null;
    }

    void OnTriggerEnter(Collider other) => Attempt(other);
    void OnTriggerStay(Collider other) => Attempt(other);

    void OnTriggerExit(Collider other)
    {
        BucketPro bucket = other.GetComponentInParent<BucketPro>();
        if (bucket != null) attempted.Remove(bucket);
    }

    void Attempt(Collider other)
    {
        if (customer == null) return;
        BucketPro bucket = other.GetComponentInParent<BucketPro>();
        if (bucket == null) return;
        if (attempted.Contains(bucket)) return;
        if (bucket.Count <= 0) return;

        var grab = bucket.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        if (grab != null && grab.isSelected) return;

        GameManagerPro manager = GameManagerPro.Instance;
        if (manager == null) return;

        if (manager.TryServeBucket())
        {
            attempted.Add(bucket);
            SendBucketHome(bucket);
        }
        else
        {
            attempted.Add(bucket);
        }
    }

    void SendBucketHome(BucketPro bucket)
    {
        if (bucket == null) return;
        Rigidbody body = bucket.GetComponent<Rigidbody>();
        if (body != null)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        if (bucketHomeParent != null)
        {
            bucket.transform.SetParent(bucketHomeParent, false);
            bucket.transform.position = bucketHomePosition;
            bucket.transform.rotation = bucketHomeRotation;
        }
        else
        {
            bucket.transform.position = bucketHomePosition;
            bucket.transform.rotation = bucketHomeRotation;
        }
        if (body != null)
        {
            body.position = bucketHomePosition;
            body.rotation = bucketHomeRotation;
        }
    }
}
