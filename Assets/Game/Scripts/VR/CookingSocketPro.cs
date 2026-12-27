using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class CookingSocketPro : MonoBehaviour
{
    public CookingStationPro station;

    readonly HashSet<ChickenPro> attempted = new HashSet<ChickenPro>();

    void Reset()
    {
        station = GetComponentInParent<CookingStationPro>();
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    void Awake()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
        if (station == null) station = GetComponentInParent<CookingStationPro>();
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
        if (station == null) return;
        ChickenPro chicken = other.GetComponentInParent<ChickenPro>();
        if (chicken == null) return;
        if (attempted.Contains(chicken)) return;
        if (chicken.Stage == ChickenStagePro.Frying || chicken.Stage == ChickenStagePro.InBucket) return;

        ChickenGrabBridgePro bridge = chicken.GetComponent<ChickenGrabBridgePro>();
        if (bridge != null && bridge.IsHeld) return;

        if (station.ReceiveChicken(chicken, out string message))
        {
            attempted.Add(chicken);
            if (bridge != null) bridge.Consume();
            AudioPro.Play(AudioPro.Sfx.Place);
            GameManagerPro.Instance?.Notify(message);
        }
        else
        {
            attempted.Add(chicken);
            GameManagerPro.Instance?.Notify(message);
        }
    }
}
