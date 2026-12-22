using UnityEngine;

// Anime un personnage :
//  - Si un Animator avec de vrais clips est present (ex: modele Mixamo),
//    il envoie les parametres Speed (float), Served (trigger), Angry (trigger).
//  - Sinon, animation procedurale (balancement a la marche, respiration,
//    saut de joie, tremblement de colere) : marche meme avec une simple capsule.
public class CharacterAnimationDriver : MonoBehaviour
{
    [Header("Reference visuelle (le corps qui bouge)")]
    public Transform visual;
    public Animator animator;

    [Header("Animation procedurale")]
    public float bobHeight = 0.07f;
    public float bobSpeed = 9f;
    public float swayAngle = 4f;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int ServedHash = Animator.StringToHash("Served");
    private static readonly int AngryHash = Animator.StringToHash("Angry");

    private bool useAnimator;
    private bool hasSpeed, hasServed, hasAngry;
    private Vector3 baseLocalPos;
    private Vector3 baseScale;
    private Vector3 lastPos;
    private float smoothSpeed;
    private float walkTime;
    private float idleTime;
    private float reactionTime = 99f;
    private int reaction; // 1 = content, -1 = en colere

    void Start()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (visual == null) visual = transform;

        baseLocalPos = visual.localPosition;
        baseScale = visual.localScale;
        lastPos = transform.position;

        useAnimator = animator != null
                      && animator.runtimeAnimatorController != null
                      && animator.runtimeAnimatorController.animationClips.Length > 0;

        if (useAnimator)
        {
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.nameHash == SpeedHash && p.type == AnimatorControllerParameterType.Float) hasSpeed = true;
                if (p.nameHash == ServedHash && p.type == AnimatorControllerParameterType.Trigger) hasServed = true;
                if (p.nameHash == AngryHash && p.type == AnimatorControllerParameterType.Trigger) hasAngry = true;
            }
        }
    }

    void Update()
    {
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        float speed = (transform.position - lastPos).magnitude / dt;
        lastPos = transform.position;
        smoothSpeed = Mathf.Lerp(smoothSpeed, speed, 10f * dt);

        if (useAnimator)
        {
            if (hasSpeed) animator.SetFloat(SpeedHash, smoothSpeed);
            return;
        }

        AnimateProcedural(dt);
    }

    private void AnimateProcedural(float dt)
    {
        bool moving = smoothSpeed > 0.15f;
        reactionTime += dt;

        float yOffset = 0f;
        float roll = 0f;
        Vector3 scale = baseScale;

        if (moving)
        {
            walkTime += dt * bobSpeed * Mathf.Clamp(smoothSpeed / 2.5f, 0.6f, 1.6f);
            yOffset = Mathf.Abs(Mathf.Sin(walkTime)) * bobHeight;
            roll = Mathf.Sin(walkTime) * swayAngle;
        }
        else
        {
            idleTime += dt * 2f;
            float breathe = Mathf.Sin(idleTime) * 0.015f;
            scale = new Vector3(baseScale.x, baseScale.y * (1f + breathe), baseScale.z);
        }

        if (reaction != 0 && reactionTime < 1.3f)
        {
            if (reaction > 0)
                yOffset += Mathf.Abs(Mathf.Sin(reactionTime * Mathf.PI * 3f)) * 0.35f;
            else
                roll += Mathf.Sin(reactionTime * 40f) * 7f;
        }

        visual.localPosition = baseLocalPos + new Vector3(0f, yOffset, 0f);
        visual.localRotation = Quaternion.Euler(0f, 0f, roll);
        visual.localScale = scale;
    }

    public void PlayHappy()
    {
        reaction = 1;
        reactionTime = 0f;
        if (useAnimator && hasServed) animator.SetTrigger(ServedHash);
    }

    public void PlayAngry()
    {
        reaction = -1;
        reactionTime = 0f;
        if (useAnimator && hasAngry) animator.SetTrigger(AngryHash);
    }
}
