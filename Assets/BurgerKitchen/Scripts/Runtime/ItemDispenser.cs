using System.Collections.Generic;
using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>
    /// Caisse / étagère qui fait apparaître des objets (Instantiate).
    /// Si plusieurs prefabs sont fournis (ex : pain du bas / pain du haut) ils sont distribués en alternance.
    /// </summary>
    public class ItemDispenser : Interactable
    {
        public string itemName = "Objet";
        public GameObject[] prefabs;
        public Transform spawnPoint;
        public int maxAlive = 4;

        [Header("Apparition au démarrage (optionnel)")]
        public bool spawnOnStart;
        public Transform startPoint;

        readonly List<GameObject> alive = new List<GameObject>();
        int nextIndex;

        public override string GetPrompt()
        {
            return "Prendre : " + itemName;
        }

        public override void Interact(PlayerInteractor player)
        {
            alive.RemoveAll(item => item == null);
            if (alive.Count >= maxAlive)
            {
                GameEvents.RaiseMessage("Plus de place : utilise ou jette ce que tu as déjà sorti (" + itemName + ")");
                return;
            }

            GameObject go = Spawn(spawnPoint.position + new Vector3(Random.Range(-0.05f, 0.05f), 0f, Random.Range(-0.05f, 0.05f)));
            Grabbable g = go.GetComponent<Grabbable>();
            if (g != null && player != null && player.HandEmpty) player.TryGrab(g);
        }

        GameObject Spawn(Vector3 position)
        {
            GameObject prefab = prefabs[nextIndex % prefabs.Length];
            nextIndex++;
            GameObject go = Instantiate(prefab, position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            alive.Add(go);
            return go;
        }

        /// <summary>Appelé par le GameManager au début d'une partie.</summary>
        public void ResetDispenser()
        {
            alive.Clear();
            nextIndex = 0;
            if (spawnOnStart && startPoint != null) Spawn(startPoint.position);
        }
    }
}
