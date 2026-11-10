using UnityEngine;
using UnityEngine.InputSystem;

// Attach to the Player.
// HOLD the Drop input to pass through every one-way platform: standing, jumping up, or falling.
// Release it to land on platforms again.
[RequireComponent(typeof(GroundCheck))]
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class PlatformDrop : MonoBehaviour
{
    [Header("Input")]
    [Tooltip("The separate Drop action (Button). Holding it means 'pass through platforms'.")]
    [SerializeField] private InputActionReference dropAction;

    [Header("Platforms")]
    [Tooltip("The Platform layer. Must match the Platform Layers on GroundDetector.")]
    [SerializeField] private LayerMask platformLayers;

    private GroundCheck ground;
    private Collider2D playerCollider;
    private Rigidbody2D rb;

    private LayerMask originalExcludeLayers;
    private bool passingThrough;

    void Awake()
    {
        ground = GetComponent<GroundCheck>();
        playerCollider = GetComponent<Collider2D>();
        rb = GetComponent<Rigidbody2D>();

        originalExcludeLayers = playerCollider.excludeLayers;

        if (dropAction == null)
            Debug.LogError("PlatformDropThrough: dropAction is not assigned.", this);
        if (platformLayers.value == 0)
            Debug.LogWarning("PlatformDropThrough: platformLayers is empty, nothing can be passed through.", this);

    }

    void OnEnable()
    {
        if (dropAction != null) dropAction.action.Enable();
        Debug.Log("PlatformDropThrough enabled", this);
    }

    void OnDisable()
    {
        // Never leave the player unable to touch platforms if this component is switched off
        if (passingThrough) StopPassingThrough();
    }

    void Update()
    {
        if (dropAction == null) return;

        bool dropHeld = dropAction.action.IsPressed();

        if (dropHeld && !passingThrough)
        {
            Debug.Log("Key pressed. Starting pass-through.");
            StartPassingThrough();
            
        }
        else if (!dropHeld && passingThrough && !IsInsidePlatform())
        {
            // Only switch platforms back on once we are fully clear of them,
            // otherwise the physics would shove the player out of the platform.
            StopPassingThrough();
        }
    }

    private void StartPassingThrough()
    {
        passingThrough = true;
        Debug.Log("Pass-through started");

        // Only THIS collider stops colliding with the platform layers. Other objects are not affected.
        playerCollider.excludeLayers = platformLayers;
        Debug.Log("Current Exclude Layers: " + playerCollider.excludeLayers.value);
        ground.SetPlatformsIgnored(true);

        rb.WakeUp(); // a resting Rigidbody could otherwise stay asleep on the platform
    }

    private void StopPassingThrough()
    {
        playerCollider.excludeLayers = originalExcludeLayers;
        ground.SetPlatformsIgnored(false);
        passingThrough = false;
    }

    // Are we currently overlapping any platform?
    private bool IsInsidePlatform()
    {
        Bounds b = playerCollider.bounds;
        return Physics2D.OverlapBox(b.center, b.size * 0.95f, 0f, platformLayers) != null;
    }
}