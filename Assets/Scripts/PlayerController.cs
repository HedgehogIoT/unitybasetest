using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CharacterController), typeof(Animator))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float airMoveMultiplier = 1f;
    [SerializeField] private float doubleJumpSpeedMultiplier = 1.3f;
    [SerializeField] private float crouchSpeed = 3f;
    [SerializeField] private float rotationSpeed = 12f;

    [Header("Jump & Gravity")]
    [SerializeField] private float jumpHeight = 1.6f;
    [SerializeField] private int maxAirJumps = 1;
    [SerializeField] private float doubleJumpHeight = 1.6f;
    [SerializeField] private float doubleJumpMinDelay = 0.1f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float maxFallSpeed = -30f;
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private float groundCheckExtra = 0.12f;
    [SerializeField] private LayerMask groundLayers = Physics.DefaultRaycastLayers;

    [Header("Crouch")]
    [SerializeField] private KeyCode crouchKey = KeyCode.LeftControl;
    [SerializeField] private bool toggleCrouch = false;
    [Tooltip("Local CharacterController height while crouched (must be >= 2 * Radius).")]
    [SerializeField] private float crouchHeight = 10f;
    [SerializeField] private float crouchTransitionSpeed = 12f;
    [SerializeField] private Transform cameraTarget;
    [SerializeField] private float crouchCameraDrop = 4f;

    [Header("Animation & Actions")]
    [SerializeField] private float interactLockDuration = 1.0f;
    [Tooltip("Uncheck before your final Windows build once doors and traps are wired.")]
    [SerializeField] private bool enableTestHotkeys = true;

    [Header("Camera Reference")]
    [SerializeField] private Transform cameraTransform;

    [Header("Debug")]
    [SerializeField] private bool debugJumpLogs = false;

    private CharacterController controller;
    private Animator animator;
    private float verticalVelocity;
    private float coyoteTimer;
    private float justJumpedTimer;
    private float lastJumpTime = -10f;
    private int airJumpsLeft;
    private bool isJumpAirborne;
    private bool isDoubleJumping;
    private CollisionFlags lastFlags;
    private bool isDead;
    private bool isInteracting;
    private bool isCrouching;
    private Coroutine interactCoroutine;

    private float standingHeight;
    private Vector3 standingCenter;
    private float standingBottomLocalY;
    private Vector3 standingCameraLocalPos;

    private readonly RaycastHit[] groundHits = new RaycastHit[16];
    private readonly Collider[] overheadHits = new Collider[16];

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int JumpHash = Animator.StringToHash("Jump");
    private static readonly int InteractHash = Animator.StringToHash("Interact");
    private static readonly int DieHash = Animator.StringToHash("Die");
    private static readonly int IsCrouchingHash = Animator.StringToHash("IsCrouching");

    public bool IsDead => isDead;
    public bool IsCrouching => isCrouching;
    public bool CanInteract => !isDead && !isInteracting;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();

        standingHeight = controller.height;
        standingCenter = controller.center;
        standingBottomLocalY = standingCenter.y - standingHeight * 0.5f;
        crouchHeight = Mathf.Clamp(crouchHeight, controller.radius * 2f, standingHeight);
        airJumpsLeft = maxAirJumps;

        if (cameraTarget != null)
            standingCameraLocalPos = cameraTarget.localPosition;

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    private void Update()
    {
        if (enableTestHotkeys)
        {
            if (Input.GetKeyDown(KeyCode.E))
                TriggerInteract();

            if (Input.GetKeyDown(KeyCode.K))
                TriggerDeath();
        }

        UpdateCrouch();
        HandleMovementAndJump();
    }

    private void UpdateCrouch()
    {
        if (!isDead && !isInteracting)
        {
            if (toggleCrouch)
            {
                if (Input.GetKeyDown(crouchKey))
                {
                    if (!isCrouching)
                        isCrouching = true;
                    else if (CanStandUp())
                        isCrouching = false;
                }
            }
            else
            {
                if (Input.GetKey(crouchKey))
                    isCrouching = true;
                else if (isCrouching && CanStandUp())
                    isCrouching = false;
            }
        }

        float targetHeight = isCrouching ? crouchHeight : standingHeight;
        if (Mathf.Abs(controller.height - targetHeight) > 0.001f)
        {
            controller.height = Mathf.MoveTowards(
                controller.height,
                targetHeight,
                crouchTransitionSpeed * Time.deltaTime
            );
            controller.center = new Vector3(
                standingCenter.x,
                standingBottomLocalY + controller.height * 0.5f,
                standingCenter.z
            );
        }

        if (cameraTarget != null)
        {
            Vector3 targetCamLocal = isCrouching
                ? standingCameraLocalPos + Vector3.down * crouchCameraDrop
                : standingCameraLocalPos;

            cameraTarget.localPosition = Vector3.MoveTowards(
                cameraTarget.localPosition,
                targetCamLocal,
                crouchTransitionSpeed * Time.deltaTime
            );
        }
    }

    private bool CanStandUp()
    {
        float horizScale = Mathf.Max(
            Mathf.Abs(transform.lossyScale.x),
            Mathf.Abs(transform.lossyScale.z)
        );
        float fullRadiusWorld = controller.radius * horizScale;
        float probeRadius = fullRadiusWorld * 0.85f;

        float crouchedTopLocalY = standingBottomLocalY + crouchHeight;
        float standingTopLocalY = standingBottomLocalY + standingHeight;

        Vector3 standingBottomWorld = transform.TransformPoint(
            new Vector3(standingCenter.x, standingBottomLocalY, standingCenter.z)
        );
        Vector3 pointBottom = transform.TransformPoint(
            new Vector3(standingCenter.x, crouchedTopLocalY - controller.radius, standingCenter.z)
        );
        pointBottom.y = Mathf.Max(pointBottom.y, standingBottomWorld.y + probeRadius + 0.1f);

        Vector3 pointTop = transform.TransformPoint(
            new Vector3(standingCenter.x, standingTopLocalY, standingCenter.z)
        ) - Vector3.up * probeRadius;

        if (pointBottom.y > pointTop.y)
            pointBottom = pointTop;

        int hitCount = Physics.OverlapCapsuleNonAlloc(
            pointBottom,
            pointTop,
            probeRadius,
            overheadHits,
            groundLayers,
            QueryTriggerInteraction.Ignore
        );

        for (int i = 0; i < hitCount; i++)
        {
            Collider col = overheadHits[i];
            if (col == null || col == controller || col.transform.IsChildOf(transform))
                continue;

            return false;
        }

        return true;
    }

    private bool CheckGroundProbe()
    {
        float maxHorizScale = Mathf.Max(
            Mathf.Abs(transform.lossyScale.x),
            Mathf.Abs(transform.lossyScale.z)
        );
        float worldRadius = controller.radius * maxHorizScale * 0.85f;
        Vector3 origin = controller.bounds.center;
        origin.y = controller.bounds.min.y + worldRadius + 0.1f;

        float castDistance = 0.1f + controller.skinWidth + groundCheckExtra;
        int hitCount = Physics.SphereCastNonAlloc(
            origin,
            worldRadius,
            Vector3.down,
            groundHits,
            castDistance,
            groundLayers,
            QueryTriggerInteraction.Ignore
        );

        for (int i = 0; i < hitCount; i++)
        {
            Collider col = groundHits[i].collider;
            if (col == null || col == controller || col.transform.IsChildOf(transform))
                continue;

            if (groundHits[i].normal.y > 0.6f)
                return true;
        }

        return false;
    }

    private void HandleMovementAndJump()
    {
        bool ccGrounded = controller.isGrounded;
        bool probeGrounded = CheckGroundProbe();
        bool isGrounded = ccGrounded || probeGrounded;

        if (isGrounded && verticalVelocity <= 0f)
        {
            coyoteTimer = coyoteTime;
            verticalVelocity = -2f;
            airJumpsLeft = maxAirJumps;
            isJumpAirborne = false;
            isDoubleJumping = false;
        }
        else
        {
            coyoteTimer -= Time.deltaTime;
        }

        if (justJumpedTimer > 0f)
            justJumpedTimer -= Time.deltaTime;

        if (debugJumpLogs && Input.GetKeyDown(KeyCode.Space))
        {
            Debug.Log(
                $"Space | cc={ccGrounded} probe={probeGrounded} flags={lastFlags} " +
                $"posY={transform.position.y:F2} vY={verticalVelocity:F2} " +
                $"coyote={coyoteTimer:F2} airLeft={airJumpsLeft} dbl={isDoubleJumping} " +
                $"crouch={isCrouching} dead={isDead} int={isInteracting}"
            );
        }

        Vector3 moveDir = Vector3.zero;

        if (!isDead && !isInteracting)
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");

            Vector3 inputDir = new Vector3(h, 0f, v);
            if (inputDir.sqrMagnitude > 1f)
                inputDir.Normalize();

            if (inputDir.sqrMagnitude > 0.001f)
            {
                if (cameraTransform != null)
                {
                    Vector3 camForward = cameraTransform.forward;
                    camForward.y = 0f;
                    camForward.Normalize();

                    Vector3 camRight = cameraTransform.right;
                    camRight.y = 0f;
                    camRight.Normalize();

                    moveDir = (camForward * inputDir.z + camRight * inputDir.x).normalized;
                }
                else
                {
                    moveDir = inputDir;
                }

                Quaternion targetRotation = Quaternion.LookRotation(moveDir);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    targetRotation,
                    rotationSpeed * Time.deltaTime
                );
            }

            if (Input.GetKeyDown(KeyCode.Space) && !isCrouching)
            {
                if (coyoteTimer > 0f)
                {
                    verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                    coyoteTimer = 0f;
                    justJumpedTimer = 0.15f;
                    lastJumpTime = Time.time;
                    airJumpsLeft = maxAirJumps;
                    isJumpAirborne = true;
                    isDoubleJumping = false;
                    animator.ResetTrigger(JumpHash);
                    animator.SetTrigger(JumpHash);
                }
                else if (airJumpsLeft > 0 && Time.time - lastJumpTime >= doubleJumpMinDelay)
                {
                    verticalVelocity = Mathf.Sqrt(doubleJumpHeight * -2f * gravity);
                    airJumpsLeft--;
                    justJumpedTimer = 0.15f;
                    lastJumpTime = Time.time;
                    isJumpAirborne = true;
                    isDoubleJumping = true;
                    animator.ResetTrigger(JumpHash);
                    animator.SetTrigger(JumpHash);
                }
            }
        }

        verticalVelocity = Mathf.Max(verticalVelocity + gravity * Time.deltaTime, maxFallSpeed);

        float currentSpeed = moveSpeed;
        if (isCrouching)
            currentSpeed = crouchSpeed;
        else if (isDoubleJumping)
            currentSpeed = moveSpeed * doubleJumpSpeedMultiplier;
        else if (isJumpAirborne)
            currentSpeed = moveSpeed * airMoveMultiplier;

        Vector3 velocity = moveDir * currentSpeed;
        velocity.y = verticalVelocity;
        CollisionFlags flags = controller.Move(velocity * Time.deltaTime);
        lastFlags = flags;

        if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
        {
            if (debugJumpLogs)
                Debug.Log("Jump cancelled: head hit a collider above!");

            verticalVelocity = 0f;
        }

        if (isDead || isInteracting)
        {
            animator.SetFloat(SpeedHash, 0f);
        }
        else
        {
            animator.SetFloat(SpeedHash, moveDir.magnitude, 0.08f, Time.deltaTime);
        }

        bool animGrounded = isGrounded && justJumpedTimer <= 0f;
        animator.SetBool(IsGroundedHash, animGrounded);
    }

    public void TriggerInteract(Vector3? faceWorldPos = null)
    {
        if (!CanInteract) return;

        if (faceWorldPos.HasValue)
        {
            Vector3 dir = faceWorldPos.Value - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(dir);
        }

        if (interactCoroutine != null)
            StopCoroutine(interactCoroutine);

        interactCoroutine = StartCoroutine(InteractRoutine());
    }

    private IEnumerator InteractRoutine()
    {
        isInteracting = true;
        animator.ResetTrigger(JumpHash);
        animator.SetFloat(SpeedHash, 0f);
        animator.SetTrigger(InteractHash);

        yield return new WaitForSeconds(interactLockDuration);

        isInteracting = false;
        interactCoroutine = null;
    }

    public void TriggerDeath()
    {
        if (isDead) return;

        isDead = true;
        isInteracting = false;
        isJumpAirborne = false;
        isDoubleJumping = false;
        airJumpsLeft = 0;

        if (interactCoroutine != null)
        {
            StopCoroutine(interactCoroutine);
            interactCoroutine = null;
        }

        animator.ResetTrigger(JumpHash);
        animator.ResetTrigger(InteractHash);
        animator.SetFloat(SpeedHash, 0f);
        animator.SetTrigger(DieHash);
    }
}