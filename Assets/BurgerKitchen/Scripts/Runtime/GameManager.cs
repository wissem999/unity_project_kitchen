using System.Collections;
using System.Text;
using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>Chef d'orchestre : score, chrono, fin de partie, redémarrage (touche R), liste des commandes.</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public HUDController hud;
        [Tooltip("Décoche pour jouer sans limite de temps")]
        public bool useTimer = false;
        public float gameDuration = 240f;
        [Tooltip("Objectif : nombre de clients à servir pour gagner la partie")]
        public int customersToServe = 5;

        public int Score { get; private set; }
        public float TimeLeft { get; private set; }
        public bool IsPlaying { get; private set; }
        public int ServedCount { get; private set; }

        float nextOrdersRefresh;
        bool restarting;

        void Awake()
        {
            Instance = this;
        }

        // Abonnement aux événements : le GameManager réagit sans que les autres scripts le connaissent.
        void OnEnable()
        {
            GameEvents.MessageRaised += ShowMessage;
            GameEvents.ScoreChanged += AddScore;
            GameEvents.CustomerServed += OnCustomerServed;
        }

        void OnDisable()
        {
            GameEvents.MessageRaised -= ShowMessage;
            GameEvents.ScoreChanged -= AddScore;
            GameEvents.CustomerServed -= OnCustomerServed;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            BeginGame();
        }

        void BeginGame()
        {
            Score = 0;
            ServedCount = 0;
            TimeLeft = gameDuration;
            IsPlaying = true;

            hud.SetScore(Score);
            hud.SetTime(TimeLeft);
            hud.timerText.gameObject.SetActive(useTimer);
            hud.ShowGameOver(false, 0);

            // Recherche de tous les distributeurs de la scène.
            foreach (ItemDispenser d in FindObjectsByType<ItemDispenser>(FindObjectsSortMode.None))
                d.ResetDispenser();

            CustomerSpawner spawner = FindAnyObjectByType<CustomerSpawner>();
            if (spawner != null) spawner.ResetTimer();

            ShowMessage("Prépare des burgers pour les clients !", 4f);
        }

        void Update()
        {
            if (InputShim.RestartDown && !restarting)
            {
                StartCoroutine(RestartRoutine());
                return;
            }
            if (!IsPlaying) return;

            if (useTimer)
            {
                TimeLeft -= Time.deltaTime;
                if (TimeLeft <= 0f)
                {
                    TimeLeft = 0f;
                    IsPlaying = false;
                    hud.ShowGameOver(true, Score);
                    KitchenLevelMenuManager.NotifyLevelCompleted("Burger Kitchen", "Time's up! Final score: " + Score);
                }
                hud.SetTime(TimeLeft);
            }

            if (Time.time >= nextOrdersRefresh)
            {
                nextOrdersRefresh = Time.time + 0.5f;
                RefreshOrders();
            }
        }

        // Objectif atteint ? -> victoire (fin de partie propre, du début à la fin).
        void OnCustomerServed()
        {
            ServedCount++;
            if (IsPlaying && customersToServe > 0 && ServedCount >= customersToServe)
            {
                IsPlaying = false;
                hud.ShowGameOver(true, Score, "BRAVO ! " + ServedCount + " clients servis");
                KitchenLevelMenuManager.NotifyLevelCompleted("Burger Kitchen", "Bravo! " + ServedCount + " customers served! Score: " + Score);
            }
        }

        void RefreshOrders()
        {
            StringBuilder sb = new StringBuilder("OBJECTIF : " + ServedCount + " / " + customersToServe + " clients servis\n\nCOMMANDES\n");
            int n = 0;
            foreach (Customer c in FindObjectsByType<Customer>(FindObjectsSortMode.None))
            {
                if (!c.IsWaiting) continue;
                n++;
                sb.AppendLine("• " + c.Order.Describe().Replace("\n", " : "));
            }
            if (n == 0) sb.Append("(aucune pour l'instant)");
            hud.SetOrders(sb.ToString());
        }

        public void AddScore(int points, string reason)
        {
            Score += points;
            hud.SetScore(Score);
            ShowMessage((points >= 0 ? "+" : "") + points + " : " + reason, 3.5f);
        }

        public void ShowMessage(string message, float duration = 2.5f)
        {
            if (hud != null) hud.ShowMessage(message, duration);
        }

        /// <summary>Recommencer la partie (touche R, ou bouton rouge en VR).</summary>
        public void Restart()
        {
            if (!restarting) StartCoroutine(RestartRoutine());
        }

        IEnumerator RestartRoutine()
        {
            restarting = true;

            foreach (Grabbable g in FindObjectsByType<Grabbable>(FindObjectsSortMode.None))
                Destroy(g.gameObject);
            foreach (Customer c in FindObjectsByType<Customer>(FindObjectsSortMode.None))
                Destroy(c.gameObject);

            yield return null; // laisse Unity finir les Destroy avant de recréer les objets de départ

            BeginGame();
            restarting = false;
        }
    }
}
