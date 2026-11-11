using UnityEngine;
using UnityEngine.AI;

public class MouseAI : MonoBehaviour
{
    private NavMeshAgent agent;
    public float wanderRadius = 5f;
    public float timer = 4f;
    private float counter;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        counter = timer;
    }

    void Update()
    {
        counter += Time.deltaTime;

        // Every few seconds, pick a new random spot on the NavMesh to scurry to
        if (counter >= timer)
        {
            Vector3 newPos = RandomNavSphere(transform.position, wanderRadius, -1);
            agent.SetDestination(newPos);
            counter = 0;
        }
    }

    public static Vector3 RandomNavSphere(Vector3 origin, float dist, int layermask)
    {
        Vector3 randDirection = Random.insideUnitSphere * dist;
        randDirection += origin;
        NavMeshHit navHit;
        NavMesh.SamplePosition(randDirection, out navHit, dist, layermask);
        return navHit.position;
    }
}