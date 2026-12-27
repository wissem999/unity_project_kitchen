using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Client : marche avec NavMeshAgent jusqu'a sa place dans la file, attend la pizza
// (barre de patience), puis repart content ou en colere.
[RequireComponent(typeof(NavMeshAgent))]
public class CustomerAI : MonoBehaviour
{
    public enum State { Walking, Waiting, Leaving }

    [Header("Reglages")]
    public float patience = 45f;
    public float barHeight = 2.5f;

    [Header("References (remplies par l'installateur)")]
    public Renderer bodyRenderer;
    public Material barMaterial;

    public State CurrentState { get; private set; } = State.Walking;
    public bool AtCounter { get; private set; }

    private CustomerManager manager;
    private NavMeshAgent agent;
    private CharacterAnimationDriver anim;
    private Transform exitPoint;
    private Vector3 lookTarget;
    private bool isFront;
    private bool notified;
    private float patienceLeft;
    private Transform bar;
    private Renderer barRenderer;
    private Camera cam;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponent<CharacterAnimationDriver>();
        patienceLeft = patience;

        if (bodyRenderer != null)
            bodyRenderer.material.color = Color.HSVToRGB(Random.value, 0.5f, 0.85f);

        BuildBar();
    }

    public void Init(CustomerManager m, Transform exit, Vector3 look)
    {
        manager = m;
        exitPoint = exit;
        lookTarget = look;
    }

    public void GoTo(Vector3 pos, bool front)
    {
        if (CurrentState == State.Leaving) return;
        isFront = front;
        AtCounter = false;
        notified = false;
        CurrentState = State.Walking;
        agent.updateRotation = true;
        agent.isStopped = false;
        agent.SetDestination(pos);
    }

    void Update()
    {
        switch (CurrentState)
        {
            case State.Walking:
                if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.15f)
                {
                    CurrentState = State.Waiting;
                    agent.updateRotation = false;
                    if (isFront) AtCounter = true;
                }
                break;

            case State.Waiting:
                FaceTarget();
                patienceLeft -= Time.deltaTime;
                if (patienceLeft <= 0f)
                {
                    if (manager != null) manager.CustomerLost(this);
                    Leave(false);
                }
                break;
        }

        if (CurrentState == State.Waiting && isFront && !notified)
        {
            notified = true;
            if (manager != null) manager.CustomerReachedCounter(this);
        }

        UpdateBar();
    }

    void LateUpdate()
    {
        if (bar == null || !bar.gameObject.activeSelf) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        bar.rotation = Quaternion.LookRotation(bar.position - cam.transform.position);
    }

    private void FaceTarget()
    {
        Vector3 dir = lookTarget - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) return;
        Quaternion target = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, target, 6f * Time.deltaTime);
    }

    public void Leave(bool happy)
    {
        if (CurrentState == State.Leaving) return;
        StartCoroutine(LeaveRoutine(happy));
    }

    private IEnumerator LeaveRoutine(bool happy)
    {
        CurrentState = State.Leaving;
        AtCounter = false;
        if (bar != null) bar.gameObject.SetActive(false);

        agent.isStopped = true;
        if (anim != null)
        {
            if (happy) anim.PlayHappy(); else anim.PlayAngry();
        }

        yield return new WaitForSeconds(1.3f);

        agent.updateRotation = true;
        agent.isStopped = false;
        if (exitPoint != null) agent.SetDestination(exitPoint.position);

        float t = 0f;
        yield return null;
        while (t < 40f && (agent.pathPending || agent.remainingDistance > agent.stoppingDistance + 0.3f))
        {
            t += Time.deltaTime;
            yield return null;
        }

        Destroy(gameObject);
    }

    // ---- Barre de patience au-dessus de la tete ----
    private void BuildBar()
    {
        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = "PatienceBar";
        Collider c = q.GetComponent<Collider>();
        if (c != null) Destroy(c);

        bar = q.transform;
        bar.SetParent(transform, false);
        bar.localPosition = new Vector3(0f, barHeight, 0f);
        bar.localScale = new Vector3(0.9f, 0.12f, 1f);

        barRenderer = q.GetComponent<MeshRenderer>();
        if (barMaterial != null) barRenderer.material = new Material(barMaterial);
        bar.gameObject.SetActive(false);
    }

    private void UpdateBar()
    {
        if (bar == null) return;

        bool show = CurrentState == State.Waiting;
        if (bar.gameObject.activeSelf != show) bar.gameObject.SetActive(show);
        if (!show) return;

        float frac = Mathf.Clamp01(patienceLeft / patience);
        bar.localScale = new Vector3(0.9f * Mathf.Max(frac, 0.02f), 0.12f, 1f);
        if (barRenderer != null) barRenderer.material.color = Color.Lerp(Color.red, Color.green, frac);
    }
}
