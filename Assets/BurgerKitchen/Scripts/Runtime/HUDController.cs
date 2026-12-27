using UnityEngine;
using UnityEngine.UI;

namespace BurgerKitchen
{
    /// <summary>Interface utilisateur (Canvas Screen Space) : score, chrono, commandes, aide contextuelle, messages.</summary>
    public class HUDController : MonoBehaviour
    {
        public Text scoreText;
        public Text timerText;
        public Text ordersText;
        public Text promptText;
        public Text heldText;
        public Text messageText;
        public GameObject gameOverPanel;
        public Text gameOverText;

        float messageTimer;

        public void SetScore(int score) { scoreText.text = "Score : " + score; }

        public void SetTime(float seconds)
        {
            int s = Mathf.CeilToInt(seconds);
            timerText.text = (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        }

        public void SetOrders(string text) { ordersText.text = text; }
        public void SetPrompt(string text) { promptText.text = text; }
        public void SetHeld(string text) { heldText.text = text; }

        public void ShowMessage(string text, float duration)
        {
            messageText.text = text;
            messageTimer = duration;
        }

        public void ShowGameOver(bool show, int score, string title = "TEMPS ÉCOULÉ !")
        {
            gameOverPanel.SetActive(show);
            if (show) gameOverText.text = title + "\nScore final : " + score + "\n\nBouton rouge (ou R) : recommencer";
        }

        void Update()
        {
            if (messageTimer <= 0f) return;
            messageTimer -= Time.deltaTime;
            if (messageTimer <= 0f) messageText.text = "";
        }
    }
}
