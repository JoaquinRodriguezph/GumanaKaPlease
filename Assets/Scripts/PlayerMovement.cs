using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float runSpeed = 8f;
    [SerializeField] public float jumpForce = 7f;
    [SerializeField] public float gravity = 20f;
    [SerializeField] private float rotationSpeed = 15f;
    [SerializeField] private float acceleration = 10f;
    [SerializeField] private float deceleration = 15f;
    [SerializeField] private float airControl = 0.5f;
    
    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundDistance = 0.4f;
    [SerializeField] private LayerMask groundMask;
    [SerializeField] private bool showGroundCheckGizmo = true;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private string blendTreeParameter = "InputMagnitude";
    [SerializeField] private string isMovingParameter = "isMoving";
    [SerializeField] private string isJumpingParameter = "isJumping";
    [SerializeField] private string isFallingParameter = "isFalling";
    [SerializeField] private string isGroundedParameter = "isGrounded";
    [SerializeField] private float movementThreshold = 0.1f;
    private float currentInputMagnitude;
    private float targetInputMagnitude;

    [Header("Audio")]
[SerializeField] private AudioSource audioSource;
[SerializeField] private AudioClip walkingClip;
[SerializeField] private AudioClip jumpingClip;
[SerializeField] private float stepInterval = 0.5f;

private float stepTimer;


    [Header("Coyote Time")]
    [SerializeField] private float coyoteTime = 0.15f;
    private float coyoteTimeCounter;
    private bool wasGrounded;

    private CharacterController controller;
    public Vector3 velocity;
    private bool isGrounded;
    private float currentSpeed;
    private Transform cameraTransform;
    private Vector3 rootMotionMovement;
    private Vector3 airMovement;

    [Header("Jump Settings")]
    [SerializeField] private float jumpMovementDamping = 0.6f;

    private PlatformTriggerHandler currentPlatform;
private Vector3 platformDelta;

[HideInInspector] public bool canMove = true;
public void SetPlatformHandler(PlatformTriggerHandler platform)
{
    currentPlatform = platform;
}


public void ApplyPlatformMotion(Vector3 platformDelta)
{
    controller.Move(platformDelta);
}

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        cameraTransform = Camera.main.transform;
        currentSpeed = walkSpeed;
        
        if (groundCheck == null)
        {
            groundCheck = new GameObject("Ground Check").transform;
            groundCheck.parent = transform;
            groundCheck.localPosition = Vector3.zero;
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
    }

    private void OnAnimatorMove()
{
    if (!animator || !controller) return;

    if (isGrounded)
    {
        float speedMultiplier = currentSpeed / walkSpeed;
        rootMotionMovement = animator.deltaPosition * speedMultiplier;
    }
}


    private void Update()
    {
        bool sphereCheck = Physics.CheckSphere(groundCheck.position, groundDistance, groundMask);
        bool rayCheck = Physics.Raycast(groundCheck.position, Vector3.down, groundDistance, groundMask);
        isGrounded = sphereCheck || rayCheck || controller.isGrounded;
        
        HandleAnimationStates();
        HandleMovement();
        HandleJump();
        HandleGravity();
        ApplyFinalMovement();

        wasGrounded = isGrounded;
    }

    private void HandleAnimationStates()
    {
        if (animator == null) return;

        animator.SetBool(isGroundedParameter, isGrounded);

        if (!isGrounded && velocity.y < 0)
        {
            animator.SetBool(isJumpingParameter, false);
        }
        

        bool isFalling = !isGrounded && velocity.y < 0;
        animator.SetBool(isFallingParameter, isFalling);

        if (isGrounded)
        {
            bool isActuallyMoving = currentInputMagnitude > movementThreshold;
            animator.SetBool(isMovingParameter, isActuallyMoving);

            if (isActuallyMoving)
            {
                animator.SetFloat(blendTreeParameter, currentInputMagnitude);
            }
        }
    }

    private void HandleMovement()
{
    float horizontal = Input.GetAxis("Horizontal");
    float vertical = Input.GetAxis("Vertical");

    // Calculate input magnitude for animations
    targetInputMagnitude = Mathf.Clamp01(new Vector2(horizontal, vertical).magnitude);
    currentInputMagnitude = Mathf.MoveTowards(
        currentInputMagnitude,
        targetInputMagnitude,
        (targetInputMagnitude > currentInputMagnitude ? acceleration : deceleration) * Time.deltaTime
    );

    // Only process movement if we have input OR we're grounded
    bool shouldProcessMovement = (horizontal != 0 || vertical != 0) || isGrounded;
    
    if (shouldProcessMovement)
    {
        // Get camera-relative movement direction
        Vector3 moveDirection = new Vector3(horizontal, 0, vertical).normalized;
        moveDirection = cameraTransform.TransformDirection(moveDirection);
        moveDirection.y = 0;

        if (moveDirection.magnitude > 0.1f)
        {
            // Rotate to face movement direction
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.Euler(0, targetRotation.eulerAngles.y, 0),
                rotationSpeed * Time.deltaTime
            );

            // Handle air movement only if there's input
            if (!isGrounded && (horizontal != 0 || vertical != 0))
            {
                airMovement = moveDirection * walkSpeed * airControl * jumpMovementDamping;
            }
        }
        else if (!isGrounded)
        {
            // No movement input in air - gradually reduce existing air movement
            airMovement = Vector3.Lerp(airMovement, Vector3.zero, Time.deltaTime * 5f);
        }
    }
    else if (!isGrounded)
    {
        // No input and in air - quickly stop all air movement
        airMovement = Vector3.Lerp(airMovement, Vector3.zero, Time.deltaTime * 10f);
    }

    // Set current speed based on sprint input (only when grounded)
    if (isGrounded)
    {
        currentSpeed = Input.GetKey(KeyCode.LeftShift) ? runSpeed : walkSpeed;
    }
    else
    {
        // Maintain walk speed in air (sprint doesn't apply)
        currentSpeed = walkSpeed;
    }

    if (isGrounded && currentInputMagnitude > movementThreshold)
{
    stepTimer += Time.deltaTime;
    if (stepTimer >= stepInterval && walkingClip != null && !audioSource.isPlaying)
    {
        audioSource.clip = walkingClip;
        audioSource.loop = false; // or true, if it's a looped clip
        audioSource.Play();
        stepTimer = 0f;
    }
}

else
{
    stepTimer = stepInterval; // Reset so it triggers quickly again on next movement
}

}

    private void HandleJump()
    {
        
        // Coyote time logic
        if (isGrounded)
        {
            coyoteTimeCounter = coyoteTime;
        }
        else
        {
            coyoteTimeCounter -= Time.deltaTime;
        }

        if (Input.GetButtonDown("Jump") && (isGrounded || coyoteTimeCounter > 0))
        {
            velocity.y = Mathf.Sqrt(jumpForce * 2f * gravity);
            coyoteTimeCounter = 0;
            
            if (jumpingClip != null && audioSource != null)
{
    audioSource.PlayOneShot(jumpingClip);
}

    
            // Force the jumping animation to play immediately
            animator.SetBool(isJumpingParameter, true);
            animator.Play("Jumping", 0, 0f); // Replace "Jump" with your exact jump animation state name
        }
    }

    private void HandleGravity()
    {
        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }
        velocity.y -= gravity * Time.deltaTime;
    }

    private void ApplyFinalMovement()
{
    Vector3 finalMove = Vector3.zero;
    
    // Always apply platform movement directly if there's a platform
    if (currentPlatform != null)
    {
        controller.Move(platformDelta);
    }

    if (isGrounded)
    {
        // Horizontal movement from root motion
        Vector3 horizontalMove = rootMotionMovement;
        horizontalMove.y = 0;
        
        finalMove = horizontalMove + velocity * Time.deltaTime;
    }
    else
    {
        finalMove = (airMovement + velocity) * Time.deltaTime;
    }

    controller.Move(finalMove);
}

public void DisablePlayerMovement(PlayerMovement playerMovement)
{
    playerMovement.canMove = false;
    playerMovement.velocity = Vector3.zero;
    
    // Keep the component enabled so camera controls still work
    // but player can't move or jump
    
    // Show cursor
    Cursor.lockState = CursorLockMode.None;
    Cursor.visible = true;
}

    private void OnDrawGizmos()
    {
        if (showGroundCheckGizmo && groundCheck != null)
        {
            Gizmos.color = isGrounded ? Color.green : Color.red;
            Gizmos.DrawSphere(groundCheck.position, groundDistance);
            Gizmos.DrawLine(groundCheck.position, groundCheck.position + Vector3.down * groundDistance);
        }
    }
}
