using System;
using UnityEngine;

// Attach to the Player.
// Answers one question for the other player scripts: "am I standing on something?"
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class GroundCheck : MonoBehaviour
{
    [Header("Ground Check")]
    [Tooltip("SOLID ground only (Ground layer). Do NOT include one-way platforms or trigger layers like spikes and checkpoints.")]
    [SerializeField] private LayerMask groundLayers;
    [Tooltip("One-way platforms only (Platform layer). These are skipped while the player is passing through platforms.")]
    [SerializeField] private LayerMask platformLayers;
    [Tooltip("How far below the feet we look.")]
    [SerializeField] private float checkDistance = 0.1f;
    [Tooltip("Width of the check compared to the player collider. Under 1 so the sides of walls never count as ground.")]
    [SerializeField, Range(0.1f, 1f)] private float widthRatio = 0.8f;
    [Tooltip("Moving upward faster than this means NOT grounded (stops rising through a one-way platform from counting as ground).")]
    [SerializeField] private float maxUpwardSpeed = 0.1f;

    private Rigidbody2D rb;
    private Collider2D col;
    private bool platformsIgnored;

    public bool IsGrounded { get; private set; }

    // The collider the player is standing on (null when in the air)
    public Collider2D CurrentGround { get; private set; }

    // Observer pattern: audio, animation and VFX can listen to this later
    public event Action Landed;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();

        if (groundLayers.value == 0 && platformLayers.value == 0)
            Debug.LogWarning("GroundDetector: both layer masks are empty, the player will never be grounded.", this);
    }

    // Physics queries belong in FixedUpdate
    void FixedUpdate()
    {
        bool wasGrounded = IsGrounded;

        Collider2D hit = FindGround();
        bool standing = hit != null && rb.linearVelocity.y <= maxUpwardSpeed;

        IsGrounded = standing;
        CurrentGround = standing ? hit : null;

        if (IsGrounded && !wasGrounded)
            Landed?.Invoke();
    }

    // A thin box just under the feet, slightly narrower than the player.
    // Solid ground is checked first. Platforms are only checked when we are NOT passing through them.
    private Collider2D FindGround()
    {
        Bounds b = col.bounds;
        Vector2 size = new Vector2(b.size.x * widthRatio, checkDistance);
        Vector2 center = new Vector2(b.center.x, b.min.y - checkDistance * 0.5f);

        Collider2D hit = Physics2D.OverlapBox(center, size, 0f, groundLayers);

        if (hit == null && !platformsIgnored)
            hit = Physics2D.OverlapBox(center, size, 0f, platformLayers);

        return hit;
    }

    // PlatformDropThrough turns this on while the player passes through platforms,
    // so a platform we are falling through never counts as ground.
    public void SetPlatformsIgnored(bool value)
    {
        platformsIgnored = value;
    }

    // Select the Player in the Scene view to see the check box (green = grounded, red = in the air)
    void OnDrawGizmosSelected()
    {
        Collider2D c = GetComponent<Collider2D>();
        if (c == null) return;

        Bounds b = c.bounds;
        Gizmos.color = IsGrounded ? Color.green : Color.red;
        Gizmos.DrawWireCube(
            new Vector3(b.center.x, b.min.y - checkDistance * 0.5f, 0f),
            new Vector3(b.size.x * widthRatio, checkDistance, 0f));
    }
}