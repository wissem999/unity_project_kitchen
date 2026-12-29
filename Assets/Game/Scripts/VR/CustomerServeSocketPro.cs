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

        GameManagerPro manager = GameManagerPro.Instance;
        if (manager == null) return;

        // Check for Unified Pizza or Burger finished dish first
        UnifiedDishItemPro dishItem = other.GetComponentInParent<UnifiedDishItemPro>();
        if (dishItem != null && !dishItem.consumed)
        {
            if (dishItem.IsHeld) return;
            if (dishItem.kind == DishItemKind.BakedPizza)
            {
                if (manager.TryServeDish(dishItem.gameObject, "Baked Pizza"))
                    dishItem.MarkConsumed();
                return;
            }
            if (dishItem.kind == DishItemKind.CompletedBurger)
            {
                if (manager.TryServeDish(dishItem.gameObject, "Cheeseburger"))
                    dishItem.MarkConsumed();
                return;
            }
            if (dishItem.kind == DishItemKind.RawPizza)
            {
                UnifiedVRHapticsPro.PulseError();
                manager.Notify("The pizza is still raw! Bake it in the oven first.");
                return;
            }
        }

        // Check for FilledSandwich
        Transform root = other.transform.root;
        GameObject sandwichObj = other.name.Contains("FilledSandwich") ? other.gameObject
            : (root != null && root.name.Contains("FilledSandwich") ? root.gameObject : null);

        if (sandwichObj != null)
        {
            var sandwichGrab = sandwichObj.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            if (sandwichGrab != null && sandwichGrab.isSelected) return;
            manager.TryServeSandwich(sandwichObj);
            return;
        }

        BucketPro bucket = other.GetComponentInParent<BucketPro>();
        if (bucket == null) return;
        if (attempted.Contains(bucket)) return;
        if (bucket.Count <= 0) return;

        var grab = bucket.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        if (grab != null && grab.isSelected) return;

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
