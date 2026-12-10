using UnityEngine;
using UnityEngine.AI;

public class MouseAI : MonoBehaviour
{
    private NavMeshAgent agent;
    public float wanderRadius = 6f;
    public float timer = 3f;
    public float arrivalDistance = 0.4f;
    private float counter;
    private Vector3 currentTarget;
    private bool hasTarget;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        if (agent == null) agent = gameObject.AddComponent<NavMeshAgent>();
        agent.radius = 0.15f;
        agent.height = 0.2f;
        agent.speed = 2f;
        agent.angularSpeed = 720f;
        agent.acceleration = 8f;
        agent.stoppingDistance = arrivalDistance;
        counter = timer;
        PickNewTarget();
    }

    void Update()
    {
        if (agent == null) return;

        bool arrived = !agent.pathPending && agent.remainingDistance <= arrivalDistance;
        counter += Time.deltaTime;
        if ((arrived && hasTarget) || counter >= timer)
        {
            PickNewTarget();
            counter = 0f;
        }
    }

    void PickNewTarget()
    {
        for (int i = 0; i < 10; i++)
        {
            Vector3 randDirection = Random.insideUnitSphere * wanderRadius;
            randDirection += transform.position;
            NavMeshHit navHit;
            if (NavMesh.SamplePosition(randDirection, out navHit, wanderRadius, NavMesh.AllAreas))
            {
                currentTarget = navHit.position;
                hasTarget = true;
                agent.SetDestination(currentTarget);
                return;
            }
        }
        NavMeshHit hit;
        if (NavMesh.SamplePosition(Vector3.zero, out hit, 20f, NavMesh.AllAreas))
        {
            currentTarget = hit.position;
            hasTarget = true;
            agent.SetDestination(currentTarget);
        }
    }

    public static Vector3 RandomNavSphere(Vector3 origin, float dist, int layermask)
    {
        Vector3 randDirection = Random.insideUnitSphere * dist;
        randDirection += origin;
        NavMeshHit navHit;
        if (NavMesh.SamplePosition(randDirection, out navHit, dist, layermask))
            return navHit.position;
        return origin;
    }
}
