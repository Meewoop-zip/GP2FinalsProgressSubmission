using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Attach to the Player. Handles walking and jumping only.
public class PlayerMovement : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference jumpAction;

    [Header("Move")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float acceleration = 60f;
    [SerializeField] private float deceleration = 80f;
    [SerializeField, Range(0f, 1f)] private float airControl = 0.7f;

    [Header("Jump")]
    [SerializeField] private float jumpForce = 12f;
    [Tooltip("Seconds after leaving a ledge where you can still jump.")]
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private float fallGravityMultiplier = 1.6f;

    [Tooltip("Seconds before landing where a jump press is remembered.")]
    [SerializeField] private float jumpBufferTime = 0.12f;
    private float jumpBufferCounter;

    [Header("Air Jump")]
    [SerializeField] private float airJumpForce = 10f;
    [SerializeField] private int maxAirJumps = 1;

    [Tooltip("How slowly speed above Move Speed fades while airborne. Lets grapple slingshots keep their momentum.")]
    [SerializeField] private float overspeedDeceleration = 6f;

    private int airJumpsRemaining;
    private bool hasUsedGroundJump;
    private bool wasGroundedLastFrame;

    [Header("Visuals")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    private Rigidbody2D rb;
    private GroundCheck ground;
    private bool movementLocked;
    private float coyoteCounter;

    // Read-only info for other components (PlayerDash uses these)
    public float MoveSpeed => moveSpeed * PlayerStats.MoveSpeedMultiplier;
    public int FacingDirection { get; private set; } = 1;

    public bool IsMovementLocked => movementLocked;
    public void SetMovementLocked(bool locked) => movementLocked = locked;

    // Observer pattern: audio and animation will listen to this later
    public event Action Jumped;

    // You can jump if you were grounded recently AND you are not already moving upward.
    private bool CanJump => ground.IsGrounded ? !hasUsedGroundJump : (!hasUsedGroundJump && coyoteCounter > 0f) || airJumpsRemaining > 0;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        ground = GetComponent<GroundCheck>();
        if (spriteRenderer == null) { spriteRenderer = GetComponent<SpriteRenderer>(); }

        airJumpsRemaining = maxAirJumps;

    }

    void OnEnable()
    {
        if (jumpAction != null)
        {
            jumpAction.action.Enable();
            jumpAction.action.performed += OnJump;
        }

        if (moveAction != null)
        {
            moveAction.action.Enable();
        }

    }

    void OnDisable()
    {
        if (jumpAction != null)
        {
            jumpAction.action.performed -= OnJump;
            jumpAction.action.Disable();
        }

        if (moveAction != null)
        {
            moveAction.action.Disable();

        }

    }

    void Update()
    {

        bool isGrounded = ground.IsGrounded;

        // Timers counted down every frame

        if (isGrounded && !wasGroundedLastFrame)
        {
            airJumpsRemaining = maxAirJumps;
            hasUsedGroundJump = false;
        }

        if (isGrounded)
        {
            coyoteCounter = coyoteTime;
        }

        else
        {
            coyoteCounter = Mathf.Max(0f, coyoteCounter - Time.deltaTime);
        }

        wasGroundedLastFrame = isGrounded;

        jumpBufferCounter = Mathf.Max(0f, jumpBufferCounter - Time.deltaTime);//Decreases the jump buffer counter every frame, so it will eventually reach 0 if the player doesn't land in time.

        // A jump was pressed just before landing: do it now
        if (jumpBufferCounter > 0f && !movementLocked && CanJump)
        {
            DoJump();
        }

    }

    void FixedUpdate()
    {
        ApplyFallGravity();

        if (!movementLocked)
            HandleHorizontalMovement();
    }


    private void HandleHorizontalMovement()
    {
        if (moveAction == null) return;

        float speed = MoveSpeed;
        float input = moveAction.action.ReadValue<Vector2>().x;

        float targetX = input * speed;
        float rate = Mathf.Abs(input) > 0.1f ? acceleration : deceleration;

        if (!ground.IsGrounded) { rate *= airControl;}

        float currentX = rb.linearVelocity.x;
        bool overspeed = Mathf.Abs(currentX) > speed && (Mathf.Abs(input) < 0.1f || Mathf.Sign(input) == Mathf.Sign(currentX));

        if (overspeed && !ground.IsGrounded)
        {
            targetX = Mathf.Sign(currentX) * speed;
            rate = overspeedDeceleration;
        }


        if (overspeed && !ground.IsGrounded)
        {
            targetX = Mathf.Sign(currentX) * moveSpeed;
            rate = overspeedDeceleration;
        }

        float newX = Mathf.MoveTowards(rb.linearVelocity.x, targetX, rate * Time.fixedDeltaTime);

        rb.linearVelocity = new Vector2(newX, rb.linearVelocity.y);

        if (Mathf.Abs(input) > 0.1f) { UpdateFacingDirection(input); }
            
    }

    private void UpdateFacingDirection(float input)
    {
        FacingDirection = input > 0f ? 1 : -1;

        if (spriteRenderer != null)
            spriteRenderer.flipX = FacingDirection < 0;
    }


    // Extra downward pull while falling. Added to the velocity (not the gravityScale),
    // so it automatically becomes 0 during a dash, when PlayerDash sets gravityScale to 0.
    private void ApplyFallGravity()
    {
        if (rb.linearVelocity.y >= 0f) return;

        float extra = Physics2D.gravity.y * (fallGravityMultiplier - 1f) * rb.gravityScale * Time.fixedDeltaTime;
        rb.linearVelocity += new Vector2(0f, extra);
    }

    void OnJump(InputAction.CallbackContext context)
    {
        if (movementLocked)
        {
            return;
        }

        if (CanJump)
        {
            DoJump();
        }

        else
        {
            jumpBufferCounter = jumpBufferTime; // remember the press in case we land in a moment
        }

    }

    //Resets the jump variables and applies the jump force to the player. 

    public void ResetAirJumps()
    {
        airJumpsRemaining = maxAirJumps;
    }
    private void DoJump()
    {
        bool isAirJump = hasUsedGroundJump || coyoteCounter <= 0f && !ground.IsGrounded;

        coyoteCounter = 0f;// reset coyote time so we can't jump again until we land
        jumpBufferCounter = 0f; // reset jump buffer so we don't jump again until we land

        float currentJumpForce;

        if (isAirJump)
        {
            airJumpsRemaining--;
            currentJumpForce = airJumpForce;
        }
        else
        {
            hasUsedGroundJump = true;
            currentJumpForce = jumpForce;
        }

        rb.linearVelocity = new Vector2(rb.linearVelocity.x, currentJumpForce);

        Jumped?.Invoke();
    }
}