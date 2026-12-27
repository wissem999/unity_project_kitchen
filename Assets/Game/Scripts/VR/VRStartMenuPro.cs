using UnityEngine;

public class VRStartMenuPro : MonoBehaviour
{
    public GameManagerPro manager;

    void Awake()
    {
        if (manager == null) manager = GameManagerPro.Instance;
        if (manager == null) manager = FindAnyObjectByType<GameManagerPro>();
        if (manager != null) manager.WaitForStart();
    }

    public void StartGame()
    {
        if (manager == null) manager = FindAnyObjectByType<GameManagerPro>();
        if (manager != null) manager.BeginGame();
        gameObject.SetActive(false);
    }
}
