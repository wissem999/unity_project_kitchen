using UnityEngine;
using System.Collections;
using TMPro;

public class CustomerPro : MonoBehaviour
{
    public Transform startPoint;
    public Transform counterPoint;
    public TextMeshPro speechBubble;
    [Tooltip("Character model with the Animator, assigned by the scene builder.")]
    public CharacterRigPro rig;
    public float walkSpeed = 1.7f;

    public bool HasArrived { get; private set; }
    public bool Served { get; private set; }
    public bool IsWaiting { get; private set; }

    enum State { Hidden, WalkingIn, Waiting, Leaving }
    State state = State.Hidden;

    void Awake()
    {
        if (rig == null) rig = GetComponentInChildren<CharacterRigPro>(true);
        if (speechBubble != null) speechBubble.gameObject.SetActive(false);
    }

    public void Activate()
    {
        if (Served || state != State.Hidden) return;
        gameObject.SetActive(true);
        if (startPoint != null) transform.position = startPoint.position;
        state = State.WalkingIn;
        if (speechBubble != null) speechBubble.gameObject.SetActive(false);
    }

    void Update()
    {
        switch (state)
        {
            case State.WalkingIn:
                MoveTowards(counterPoint != null ? counterPoint.position : transform.position, true);
                break;

            case State.Leaving:
                MoveTowards(startPoint != null ? startPoint.position : transform.position, false);
                break;
        }

        // Idle while waiting, walk clip while walking in or leaving.
        if (rig != null)
        {
            bool walking = state == State.WalkingIn || state == State.Leaving;
            rig.Drive(walking ? walkSpeed : 0f, true);
        }

        if (speechBubble != null && speechBubble.gameObject.activeSelf && Camera.main != null)
        {
            Vector3 dir = speechBubble.transform.position - Camera.main.transform.position;
            speechBubble.transform.rotation = Quaternion.LookRotation(dir);
        }
    }

    void MoveTowards(Vector3 target, bool arriving)
    {
        Vector3 flat = new Vector3(target.x, transform.position.y, target.z);
        Vector3 delta = flat - transform.position;
        if (delta.magnitude > 0.08f)
        {
            Vector3 dir = delta.normalized;
            transform.position += dir * walkSpeed * Time.deltaTime;
            if (dir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 6f);
        }
        else
        {
            if (arriving)
            {
                state = State.Waiting;
                IsWaiting = true;
                HasArrived = true;
                if (speechBubble != null)
                {
                    KitchenDishMode mode = GameManagerPro.Instance != null
                        ? GameManagerPro.Instance.ActiveDishMode
                        : KitchenDishMode.FriedChicken;
                    switch (mode)
                    {
                        case KitchenDishMode.SandwichWrap:
                            speechBubble.text = "Hello! I would like one sandwich wrap, please!";
                            break;
                        case KitchenDishMode.PizzaOven:
                            speechBubble.text = "Hello! I would like one fresh baked pizza, please!";
                            break;
                        case KitchenDishMode.BurgerKitchen:
                            speechBubble.text = "Hello! I would like one juicy cheeseburger, please!";
                            break;
                        default:
                            speechBubble.text = "Hello! I would like one bucket of fried chicken, please!";
                            break;
                    }
                    speechBubble.gameObject.SetActive(true);
                }
                AudioPro.Play(AudioPro.Sfx.Arrive);
                GameManagerPro.Instance?.RegisterCustomer(this);
                GameManagerPro.Instance?.Notify("Customer " + (GameManagerPro.Instance.CustomersServed + 1) + " has arrived.");
            }
            else
            {
                state = State.Hidden;
                gameObject.SetActive(false);
            }
        }
    }

    public void ReceiveOrder()
    {
        Served = true;
        IsWaiting = false;
        if (speechBubble != null)
        {
            speechBubble.text = "Thank you! Delicious!";
            speechBubble.gameObject.SetActive(true);
        }
        AudioPro.Play(AudioPro.Sfx.Notify);
        StartCoroutine(LeaveRoutine());
    }

    IEnumerator LeaveRoutine()
    {
        // Happy little bounce + nod so the customer looks pleased, while still facing the chef.
        Vector3 basePosition = transform.position;
        Quaternion baseRotation = transform.rotation;
        float t = 0f;
        while (t < 1.4f)
        {
            t += Time.deltaTime;
            float beat = Mathf.Abs(Mathf.Sin(t * 7f));
            transform.position = basePosition + Vector3.up * (beat * 0.07f);
            transform.rotation = baseRotation * Quaternion.Euler(beat * 7f, 0f, 0f);
            yield return null;
        }
        transform.position = basePosition;
        transform.rotation = baseRotation;
        if (speechBubble != null) speechBubble.gameObject.SetActive(false);
        state = State.Leaving;
    }
}
