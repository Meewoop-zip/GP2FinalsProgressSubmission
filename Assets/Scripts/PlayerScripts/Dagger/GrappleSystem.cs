using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Right-click grapple: picks the best dagger near the cursor, pulls the player to it,
// applies a slingshot boost, and tracks the air chain. A Shatter-Catch also stuns the boss.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PlayerMovement))]
[RequireComponent(typeof(PlayerDash))]
[RequireComponent(typeof(GroundCheck))]
[RequireComponent(typeof(DaggerThrower))]
[RequireComponent(typeof(AimPointer))]
public class GrappleSystem : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private InputActionReference grappleAction;

    [Header("Settings")]
    [SerializeField] private GrappleSettings settings;

    [Header("Optional")]
    [Tooltip("Needed for boss immunity during a Shatter-Catch, and to cancel the grapple on death.")]
    [SerializeField] private PlayerHealth health;

    private Rigidbody2D rb;
    private PlayerMovement movement;
    private PlayerDash dash;
    private GroundCheck ground;
    private DaggerThrower thrower;
    private AimPointer aim;
    private WaitForSeconds throwPauseWait;

    public Dagger Target => target; // the tether reads this
    private Dagger target;
    private bool isGrappling;
    private bool isThrowing; // the short pause at the boss during a Shatter-Catch
    private bool holdingBossImmunity;
    private float pullTimer;
    private float originalGravityScale;
    private Vector2 lastPullDirection;
    private int airChain;

    private float lastContactTime;
    private bool vaultReady;

    public bool IsGrappling => isGrappling;
    public int AirChain => airChain;



    // Observer pattern: the Style system, audio, VFX and the animator listen to these
    public event Action GrappleStarted;
    public event Action<DaggerOutcome> GrappleCompleted; // fires for every completed grapple
    public event Action ShatterThrowStarted;             // animator hook: the player throws the cracked dagger
    public event Action ShatterCaught;                   // after the pause: boss stunned, boost applied
    public event Action<int> AirChainChanged;            // grapples since last touching ground (0 = reset)
    public event Action GrappleVaulted;                  // jumped within the vault window after contact
    public event Action GrappleEnded;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        movement = GetComponent<PlayerMovement>();
        dash = GetComponent<PlayerDash>();
        ground = GetComponent<GroundCheck>();
        thrower = GetComponent<DaggerThrower>();
        aim = GetComponent<AimPointer>();

        if (grappleAction == null) Debug.LogError("GrappleSystem: grappleAction is not assigned.", this);
        if (settings == null) Debug.LogError("GrappleSystem: GrappleSettings is not assigned.", this);
        if (health == null) Debug.LogWarning("GrappleSystem: no PlayerHealth assigned, boss immunity will not work.", this);

        if (settings != null) throwPauseWait = new WaitForSeconds(settings.ShatterThrowPause);
    }

    void OnEnable()
    {
        if (grappleAction != null)
        {
            grappleAction.action.Enable();
            grappleAction.action.performed += OnGrapplePerformed;
        }

        ground.Landed += OnLanded;
        movement.Jumped += OnPlayerJumped;
        if (health != null) health.Died += OnPlayerDied;
    }

    void OnDisable()
    {
        EndGrapple(true); // never leave the player without gravity or stuck locked

        if (grappleAction != null)
        {
            grappleAction.action.performed -= OnGrapplePerformed;
            grappleAction.action.Disable();
        }

        ground.Landed -= OnLanded;
        movement.Jumped -= OnPlayerJumped;
        if (health != null) health.Died -= OnPlayerDied;
    }

    private void OnGrapplePerformed(InputAction.CallbackContext context)
    {
        TryGrapple();
    }

    private void TryGrapple()
    {
        if (settings == null || isGrappling) return;
        if (health != null && health.IsDead) return;
        if (movement.IsMovementLocked && !dash.IsDashing) return;

        Dagger best = FindBestDagger();
        if (best == null) return;

        if (dash.IsDashing) dash.CancelDash(); // the grapple takes over from a dash

        StartGrapple(best);
    }

    // Soft aim-assist: a dagger counts if it is near the cursor OR roughly in the cursor's direction.
    // Of those, the one closest to the cursor wins. Flying daggers count too.
    private Dagger FindBestDagger()
    {
        Vector2 playerPosition = rb.position;
        Vector2 cursor = aim.WorldPoint;
        Vector2 aimDirection = cursor - playerPosition;

        IReadOnlyList<Dagger> daggers = thrower.ActiveDaggers;
        Dagger best = null;
        float bestCursorDistance = float.MaxValue;

        for (int i = 0; i < daggers.Count; i++)
        {
            Dagger candidate = daggers[i];
            if (!candidate.IsGrappleable) continue;

            Vector2 point = candidate.GrapplePoint;
            Vector2 toDagger = point - playerPosition;
            if (toDagger.magnitude > settings.MaxGrappleDistance * PlayerStats.GrappleReachMultiplier) continue;

            float cursorDistance = Vector2.Distance(point, cursor);
            bool nearCursor = cursorDistance <= settings.MagnetRadius;
            bool inCone = Vector2.Angle(aimDirection, toDagger) <= settings.MagnetAngle;
            if (!nearCursor && !inCone) continue;

            if (cursorDistance < bestCursorDistance)
            {
                best = candidate;
                bestCursorDistance = cursorDistance;
            }
        }

        return best;
    }

    private void StartGrapple(Dagger dagger)
    {
        target = dagger;
        dagger.Grab(); // freezes it so the pull has a fixed target

        isGrappling = true;
        isThrowing = false;
        pullTimer = 0f;
        lastPullDirection = (dagger.GrapplePoint - rb.position).normalized;

        originalGravityScale = rb.gravityScale; // remembered so we can restore it
        rb.gravityScale = 0f;
        movement.SetMovementLocked(true);

        // Grappling a cracked dagger makes the player immune to the boss for the whole pull
        if (dagger.IsCracked && health != null)
        {
            health.SetBossImmuneHeld(true);
            holdingBossImmunity = true;
        }

        GrappleStarted?.Invoke();
    }

    void FixedUpdate()
    {
        if (!isGrappling) return;

        // During the Shatter-Catch pause the player hangs in place
        if (isThrowing)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        // The dagger was lost during the pull: let go but keep momentum
        if (target == null || !target.IsGrappleable)
        {
            EndGrapple(true);
            return;
        }

        pullTimer += Time.fixedDeltaTime;

        Vector2 toTarget = target.GrapplePoint - rb.position;

        if (toTarget.magnitude <= settings.ContactDistance)
        {
            CompleteGrapple();
            return;
        }

        if (pullTimer >= settings.MaxPullTime)
        {
            EndGrapple(true);
            return;
        }

        lastPullDirection = toTarget.normalized;
        rb.linearVelocity = lastPullDirection * settings.PullSpeed * PlayerStats.GrappleSpeedMultiplier;
    }

    private void CompleteGrapple()
    {
        Dagger caught = target;
        BossChaser boss = caught.CrackedBoss; // read BEFORE Collect, which clears it
        DaggerOutcome outcome = caught.Collect();
        target = null;

        airChain++;
        float multiplier = Mathf.Min(1f + (airChain - 1) * settings.ChainMultiplierStep, settings.MaxChainMultiplier);

        // The boost is ADDED to the carried velocity, so momentum is never zeroed
        Vector2 boostDirection = (lastPullDirection + Vector2.up * settings.UpwardBias).normalized;
        Vector2 boost = boostDirection * settings.SlingshotBoost * multiplier;

        AirChainChanged?.Invoke(airChain);
        GrappleCompleted?.Invoke(outcome);

        if (outcome == DaggerOutcome.Shattered)
            StartCoroutine(ShatterThrowRoutine(boss, boost));
        else
            FinishGrapple(rb.linearVelocity, boost);
    }

    // Placeholder for the throw animation: a short pause, then the boss is stunned and the boost is applied
    private IEnumerator ShatterThrowRoutine(BossChaser boss, Vector2 boost)
    {
        isThrowing = true;
        Vector2 carriedVelocity = rb.linearVelocity;
        rb.linearVelocity = Vector2.zero;

        ShatterThrowStarted?.Invoke();
        yield return throwPauseWait;

        if (!isGrappling) yield break; // the player died or the component was switched off during the pause

        if (boss != null) boss.Stun();
        ShatterCaught?.Invoke();

        FinishGrapple(carriedVelocity, boost);
    }

    private void FinishGrapple(Vector2 carriedVelocity, Vector2 boost)
    {
        movement.ResetAirJumps();
        EndGrapple(true);

        rb.linearVelocity = carriedVelocity + boost;

        lastContactTime = Time.time;
        vaultReady = true;
    }

    private void EndGrapple(bool unlockMovement)
    {
        if (!isGrappling) return;

        isGrappling = false;
        isThrowing = false;

        if (target != null)
        {
            target.Release(); // a failed pull lets the dagger carry on
            target = null;
        }

        rb.gravityScale = originalGravityScale;
        if (unlockMovement) movement.SetMovementLocked(false);

        if (holdingBossImmunity && health != null)
        {
            health.SetBossImmuneHeld(false);
            health.ExtendBossImmunity(settings != null ? settings.BossImmunityTail : 0f);
        }
        holdingBossImmunity = false;
        GrappleEnded?.Invoke();
    }

    private void OnLanded()
    {
        if (airChain == 0) return;

        airChain = 0;
        AirChainChanged?.Invoke(0);
    }

    // Grapple Vault: a jump shortly after grapple contact
    private void OnPlayerJumped()
    {
        if (!vaultReady || settings == null) return;
        vaultReady = false;

        if (Time.time - lastContactTime <= settings.VaultWindow)
        {
            Debug.Log("Grapple Vault!"); // temporary, remove once the Style system listens to the event
            GrappleVaulted?.Invoke();
        }
    }

    // Do NOT unlock movement here: the GameManager has frozen the player for the death
    private void OnPlayerDied()
    {
        StopAllCoroutines();
        EndGrapple(false);
    }
}