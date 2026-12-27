using System;

namespace BurgerKitchen
{
    /// <summary>
    /// Bus d'événements C# : les scripts "annoncent" ce qui se passe (message, score) sans connaître
    /// le GameManager. Le GameManager s'abonne (OnEnable) et réagit. => communication découplée.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<string, float> MessageRaised;
        public static event Action<int, string> ScoreChanged;
        public static event Action CustomerServed;   // un client a reçu son burger (objectif de la partie)

        public static void RaiseMessage(string message, float duration = 2.5f)
        {
            if (MessageRaised != null) MessageRaised(message, duration);
        }

        public static void RaiseCustomerServed()
        {
            if (CustomerServed != null) CustomerServed();
        }

        public static void RaiseScore(int points, string reason)
        {
            if (ScoreChanged != null) ScoreChanged(points, reason);
        }
    }
}
