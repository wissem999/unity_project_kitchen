using UnityEngine;

/// <summary>
/// Drives a humanoid character's Animator (Idle / Walk / Run blend + jump) from
/// gameplay speed, so the same rig works for the chef and for customers.
/// </summary>
public class CharacterRigPro : MonoBehaviour
{
    public Animator animator;

    [Tooltip("Ground speed (m/s) the walk clip was authored for. The pack's walk cycle covers 2 m/s.")]
    public float walkClipSpeed = 2f;

    [Tooltip("Ground speed (m/s) the run clip was authored for. The pack's run cycle covers 6 m/s.")]
    public float runClipSpeed = 6f;

    [Tooltip("Slowest the clips may play, so a slow stroll doesn't look like slow motion.")]
    public float minPlayback = 0.65f;

    [Tooltip("Fastest the clips may play, so a very fast sprint doesn't spin the legs.")]
    public float maxPlayback = 1.35f;

    [Tooltip("How quickly the blend follows the real speed (seconds of damping).")]
    public float blendDamping = 0.12f;

    [Tooltip("Keep the soles on the floor by nudging the model from its real mesh bounds.")]
    public bool groundFeet = true;

    static readonly int LocomotionHash = Animator.StringToHash("Locomotion");
    static readonly int LocomotionLoopHash = Animator.StringToHash("Locomotion Loop");

    float lastRate = 1f;
    float airTime;
    float baseLocalY;
    float groundLift;
    float warmup;
    float lastSpeed;
    float lastNormalized;
    float stallTimer;
    Renderer[] renderers;

    void Awake()
    {
        // The pack's Animator sits on the mesh child, so look below the root as well.
        if (animator == null) animator = GetComponentInChildren<Animator>(true);
        if (animator != null) animator.applyRootMotion = false;

        baseLocalY = transform.localPosition.y;
        renderers = GetComponentsInChildren<Renderer>(true);
    }

    void OnEnable()
    {
        // The skinned bounds are stale for a frame or two after the object wakes up.
        warmup = 0f;
    }

    /// <summary>
    /// The locomotion clips were authored for another body, so the retargeted stride can
    /// push the boots below the floor (worst while running). Measure the real lowest point
    /// of the model every frame and hold it on the floor.
    /// </summary>
    void LateUpdate()
    {
        WatchCycle();

        if (!groundFeet || animator == null) return;
        warmup += Time.deltaTime;
        if (warmup < 0.3f) return;
        if (renderers == null || renderers.Length == 0) renderers = GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;

        float lowest = float.MaxValue;
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r != null && r.enabled) lowest = Mathf.Min(lowest, r.bounds.min.y);
        }
        if (lowest == float.MaxValue) return;

        // Rise quickly the moment a boot digs in, sink back gently, otherwise the model
        // visibly bobs on every footfall. "lowest" already contains the current lift, so the
        // new total is the current lift plus whatever is still below the floor.
        // Clamped per frame as well: one bogus bounds reading must not make him hop.
        float wanted = Mathf.Clamp(groundLift - lowest, groundLift - 0.05f, groundLift + 0.05f);
        float needed = Mathf.Clamp(wanted, -0.25f, 0.25f);
        float rate = needed > groundLift ? 30f : 4f;
        groundLift = Mathf.Lerp(groundLift, needed, Time.deltaTime * rate);

        Vector3 p = transform.localPosition;
        p.y = baseLocalY + groundLift;
        transform.localPosition = p;
    }

    /// <summary>
    /// A state never restarts its own cycle, and one that was disabled mid-cycle (the body is
    /// hidden in first person) comes back frozen on its last pose with no transition left to
    /// move it on. If the cycle stops advancing while the character is moving, restart it.
    /// </summary>
    void WatchCycle()
    {
        if (animator == null || !animator.isActiveAndEnabled) return;

        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
        bool locomotion = info.shortNameHash == LocomotionHash || info.shortNameHash == LocomotionLoopHash;
        float normalized = info.normalizedTime;

        if (!locomotion || lastSpeed < 0.05f)
        {
            stallTimer = 0f;
            lastNormalized = normalized;
            return;
        }

        // A healthy cycle always moves, and the ping-pong reset makes it jump backwards, so
        // only a cycle that truly stands still counts as stuck.
        if (Mathf.Abs(normalized - lastNormalized) < 0.0001f) stallTimer += Time.deltaTime;
        else stallTimer = 0f;
        lastNormalized = normalized;

        if (stallTimer > 0.2f)
        {
            stallTimer = 0f;
            lastNormalized = 0f;
            animator.Play(LocomotionHash, 0, 0f);
        }
    }

    /// <summary>planarSpeed = horizontal speed in m/s, grounded = touching the floor.</summary>
    public void Drive(float planarSpeed, bool grounded)
    {
        if (animator == null) return;

        // 0 = idle, 0.5 = walk clip, 1 = run clip. Thresholds are the clip speeds, so
        // the walk clip owns everything up to walkClipSpeed and the run clip takes over after.
        float blend;
        float rate;
        if (planarSpeed <= walkClipSpeed)
        {
            blend = (planarSpeed / Mathf.Max(0.01f, walkClipSpeed)) * 0.5f;
            rate = planarSpeed > 0.05f ? planarSpeed / Mathf.Max(0.01f, walkClipSpeed) : 1f;
        }
        else
        {
            float t = runClipSpeed > walkClipSpeed
                ? Mathf.InverseLerp(walkClipSpeed, runClipSpeed, planarSpeed)
                : 1f;
            blend = 0.5f + t * 0.5f;
            rate = planarSpeed / Mathf.Max(0.01f, runClipSpeed);
        }

        // Play the cycle at the pace the character actually covers ground, otherwise the
        // feet slide and the body reads as leaning/gliding.
        rate = Mathf.Clamp(rate, minPlayback, maxPlayback);

        // Require the character to really be off the floor before the jump state kicks in:
        // a single "not grounded" frame used to yank the walk cycle into the falling pose.
        lastSpeed = planarSpeed;
        airTime = grounded ? 0f : airTime + Time.deltaTime;

        animator.SetFloat("Speed", blend, blendDamping, Time.deltaTime);
        animator.SetBool("Grounded", airTime <= 0.1f);

        lastRate = Mathf.Lerp(lastRate, rate, Time.deltaTime * 8f);
        animator.speed = lastRate;
    }

    public void SetVisible(bool visible)
    {
        if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
    }
}
