using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace BurgerKitchen
{
    /// <summary>
    /// Client piloté par un NavMeshAgent : entre -> attend son burger -> mange -> repart.
    /// Une bulle (Canvas World Space) affiche sa commande et sa patience.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class Customer : MonoBehaviour
    {
        public enum State { Entering, Waiting, Eating, Leaving }

        public float patience = 70f;
        public float eatTime = 4f;

        [Header("Références (prefab)")]
        public Text orderText;
        public RectTransform patienceBar;
        public Image patienceBarImage;
        public GameObject bubble;
        public Renderer bodyRenderer;
        public Material happyMat, angryMat;
        public Animator animator;

        public State Current { get; private set; }
        public Order Order { get; private set; }
        public bool IsWaiting { get { return Current == State.Waiting; } }

        NavMeshAgent agent;
        ServeSpot spot;
        Transform exitPoint;
        Transform player;
        float timer;

        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int IsEatingHash = Animator.StringToHash("IsEating");

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            if (animator == null) animator = GetComponent<Animator>();
        }

        // Animation : les paramètres de l'Animator suivent le déplacement (NavMeshAgent) et l'état du client.
        void UpdateAnimator()
        {
            if (animator == null) return;
            animator.SetFloat(SpeedHash, agent.velocity.magnitude);
            animator.SetBool(IsEatingHash, Current == State.Eating);
        }

        public void Init(ServeSpot targetSpot, Transform exit, Order order)
        {
            spot = targetSpot;
            exitPoint = exit;
            Order = order;
            timer = patience;
            orderText.text = order.Describe();
            bubble.SetActive(false);

            GameObject p = GameObject.FindWithTag("Player"); // recherche d'un GameObject par tag
            if (p != null) player = p.transform;

            Current = State.Entering;
            agent.SetDestination(spot.seat.position);
        }

        bool Arrived()
        {
            if (!agent.isOnNavMesh) return false;
            return !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.15f;
        }

        void Update()
        {
            UpdateAnimator();

            switch (Current)
            {
                case State.Entering:
                    if (Arrived())
                    {
                        Current = State.Waiting;
                        bubble.SetActive(true);
                    }
                    break;

                case State.Waiting:
                    FacePlayer();
                    timer -= Time.deltaTime;
                    float ratio = Mathf.Clamp01(timer / patience);
                    patienceBar.localScale = new Vector3(ratio, 1f, 1f);
                    patienceBarImage.color = Color.Lerp(Color.red, Color.green, ratio);
                    if (timer <= 0f) GiveUp();
                    break;

                case State.Eating:
                    timer -= Time.deltaTime;
                    if (timer <= 0f) Leave();
                    break;

                case State.Leaving:
                    if (Arrived()) Destroy(gameObject);
                    break;
            }
        }

        void FacePlayer()
        {
            Vector3 dir = player != null ? player.position - transform.position : Vector3.back;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 5f * Time.deltaTime);
        }

        public void Serve(Plate plate)
        {
            OrderResult result = Order.Evaluate(plate);
            int bonus = result.points > 0 ? Mathf.RoundToInt(10f * Mathf.Clamp01(timer / patience)) : 0;
            int total = result.points + bonus;

            GameEvents.RaiseScore(total, "Client servi : " + result.feedback);
            GameEvents.RaiseCustomerServed();

            bubble.SetActive(false);
            bodyRenderer.sharedMaterial = result.points >= 70 ? happyMat : angryMat;
            Current = State.Eating;
            timer = eatTime;
            spot.Customer = null; // libère la place pour le prochain client
        }

        void GiveUp()
        {
            GameEvents.RaiseScore(-10, "Client parti sans burger");
            bodyRenderer.sharedMaterial = angryMat;
            bubble.SetActive(false);
            spot.Customer = null;
            Leave();
        }

        void Leave()
        {
            Current = State.Leaving;
            agent.SetDestination(exitPoint.position);
        }
    }
}
