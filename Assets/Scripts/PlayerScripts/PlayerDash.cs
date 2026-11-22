using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Attach to the Player. A forward dash with a cooldown.
// The dash is a base ability now (no longer a mask). Relics can hook into the events later.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PlayerMovement))]
public class PlayerDash : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private InputActionReference dashAction;

    [Header("Dash Settings")]
    [SerializeField] private float dashSpeed = 18f;
    [SerializeField] private float dashDuration = 0.18f;
    [Tooltip("Seconds before the dash can be used again. Starts counting when the dash ends.")]
    [SerializeField] private float dashCooldown = 1f;

    [Header("VFX (optional)")]
    [SerializeField] private TrailRenderer dashTrail;

    private Rigidbody2D rb;
    private PlayerMovement movement;

    private bool isDashing;
    private float dashTimer;
    private float cooldownTimer;
    private float originalGravityScale;
    private Vector2 dashVelocity;

    public bool IsDashing => isDashing;
    public bool IsReady => !isDashing && cooldownTimer <= 0f;

    private float EffectiveCooldown => dashCooldown * PlayerStats.DashCooldownMultiplier;

    // For a future HUD cooldown bar: 1 = just used, 0 = ready
    public float CooldownNormalized
    {
        get
        {
            if (isDashing) return 1f;
            {
                return EffectiveCooldown > 0f ? cooldownTimer / EffectiveCooldown : 0f;
            }
            
        }
    }

    // Observer pattern: audio, VFX, HUD and relics can listen to these
    public event Action OnDashStarted;
    public event Action OnDashReady;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        movement = GetComponent<PlayerMovement>();

        if (dashAction == null)
            Debug.LogError("PlayerDash: dashAction is not assigned.", this);
        if (dashTrail != null)
            dashTrail.emitting = false;
    }

    void OnEnable()
    {
        if (dashAction == null) return;

        dashAction.action.Enable();
        dashAction.action.performed += OnDashPerformed;
    }

    void OnDisable()
    {
        // Never leave the player without gravity if this component is switched off mid-dash
        if (isDashing) EndDash();

        if (dashAction == null) return;

        dashAction.action.performed -= OnDashPerformed;
        dashAction.action.Disable();
    }

    // Cooldown is a simple timer counted down in Update
    void Update()
    {
        if (isDashing || cooldownTimer <= 0f) return;

        cooldownTimer -= Time.deltaTime;
        if (cooldownTimer <= 0f)
        {
            cooldownTimer = 0f;
            OnDashReady?.Invoke();
        }
    }

    // The dash itself runs in FixedUpdate because it sets physics velocity
    void FixedUpdate()
    {
        if (!isDashing) return;

        rb.linearVelocity = dashVelocity;

        dashTimer -= Time.fixedDeltaTime;
        if (dashTimer <= 0f)
            EndDash();
    }

    void OnDashPerformed(InputAction.CallbackContext context)
    {
        TryDash();
    }

    private void TryDash()
    {
        if (!IsReady || movement.IsMovementLocked) return;

        isDashing = true;
        dashTimer = dashDuration;
        dashVelocity = new Vector2(movement.FacingDirection * dashSpeed, 0f);

        // Remember the real gravity so we can restore it (works with any gravity value)
        originalGravityScale = rb.gravityScale;
        rb.gravityScale = 0f;

        movement.SetMovementLocked(true);
        if (dashTrail != null) dashTrail.emitting = true;

        OnDashStarted?.Invoke();
    }

    // Public so hit reactions can cancel a dash later
    public void CancelDash()
    {
        if (isDashing) EndDash();
    }

    private void EndDash()
    {
        isDashing = false;

        rb.gravityScale = originalGravityScale;
        // Leave the dash at running speed instead of stopping dead
        rb.linearVelocity = new Vector2(movement.FacingDirection * movement.MoveSpeed, 0f);

        movement.SetMovementLocked(false);
        if (dashTrail != null) dashTrail.emitting = false;

        cooldownTimer = EffectiveCooldown;
    }
}