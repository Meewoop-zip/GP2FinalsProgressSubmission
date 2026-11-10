using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Attach to the Player. Handles walking and jumping only.
// Dash and drop-through are separate components (composition over one giant Player script).
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(GroundCheck))]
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
    [Tooltip("Seconds before landing where a jump press is remembered.")]
    [SerializeField] private float jumpBufferTime = 0.12f;
    [Tooltip("Releasing jump early multiplies upward speed by this (lower = shorter hop).")]
    [SerializeField, Range(0f, 1f)] private float jumpCutMultiplier = 0.5f;
    [Tooltip("Extra gravity while falling so jumps feel snappy.")]
    [SerializeField] private float fallGravityMultiplier = 1.6f;

    [Header("Visuals")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    private Rigidbody2D rb;
    private GroundCheck ground;

    private bool movementLocked;
    private float coyoteCounter;
    private float jumpBufferCounter;

    // Read-only info for other components (PlayerDash uses these)
    public float MoveSpeed => moveSpeed;
    public int FacingDirection { get; private set; } = 1;
    public bool IsMovementLocked => movementLocked;
    public void SetMovementLocked(bool locked) => movementLocked = locked;

    // Observer pattern: audio and animation will listen to this later
    public event Action Jumped;

    // You can jump if you were grounded recently AND you are not already moving upward.
    private bool CanJump => coyoteCounter > 0f && rb.linearVelocity.y <= 0.1f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        ground = GetComponent<GroundCheck>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

        if (moveAction == null || jumpAction == null)
            Debug.LogError("PlayerMovement: moveAction or jumpAction is not assigned.", this);
    }

    void OnEnable()
    {
        if (moveAction == null || jumpAction == null) return;

        moveAction.action.Enable();
        jumpAction.action.Enable();
        jumpAction.action.performed += OnJump;
        jumpAction.action.canceled += OnJumpReleased;
    }

    void OnDisable()
    {
        if (moveAction == null || jumpAction == null) return;

        jumpAction.action.performed -= OnJump;
        jumpAction.action.canceled -= OnJumpReleased;
        moveAction.action.Disable();
        jumpAction.action.Disable();
    }

    void Update()
    {
        // Timers counted down every frame
        coyoteCounter = ground.IsGrounded ? coyoteTime : Mathf.Max(0f, coyoteCounter - Time.deltaTime);
        jumpBufferCounter = Mathf.Max(0f, jumpBufferCounter - Time.deltaTime);

        // A jump was pressed just before landing: do it now
        if (jumpBufferCounter > 0f && !movementLocked && CanJump)
            DoJump();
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

        float input = moveAction.action.ReadValue<Vector2>().x;
        float targetX = input * moveSpeed;

        // Speed up when pushing a direction, slow down when letting go. Weaker control in the air.
        float rate = Mathf.Abs(input) > 0.1f ? acceleration : deceleration;
        if (!ground.IsGrounded) rate *= airControl;

        float newX = Mathf.MoveTowards(rb.linearVelocity.x, targetX, rate * Time.fixedDeltaTime);
        rb.linearVelocity = new Vector2(newX, rb.linearVelocity.y);

        if (Mathf.Abs(input) > 0.1f)
        {
            FacingDirection = input > 0f ? 1 : -1;
            if (spriteRenderer != null) spriteRenderer.flipX = FacingDirection < 0;
        }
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
        if (movementLocked) return;

        if (CanJump)
            DoJump();
        else
            jumpBufferCounter = jumpBufferTime; // remember the press in case we land in a moment
    }

    // Variable jump height: letting go early cuts the jump short
    void OnJumpReleased(InputAction.CallbackContext context)
    {
        if (rb.linearVelocity.y > 0f)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);
    }

    private void DoJump()
    {
        coyoteCounter = 0f;
        jumpBufferCounter = 0f;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        Jumped?.Invoke();
    }
}