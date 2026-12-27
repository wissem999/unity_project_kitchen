using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.AI;

// Fait apparaitre des clients, gere la file d'attente devant le comptoir
// et leur donne la pizza quand la recette est terminee.
public class CustomerManager : MonoBehaviour
{
    [Header("References")]
    public CustomerAI customerPrefab;
    public Transform spawnPoint;
    public Transform servicePoint;
    public Transform exitPoint;
    public Text infoText;

    [Header("Reglages")]
    public int maxWaiting = 3;
    public float firstSpawnDelay = 3f;
    public float spawnInterval = 12f;
    public float queueSpacing = 1.3f;
    public Vector3 queueDirection = Vector3.back; // direction dans laquelle la file s'allonge
    public float resetDelay = 2.5f;
    public int targetCustomersToServe = 2;

    private readonly List<CustomerAI> queue = new List<CustomerAI>();
    private float nextSpawn;
    private int served;
    private int lost;
    private bool pizzaWaiting;
    private bool levelCompleted;

    void OnEnable()
    {
        RecipeManager.OnPizzaReady += HandlePizzaReady;
    }

    void OnDisable()
    {
        RecipeManager.OnPizzaReady -= HandlePizzaReady;
    }

    void Start()
    {
        nextSpawn = Time.time + firstSpawnDelay;
        UpdateUI();
    }

    void Update()
    {
        if (customerPrefab == null || spawnPoint == null || servicePoint == null) return;

        if (Time.time >= nextSpawn && queue.Count < maxWaiting)
        {
            SpawnCustomer();
            nextSpawn = Time.time + spawnInterval;
        }
    }

    private void SpawnCustomer()
    {
        Vector3 pos = spawnPoint.position;
        if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 6f, NavMesh.AllAreas)) pos = hit.position;

        CustomerAI c = Instantiate(customerPrefab, pos, Quaternion.identity);
        // Les clients regardent vers le comptoir (la file s'allonge en s'eloignant du comptoir)
        Vector3 lookTarget = servicePoint.position - queueDirection.normalized * 5f;
        c.Init(this, exitPoint, lookTarget);
        queue.Add(c);
        RefreshSlots();
        UpdateUI();
    }

    private Vector3 SlotPosition(int index)
    {
        Vector3 p = servicePoint.position + queueDirection.normalized * queueSpacing * index;
        if (NavMesh.SamplePosition(p, out NavMeshHit hit, 3f, NavMesh.AllAreas)) return hit.position;
        return p;
    }

    private void RefreshSlots()
    {
        for (int i = 0; i < queue.Count; i++)
            queue[i].GoTo(SlotPosition(i), i == 0);
    }

    // ---- Appels venant des clients / de la recette ----
    public void CustomerReachedCounter(CustomerAI c)
    {
        if (pizzaWaiting && queue.Count > 0 && queue[0] == c) ServeFirst();
    }

    public void CustomerLost(CustomerAI c)
    {
        if (!queue.Remove(c)) return;
        lost++;
        RefreshSlots();
        UpdateUI();
    }

    private void HandlePizzaReady()
    {
        if (queue.Count > 0 && queue[0].AtCounter) ServeFirst();
        else pizzaWaiting = true; // la pizza attend le prochain client au comptoir
    }

    private void ServeFirst()
    {
        pizzaWaiting = false;
        CustomerAI c = queue[0];
        queue.RemoveAt(0);
        served++;
        c.Leave(true);

        RecipeManager rm = FindAnyObjectByType<RecipeManager>();
        if (rm != null) rm.ResetOrder(resetDelay);

        RefreshSlots();
        UpdateUI();

        if (!levelCompleted && targetCustomersToServe > 0 && served >= targetCustomersToServe)
        {
            levelCompleted = true;
            StartCoroutine(LevelCompleteRoutine());
        }
    }

    private System.Collections.IEnumerator LevelCompleteRoutine()
    {
        yield return new WaitForSeconds(1.2f);
        KitchenLevelMenuManager.NotifyLevelCompleted("Pizza Oven Kitchen", "Bravo! You served " + served + " pizza customers!");
    }

    private void UpdateUI()
    {
        if (infoText == null) return;
        string goal = targetCustomersToServe > 0 ? "/" + targetCustomersToServe : "";
        infoText.text = "Clients servis : " + served + goal + "   |   Perdus : " + lost + "   |   En attente : " + queue.Count;
    }

    void OnDrawGizmos()
    {
        if (servicePoint != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(servicePoint.position, 0.4f);
            Gizmos.DrawLine(servicePoint.position, servicePoint.position + queueDirection.normalized * queueSpacing * Mathf.Max(1, maxWaiting - 1));
        }
        if (spawnPoint != null) { Gizmos.color = Color.cyan; Gizmos.DrawWireSphere(spawnPoint.position, 0.4f); }
        if (exitPoint != null) { Gizmos.color = Color.red; Gizmos.DrawWireSphere(exitPoint.position, 0.4f); }
    }
}
