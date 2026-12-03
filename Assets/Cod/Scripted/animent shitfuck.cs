using UnityEngine;

public class AnimatorBridge : MonoBehaviour
{
    public Animator animator;
    public PlatformerController player;

    [Header("Smoothing")]
    [Tooltip("Set to 0 for instant response, or ~0.1 for smooth transitions.")]
    public float speedDampTime = 0.08f;

    [Header("Walk Playback")]
    [Tooltip("Ground speed at which the walk clip's feet look planted at 1x playback.")]
    public float walkClipSpeed = 3f;
    public float minPlaybackSpeed = 0.5f;
    public float maxPlaybackSpeed = 2f;

    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int GroundedHash = Animator.StringToHash("IsGrounded");
    static readonly int WalkMultHash = Animator.StringToHash("WalkSpeedMult");

    void Awake()
    {
        if (player == null) player = GetComponent<PlatformerController>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    void Update()
    {
        if (animator == null || player == null)
            return;

        float speed = player.HorizontalSpeed;

        if (speedDampTime > 0f)
            animator.SetFloat(SpeedHash, speed, speedDampTime, Time.deltaTime);
        else
            animator.SetFloat(SpeedHash, speed);

        animator.SetBool(GroundedHash, player.IsGrounded);

        // Scales Walk playback with movement speed so feet don't skate (sprint plays faster)
        float mult = Mathf.Clamp(speed / Mathf.Max(0.01f, walkClipSpeed), minPlaybackSpeed, maxPlaybackSpeed);
        animator.SetFloat(WalkMultHash, mult);
    }
}