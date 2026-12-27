using UnityEngine;

public class MeatPiece : MonoBehaviour
{
    // Marker component indicating this is a chopped cooked meat piece
    void Start()
    {
        gameObject.tag = "food";
    }
}

