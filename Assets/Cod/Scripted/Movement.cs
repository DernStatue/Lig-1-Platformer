using UnityEngine;

[DefaultExecutionOrder(0)]
[RequireComponent(typeof(CharacterController))]
public class PlatformerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 8f;
    public float acceleration = 60f;
    public float airControl = 0.5f;
    public float turnSpeed = 10f;

    [Header("Sprint")]
    public float sprintMultiplier = 1.6f;

    [Header("Jump")]
    public float jumpHeight = 2.2f;
    public float gravity = -25f;
    public float coyoteTime = 0.12f;
    public float jumpBufferTime = 0.12f;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.3f;
    public LayerMask groundMask;

    [Header("Platform Riding")]
    public float platformRayDistance = 0.6f;

    private CharacterController controller;
    private Camera cachedCamera;
    private Vector3 velocity;
    private float coyoteTimer;
    private float jumpBufferTimer;
    private bool isGrounded;
    private bool isSprinting;
    private bool jumpedThisFrame;

    private PlatformMotion currentPlatform;

    public bool IsGrounded => isGrounded;
    public bool IsSprinting => isSprinting;
    public float VerticalVelocity => velocity.y;

    public Vector3 HorizontalVelocity =>
        new Vector3(velocity.x, 0f, velocity.z);

    public float HorizontalSpeed => HorizontalVelocity.magnitude;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        cachedCamera = Camera.main;
    }

    void Update()
    {
        jumpedThisFrame = false;

        CheckGround();
        HandleJump();

        if (!jumpedThisFrame)
            CheckPlatform();

        HandleMovement();

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    void CheckGround()
    {
        if (groundCheck != null)
        {
            isGrounded = Physics.CheckSphere(
                groundCheck.position,
                groundCheckRadius,
                groundMask,
                QueryTriggerInteraction.Ignore
            );
        }
        else
        {
            isGrounded = controller.isGrounded;
        }

        if (isGrounded && velocity.y < 0f)
            velocity.y = -2f;

        coyoteTimer = isGrounded
            ? coyoteTime
            : coyoteTimer - Time.deltaTime;
    }

    void HandleJump()
    {
        jumpBufferTimer = Input.GetButtonDown("Jump")
            ? jumpBufferTime
            : jumpBufferTimer - Time.deltaTime;

        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            jumpedThisFrame = true;
            ClearPlatform();

            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);

            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            isGrounded = false;
        }
    }

    void HandleMovement()
    {
        isSprinting = Input.GetKey(KeyCode.LeftShift) && isGrounded;

        float currentMoveSpeed =
            moveSpeed * (isSprinting ? sprintMultiplier : 1f);

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        if (cachedCamera == null)
            cachedCamera = Camera.main;

        Transform cam = cachedCamera != null
            ? cachedCamera.transform
            : transform;

        Vector3 camForward = cam.forward;
        camForward.y = 0f;
        camForward.Normalize();

        Vector3 camRight = cam.right;
        camRight.y = 0f;
        camRight.Normalize();

        Vector3 moveDir =
            (camForward * v + camRight * h).normalized;

        Vector3 targetVel = moveDir * currentMoveSpeed;
        float control = isGrounded ? 1f : airControl;

        velocity.x = Mathf.Lerp(
            velocity.x,
            targetVel.x,
            acceleration * control * Time.deltaTime
        );

        velocity.z = Mathf.Lerp(
            velocity.z,
            targetVel.z,
            acceleration * control * Time.deltaTime
        );

        if (moveDir.sqrMagnitude > 0.01f)
        {
            transform.forward = Vector3.Slerp(
                transform.forward,
                moveDir,
                turnSpeed * Time.deltaTime
            );
        }
    }

    void CheckPlatform()
    {
        // Only carry the player while grounded so walking off ledges doesn't pull mid-air.
        if (!isGrounded)
        {
            ClearPlatform();
            return;
        }

        if (currentPlatform != null)
        {
            Transform platformTransform = currentPlatform.transform;

            if (platformTransform == null)
            {
                ClearPlatform();
            }
            else
            {
                Vector3 platformDelta = currentPlatform.LastDelta;
                Quaternion rotationDelta = currentPlatform.LastRotationDelta;

                Vector3 previousPlatformPosition =
                    platformTransform.position - platformDelta;

                Vector3 oldPlayerPosition = transform.position;

                Vector3 newPlayerPosition =
                    platformTransform.position +
                    rotationDelta * (oldPlayerPosition - previousPlatformPosition);

                controller.Move(newPlayerPosition - oldPlayerPosition);

                float yawDelta = Mathf.DeltaAngle(
                    0f,
                    rotationDelta.eulerAngles.y
                );

                transform.Rotate(0f, yawDelta, 0f);
            }
        }

        Vector3 origin = groundCheck != null
            ? groundCheck.position + Vector3.up * 0.1f
            : transform.position + Vector3.up * 0.1f;

        if (Physics.Raycast(
            origin,
            Vector3.down,
            out RaycastHit hit,
            platformRayDistance,
            groundMask,
            QueryTriggerInteraction.Ignore))
        {
            PlatformMotion platform =
                hit.collider.GetComponentInParent<PlatformMotion>();

            if (platform != null)
            {
                currentPlatform = platform;
                return;
            }
        }

        ClearPlatform();
    }

    void ClearPlatform()
    {
        currentPlatform = null;
    }

    public void SetVerticalVelocity(float value)
    {
        ClearPlatform();
        velocity.y = value;
    }
}