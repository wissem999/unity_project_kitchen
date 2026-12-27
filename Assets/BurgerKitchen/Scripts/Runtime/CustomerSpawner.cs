using UnityEngine;
using UnityEngine.AI;

namespace BurgerKitchen
{
    /// <summary>Fait arriver un nouveau client à intervalle régulier s'il reste une place libre au comptoir.</summary>
    public class CustomerSpawner : MonoBehaviour
    {
        public GameObject customerPrefab;
        public Transform entrance;
        public Transform exit;
        public ServeSpot[] spots;
        public float firstDelay = 4f;
        public float minInterval = 10f;
        public float maxInterval = 18f;

        float timer;
        bool warned;

        void Start()
        {
            timer = firstDelay;
        }

        void Update()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;

            timer -= Time.deltaTime;
            if (timer > 0f) return;

            timer = Random.Range(minInterval, maxInterval);
            TrySpawn();
        }

        public void ResetTimer()
        {
            timer = firstDelay;
        }

        void TrySpawn()
        {
            ServeSpot free = null;
            foreach (ServeSpot s in spots)
            {
                if (s.IsFree) { free = s; break; }
            }
            if (free == null) return;

            NavMeshHit hit;
            if (!NavMesh.SamplePosition(entrance.position, out hit, 2f, NavMesh.AllAreas))
            {
                if (!warned)
                {
                    warned = true;
                    Debug.LogWarning("[BurgerKitchen] Aucun NavMesh trouvé : ajoute un NavMeshSurface et clique sur Bake.");
                }
                return;
            }

            GameObject go = Instantiate(customerPrefab, hit.position, Quaternion.LookRotation(Vector3.back));
            Customer c = go.GetComponent<Customer>();
            free.Customer = c;
            c.Init(free, exit, Order.CreateRandom());
        }
    }
}
