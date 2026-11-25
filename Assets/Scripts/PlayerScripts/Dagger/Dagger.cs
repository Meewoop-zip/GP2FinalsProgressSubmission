using System;
using System.Collections;
using UnityEngine;

public enum DaggerState { InQuiver, Flying, Hovering, Embedded, Cracked, Falling }

// What happened to a dagger when it left play
public enum DaggerOutcome { Recovered, OnCooldown, Shattered }

// One dagger. Flies, sticks to walls and ground, cracks off the boss, or (hover throw) hovers then falls.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class Dagger : MonoBehaviour
{
    private DaggerSettings settings;
    private Rigidbody2D rb;
    private Collider2D col;
    private SpriteRenderer spriteRenderer;

    private TrailRenderer trailRenderer;
    private Color defaultColor = Color.white;

    private DaggerState state = DaggerState.InQuiver;
    private Vector2 direction;
    private Vector2 startPosition;
    private Vector2 anchorPoint;

    private bool isGrabbed;
    private bool grabbedWhileFlying;
    private bool isDecelerating;
    private float grabDeceleration;

    private bool isHoverThrow;
    private float flightSpeed;
    private float travelDistance;

    private WaitForSeconds hoverWait;
    private WaitForSeconds embeddedWait;
    private float appliedLifetimeMultiplier = -1f;
    private WaitForSeconds crackedWait;
    private float hoverElapsed;
    private float spinStartAngle;
    private float spinTotalAngle;
    private WaitForSeconds fallWait;

    public DaggerState State => state;
    public bool IsGrappleable => state == DaggerState.Flying || state == DaggerState.Hovering
                              || state == DaggerState.Falling || state == DaggerState.Embedded
                              || state == DaggerState.Cracked;
    public bool IsCracked => state == DaggerState.Cracked;
    public bool IsAnchored => state == DaggerState.Embedded;
    public bool IsHoverThrow => isHoverThrow;

    public Vector2 Position => transform.position;

    // Where the player is pulled to. For an embedded dagger this is a point on the surface, not inside the wall.
    public Vector2 GrapplePoint => state == DaggerState.Embedded ? anchorPoint : (Vector2)transform.position;

    // The boss that cracked this dagger (so the Shatter-Catch can stun it)
    public BossChaser CrackedBoss { get; private set; }

    // Observer pattern: the Style system, audio and VFX can listen to these
    public event Action<Dagger> BecameEmbedded;
    public event Action<Dagger> BecameCracked;
    public event Action<Dagger, DaggerOutcome, float> Retired; // dagger, outcome, cooldown seconds

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        trailRenderer = GetComponent<TrailRenderer>();
        col.isTrigger = true; // detects hits without bouncing physically

        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null) defaultColor = spriteRenderer.color;
    }

    // Called once by the DaggerThrower after it creates this dagger
    public void Initialize(DaggerSettings newSettings)
    {
        settings = newSettings;

        if (settings == null)
        {
            Debug.LogError("Dagger: DaggerSettings is missing.", this);
            return;
        }

        RefreshLifetimeWaits();
        crackedWait = new WaitForSeconds(settings.CrackedMaxLifetime);
        fallWait = new WaitForSeconds(settings.HoverFallTimeout);
    }

    // Left-click throw: flies in a straight line up to the max range
    public void Launch(Vector2 origin, Vector2 aimDirection)
    {
        BeginFlight(origin, aimDirection, settings.FlightSpeed, settings.MaxRange, false);
    }

    // Right-click throw: flies to a point, hovers, then falls and embeds
    public void LaunchHover(Vector2 origin, Vector2 aimDirection, float distance)
    {
        BeginFlight(origin, aimDirection, settings.HoverThrowSpeed, distance, true);
    }

    private void BeginFlight(Vector2 origin, Vector2 aimDirection, float speed, float distance, bool hoverThrow)
    {
        if (settings == null || state != DaggerState.InQuiver) return;

        gameObject.SetActive(true);

        direction = aimDirection.normalized;
        startPosition = origin;

        flightSpeed = Mathf.Max(1f, speed + PlayerStats.DaggerSpeedBonus);
        RefreshLifetimeWaits();

        travelDistance = distance;
        isHoverThrow = hoverThrow;
        isGrabbed = false;
        hoverElapsed = 0f;
        grabbedWhileFlying = false;
        isDecelerating = false;
        CrackedBoss = null;

        if (spriteRenderer != null) { spriteRenderer.color = hoverThrow ? settings.HoverThrowTint : defaultColor; } //Tints blue if hover throw, else it tints default color
        if (trailRenderer != null) { trailRenderer.startColor = trailRenderer.endColor = hoverThrow ? settings.HoverThrowTint : defaultColor; }

        transform.position = origin;
        transform.rotation = Quaternion.FromToRotation(Vector3.right, direction); // sprite points right

        rb.bodyType = RigidbodyType2D.Kinematic; // moved by velocity, no gravity
        rb.gravityScale = 0f;
        rb.angularVelocity = 0f;
        rb.linearVelocity = direction * flightSpeed;

        state = DaggerState.Flying;
    }

    // "Daggers expire faster" scales the hover and embedded waits. Rebuilt only when the value changes.
    private void RefreshLifetimeWaits()
    {
        float multiplier = PlayerStats.DaggerLifetimeMultiplier;
        if (Mathf.Approximately(multiplier, appliedLifetimeMultiplier)) return;

        appliedLifetimeMultiplier = multiplier;
        hoverWait = new WaitForSeconds(settings.HoverTime * multiplier);
        embeddedWait = new WaitForSeconds(settings.EmbeddedLifetime * multiplier);
    }

    void FixedUpdate()
    {
        if (isGrabbed)
        {
            if (isDecelerating)
            {
                Vector2 slowed = Vector2.MoveTowards(rb.linearVelocity, Vector2.zero, grabDeceleration * Time.fixedDeltaTime);
                rb.linearVelocity = slowed;
                if (slowed == Vector2.zero) isDecelerating = false;
            }
            return;
        }

        // A hover dagger spins in place until it is time to fall
        if (state == DaggerState.Hovering && isHoverThrow)
        {
            UpdateHoverSpin();
            return;
        }

        if (state != DaggerState.Flying) return;

        if (isHoverThrow) ApplyArrivalSlowdown();

        if (Vector2.Distance(startPosition, (Vector2)transform.position) >= travelDistance)
            Hover();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (settings == null) return;

        int layer = other.gameObject.layer;

        // A grabbed flying dagger is still coasting to a stop: it can still hit a wall and become an anchor
        if (isGrabbed)
        {
            if (grabbedWhileFlying && state == DaggerState.Hovering
                && InMask(settings.EmbedLayers, layer) && !IsLeavingSurface(other))
            {
                Embed(other);
            }
            return;
        }

        if (state == DaggerState.Flying)
        {
            if (InMask(settings.EmbedLayers, layer))
            {
                if (!IsLeavingSurface(other)) Embed(other);
            }
            else if (!isHoverThrow && InMask(settings.BounceLayers, layer))
            {
                BossChaser hitBoss = other.GetComponentInParent<BossChaser>();
                if (hitBoss != null && hitBoss.IsAttacking) return; // the boss is attacking: the dagger passes through

                Crack(other);
            }
        }
        else if (state == DaggerState.Falling)
        {
            if (InMask(settings.EmbedLayers, layer)) Embed(other); // landed: becomes an anchor
        }
        else if (state == DaggerState.Cracked)
        {
            if (InMask(settings.GroundLayers, layer)) { Retire(DaggerOutcome.OnCooldown, settings.TimeoutCooldown); }
                 // landed without being grappled
        }
    }

    // True if the dagger was launched from right at this surface and is travelling away from it
    // (for example, thrown from a wall the player is hugging). Uses the wall's bounds,
    // so it does not depend on the overlap normal. Works for axis-aligned blocks.
    private bool IsLeavingSurface(Collider2D other)
    {
        Vector2 origin = startPosition;

        // Thrown from far away: a normal hit
        if (Vector2.Distance(other.ClosestPoint(origin), origin) > 1f) return false;

        Bounds b = other.bounds;

        // How far inside each face the origin is. The smallest value is the face it is closest to
        // (negative = outside that face).
        float left = origin.x - b.min.x;
        float right = b.max.x - origin.x;
        float bottom = origin.y - b.min.y;
        float top = b.max.y - origin.y;

        Vector2 normal = Vector2.left;
        float smallest = left;

        if (right < smallest) { smallest = right; normal = Vector2.right; }
        if (bottom < smallest) { smallest = bottom; normal = Vector2.down; }
        if (top < smallest) { smallest = top; normal = Vector2.up; }

        // Moving out of that face (or along it) means the dagger is leaving the wall
        return Vector2.Dot(direction, normal) >= -0.01f;
    }

    private void Hover()
    {
        state = DaggerState.Hovering;
        rb.linearVelocity = Vector2.zero;

        if (!isHoverThrow)
        {
            StartCoroutine(ExpireAfter(hoverWait));
            return;
        }

        // Work out a spin that ends exactly pointing down (-90 degrees)
        hoverElapsed = 0f;
        spinStartAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        float sign = settings.SpinClockwise ? -1f : 1f;
        float toDown = Mathf.Repeat(sign * (-90f - spinStartAngle), 360f);
        spinTotalAngle = settings.SpinTurns * 360f + toDown;
    }


    private void StartFalling()
    {
        state = DaggerState.Falling;

        rb.bodyType = RigidbodyType2D.Dynamic; // gravity-affected
        rb.gravityScale = settings.HoverFallGravityScale;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.rotation = -90f; // point down, the sprite points right at 0

        StartCoroutine(ExpireAfter(fallWait)); // safety for pits
    }

    // Constant deceleration over the last few units, dagger stops exactly on its target
    private void ApplyArrivalSlowdown()
    {
        float slowDistance = Mathf.Min(settings.ArrivalSlowDistance, travelDistance * 0.6f);
        if (slowDistance < 0.01f) return;

        float travelled = Vector2.Distance(startPosition, (Vector2)transform.position);
        float remaining = Mathf.Max(0f, travelDistance - travelled);

        float speed = flightSpeed;
        if (remaining < slowDistance)
        {
            // v = v0 * sqrt(remaining / slowDistance) stops exactly at the target
            speed = Mathf.Max(settings.ArrivalMinSpeed, flightSpeed * Mathf.Sqrt(remaining / slowDistance));
            speed = Mathf.Min(speed, flightSpeed);
        }

        rb.linearVelocity = direction * speed;
    }

    private void UpdateHoverSpin()
    {
        hoverElapsed += Time.fixedDeltaTime;
        float t = Mathf.Clamp01(hoverElapsed / Mathf.Max(0.01f, settings.HoverThrowHoverTime));

        if (settings.SpinWhileHovering)
        {
            float eased = 1f - Mathf.Pow(1f - t, settings.SpinEase); // fast at first, slow at the end
            float sign = settings.SpinClockwise ? -1f : 1f;
            rb.rotation = spinStartAngle + sign * spinTotalAngle * eased;
        }

        if (t >= 1f) StartFalling();
    }

    private void Embed(Collider2D surface)
    {
        StopAllCoroutines();
        state = DaggerState.Embedded;
        grabbedWhileFlying = false; // it is an anchor now, so Release must not send it flying again
        isDecelerating = false;

        rb.bodyType = RigidbodyType2D.Kinematic; // stays put (a falling dagger was Dynamic)
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        // Work out a grapple point on the surface, pushed slightly outside it
        ColliderDistance2D gap = col.Distance(surface);
        Vector2 outward = gap.isValid ? gap.normal : -direction;
        float depth = gap.isValid ? Mathf.Max(0f, -gap.distance) : 0f; // how far inside the surface we are
        anchorPoint = rb.position + outward * (depth + settings.AnchorSurfaceOffset);

        if (settings.EmbeddedLifetime > 0f && !isGrabbed) { StartCoroutine(ExpireAfter(embeddedWait)); }// a grabbed dagger restarts this in Release() 

        BecameEmbedded?.Invoke(this);
    }

    private void Crack(Collider2D boss)
    {
        StopAllCoroutines();
        state = DaggerState.Cracked;
        CrackedBoss = boss.GetComponentInParent<BossChaser>();

        float sideways = direction.x >= 0f ? 1f : -1f; // bounce the way it was travelling

        if (spriteRenderer != null) { spriteRenderer.color = settings.ShatteredTint; }
        if (trailRenderer != null) { trailRenderer.startColor = trailRenderer.endColor = settings.ShatteredTint; }

        rb.bodyType = RigidbodyType2D.Dynamic; // gravity-affected from now on
        rb.gravityScale = settings.BallisticGravityScale;
        rb.linearVelocity = new Vector2(sideways * settings.BounceForward, settings.BounceUp);
        rb.angularVelocity = -sideways * settings.BounceSpin; // tomahawk spin

        StartCoroutine(ExpireAfter(crackedWait));
        BecameCracked?.Invoke(this);
    }

    // The grapple locks onto this dagger. A moving dagger slows to a stop over a short carry distance,
    // so the pull has a fixed target but the dagger still looks like it was travelling.
    public void Grab()
    {
        if (!IsGrappleable) return;

        grabbedWhileFlying = state == DaggerState.Flying;
        Vector2 carriedVelocity = rb.linearVelocity; // read BEFORE changing the body type

        isGrabbed = true;
        StopAllCoroutines(); // pauses its expiry timer

        if (state == DaggerState.Flying) state = DaggerState.Hovering;

        if (state == DaggerState.Cracked || state == DaggerState.Falling)
        {
            rb.bodyType = RigidbodyType2D.Kinematic; // no gravity while the player is pulled in
            rb.linearVelocity = carriedVelocity;
            if (state == DaggerState.Falling || !settings.CrackedKeepsSpinning) rb.angularVelocity = 0f;
        }
        else
        {
            rb.angularVelocity = 0f;
        }

        float speed = carriedVelocity.magnitude;
        if (settings.GrabCarryDistance > 0.01f && speed > 0.01f)
        {
            // Stopping from speed v over distance d needs a deceleration of v squared over 2d
            grabDeceleration = (speed * speed) / (2f * settings.GrabCarryDistance);
            isDecelerating = true;
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
            isDecelerating = false;
        }
    }

    // The pull failed (timeout, cancelled): let the dagger carry on where it was
    public void Release()
    {
        if (!isGrabbed) return;
        isGrabbed = false;
        isDecelerating = false;

        // A dagger that was flying when grabbed carries on flying
        if (grabbedWhileFlying)
        {
            grabbedWhileFlying = false;
            state = DaggerState.Flying;
            rb.linearVelocity = direction * flightSpeed;
            return;
        }

        switch (state)
        {
            case DaggerState.Hovering:
                if (!isHoverThrow) StartCoroutine(ExpireAfter(hoverWait));
                break; // a hover dagger carries on from FixedUpdate
            case DaggerState.Embedded:
                if (settings.EmbeddedLifetime > 0f) StartCoroutine(ExpireAfter(embeddedWait));
                break;
            case DaggerState.Cracked:
                rb.bodyType = RigidbodyType2D.Dynamic; // falls again
                StartCoroutine(ExpireAfter(crackedWait));
                break;
            case DaggerState.Falling:
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.gravityScale = settings.HoverFallGravityScale;
                StartCoroutine(ExpireAfter(fallWait));
                break;
        }
    }

    // The player reached the dagger. Decides the outcome from what the dagger was.
    public DaggerOutcome Collect()
    {
        if (!IsGrappleable) return DaggerOutcome.OnCooldown;

        switch (state)
        {
            case DaggerState.Embedded:
                Retire(DaggerOutcome.Recovered, 0f);
                return DaggerOutcome.Recovered;

            case DaggerState.Cracked:
                Retire(DaggerOutcome.Shattered, 0f);
                return DaggerOutcome.Shattered;

            default: // Flying, Hovering or Falling: a mid-air grapple
                Retire(DaggerOutcome.OnCooldown, settings.MidAirGrappleCooldown);
                return DaggerOutcome.OnCooldown;
        }
    }

    private IEnumerator ExpireAfter(WaitForSeconds wait)
    {
        yield return wait;
        Retire(DaggerOutcome.OnCooldown, settings.TimeoutCooldown);
    }

    private void Retire(DaggerOutcome outcome, float cooldown)
    {
        StopAllCoroutines();

        state = DaggerState.InQuiver;
        isGrabbed = false;
        grabbedWhileFlying = false;
        isDecelerating = false;
        isHoverThrow = false;
        CrackedBoss = null;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        gameObject.SetActive(false); // pooled: hidden, not destroyed
        Retired?.Invoke(this, outcome, cooldown);
    }

    // True if the layer number is part of the LayerMask
    private static bool InMask(LayerMask mask, int layer)
    {
        return (mask.value & (1 << layer)) != 0;
    }
}