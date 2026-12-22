using System;
using UnityEngine;

// Etat global du jeu (pause). Placé sur GameManager.
// Cycle de vie : Awake (singleton + reset) -> Update (entrée clavier) -> OnDestroy (nettoyage).
public class GameSession : MonoBehaviour
{
    public static GameSession Instance { get; private set; }
    public static bool IsPaused { get; private set; }
    public static event Action<bool> OnPauseChanged;

    public KeyCode pauseKey = KeyCode.Escape;
    public GameObject pausePanel; // texte "PAUSE" (optionnel)

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        IsPaused = false;
        Time.timeScale = 1f;
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    void Update()
    {
        if (Inp.GetKeyDown(pauseKey)) SetPaused(!IsPaused);
    }

    public void SetPaused(bool paused)
    {
        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        if (pausePanel != null) pausePanel.SetActive(paused);
        OnPauseChanged?.Invoke(paused);
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            IsPaused = false;
            Time.timeScale = 1f;
        }
    }
}
