
using UnityEngine;

[DisallowMultipleComponent]
public class TrashBinPro : MonoBehaviour
{
    void Awake()
    {
        // Never change the position, rotation, or scale
        // of the trash or any of its existing children.

        // Keep the existing collider untouched.
        // Only add one if it doesn't exist.
        BoxCollider box = GetComponent<BoxCollider>();

        if (box == null)
        {
            box = gameObject.AddComponent<BoxCollider>();
        }

        // Configure the trash station.
        CookingStationPro station = GetComponent<CookingStationPro>();

        if (station == null)
        {
            station = gameObject.AddComponent<CookingStationPro>();
        }

        station.kind = StationKindPro.Trash;
        station.displayName = "Trash Bin";
    }
}
