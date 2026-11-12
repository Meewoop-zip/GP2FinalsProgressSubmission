using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;


// Standalone: works with any movement script (it does not need GroundDetector).
[RequireComponent(typeof(Rigidbody2D))]
public class PlatformDrop : MonoBehaviour
{
    [Header("Input/Reference")]
    
    [SerializeField] private InputActionReference dropAction;
    [SerializeField] private Collider2D playerCollider;
    [SerializeField] private Transform groundCheckBox;

    [Header("Platforms")]
    [Tooltip("The layer your one-way platforms are on.")]
    [SerializeField] private LayerMask platformLayers;

    [Header("Platform Detection")]
    [Tooltip("How far below the feet we look for a platform (The Height).")]
    [SerializeField] private float checkDistance = 0.1f;
    [Tooltip("Width of the checker")]
    [SerializeField, Range(0.1f, 1f)] private float widthRatio = 0.8f;
    [Tooltip("Dropping is not allowed while moving upward faster than this.")]
    [SerializeField] private float maxUpwardSpeed = 0.1f;

    [Header("Drop Settings")]
    [Tooltip("Safety limit: collision with the platform is always restored after this many seconds.")]
    [SerializeField] private float maxDropTime = 0.6f;

    [Header("Debug")]
    [SerializeField] private bool showPlatformCheckGizmo = true;

    private Rigidbody2D rb;
    private Collider2D currentPlatform;
    private bool isDropping;

    public bool IsDropping => isDropping;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (playerCollider == null) playerCollider = GetComponent<Collider2D>();

        if (playerCollider == null) { Debug.LogError("PlatformTapDrop: no player collider found.", this); }
            
        if (platformLayers.value == 0) { Debug.LogWarning("PlatformTapDrop: platformLayers is empty, nothing can be dropped through.", this); }
            
        if (dropAction == null) { Debug.LogWarning("PlatformTapDrop: no Drop Action assigned. Drag the Drop action into the slot, or hook the Drop method through PlayerInput events.", this); }
           
    }

    void OnEnable()
    {
        if (dropAction == null) return;

        dropAction.action.Enable();
        dropAction.action.performed += OnDropPerformed;
    }

    void OnDisable()
    {
        // Never leave a platform permanently ignored if this component is switched off mid-drop
        if (isDropping) EndDrop();

        if (dropAction != null)
            dropAction.action.performed -= OnDropPerformed;
    }

    void OnDropPerformed(InputAction.CallbackContext context)
    {
        TryDrop();
    }

    //only needed if using PlayerInput Unity Events instead of the Drop Action slot
    public void Drop(InputAction.CallbackContext context)
    {
        if (context.performed) TryDrop();
    }

    private void TryDrop()
    {
        if (playerCollider == null || isDropping) return;

        if (rb.linearVelocity.y > maxUpwardSpeed)
        {
            Debug.Log("Drop pressed while moving upward, ignored.");
            return;
        }

        Collider2D platform = FindPlatformUnderFeet();
        if (platform == null)
        {
            Debug.Log("Drop pressed but no platform under the feet. Check Platform Layers and the platform's layer.");
            return;
        }

        StartCoroutine(DropRoutine(platform));
    }

    // A thin box just under the feet, slightly narrower than the player
    private Collider2D FindPlatformUnderFeet()
    {
        if (groundCheckBox == null)
        {
            Debug.Log("FindPlatformUnderFeet: groundCheckBox is not assigned.");
            return null;
        }

        Bounds b = playerCollider.bounds;
        Vector2 size = new Vector2(b.size.x * widthRatio, checkDistance);
        Vector2 center = groundCheckBox.position;

        return Physics2D.OverlapBox(center, size, 0f, platformLayers);
    }

    private IEnumerator DropRoutine(Collider2D platform)
    {
        isDropping = true;
        currentPlatform = platform;

        // Only THIS one platform is ignored. Solid ground and everything else keep colliding.
        Physics2D.IgnoreCollision(playerCollider, platform, true);
        rb.WakeUp(); // a resting Rigidbody could otherwise stay asleep on the platform

        // Wait until the player is COMPLETELY below the platform (not a fixed time)
        float timer = 0f;
        while (timer < maxDropTime && platform != null && playerCollider.bounds.max.y > platform.bounds.min.y)
        {
            timer += Time.deltaTime;
            yield return null;
        }

        EndDrop();
    }

    private void EndDrop()
    {
        // The platform may have been destroyed during the drop (for example a level chunk despawning)
        if (currentPlatform != null)
            Physics2D.IgnoreCollision(playerCollider, currentPlatform, false);

        currentPlatform = null;
        isDropping = false;
    }

    void OnDrawGizmosSelected()
    {
        if (!showPlatformCheckGizmo) return;
        if (groundCheckBox == null) return;

        Collider2D c;

        if (playerCollider != null)
        {
            c = playerCollider;
        }
        else
        {
            c = GetComponent<Collider2D>();
        }

        if (c == null) return;

        Bounds b = c.bounds;

        Vector2 size = new Vector2(b.size.x * widthRatio, checkDistance);



        Vector2 center = groundCheckBox.position;

        bool found = Physics2D.OverlapBox(center,size, 0f, platformLayers) != null;

        Gizmos.color = found ? Color.green : Color.red;
        Gizmos.DrawWireCube(center, size);
    }

}