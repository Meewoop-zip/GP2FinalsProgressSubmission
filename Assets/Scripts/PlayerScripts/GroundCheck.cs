using System;
using UnityEngine;

// Checks for ground and platforms below the player, and reports whether the player is grounded.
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

    [SerializeField] private Transform groundCheckBox;

    [Header("Debug")]
    [SerializeField] private bool showGroundCheckGizmo = true;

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

        Collider2D contact = FindGround();
        bool standing = contact != null && rb.linearVelocity.y <= maxUpwardSpeed;

        IsGrounded = standing;
        CurrentGround = standing ? contact : null;

        if (IsGrounded && !wasGrounded)
            Landed?.Invoke();
    }

    // A thin box just under the feet, slightly narrower than the player.
    // Solid ground is checked first. Platforms are only checked when we are NOT passing through them.
    private Collider2D FindGround()
    {
        Bounds b = col.bounds;
        Vector2 size = new Vector2(b.size.x * widthRatio, checkDistance);
        Vector2 center = groundCheckBox.position;

        Collider2D contact = Physics2D.OverlapBox(center, size, 0f, groundLayers);

        if (contact == null && !platformsIgnored)
        {
            contact = Physics2D.OverlapBox(center, size, 0f, platformLayers);
        }
            
        return contact;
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
        if (!showGroundCheckGizmo) return;

        Collider2D c = GetComponent<Collider2D>();
        if (c == null) return;

        Bounds b = c.bounds;
        Gizmos.color = IsGrounded ? Color.green : Color.red;
        Gizmos.DrawWireCube(groundCheckBox.position, new Vector3(b.size.x * widthRatio, checkDistance, 0f));

    }
}