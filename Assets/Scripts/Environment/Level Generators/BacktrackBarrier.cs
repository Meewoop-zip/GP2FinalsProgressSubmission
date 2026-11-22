using UnityEngine;

// An invisible wall at the camera's left edge. It only ever moves forward, so the player can
// retreat a little to dodge but cannot run back through the level.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class BacktrackBarrier : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;
    [SerializeField] private float width = 2f;
    [SerializeField] private float height = 60f;
    [Tooltip("Positive moves the wall into the screen, so the player has less room to retreat.")]
    [SerializeField] private float insetFromLeftEdge = 0f;
    [Tooltip("Tick for testing without the hunt. Normally the barrier turns on when the hunt starts.")]
    [SerializeField] private bool activeFromStart = false;

    private Rigidbody2D rb;
    private BoxCollider2D box;
    private PhaseController phase;
    private bool isActive;
    private float barrierX;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        box = GetComponent<BoxCollider2D>();

        rb.bodyType = RigidbodyType2D.Kinematic; // moved by code, not by physics
        box.size = new Vector2(width, height);
        box.enabled = false;

        if (targetCamera == null) targetCamera = Camera.main;
        if (targetCamera == null) Debug.LogError("BacktrackBarrier: no camera assigned and no Main Camera found.", this);
    }

    void Start()
    {
        phase = PhaseController.Instance;
        if (phase != null) phase.HuntStarted += Activate;

        if (activeFromStart) Activate();
    }

    void OnDisable()
    {
        if (phase != null) phase.HuntStarted -= Activate;
    }

    private float LeftEdge()
    {
        float halfWidth = targetCamera.orthographicSize * targetCamera.aspect;
        return targetCamera.transform.position.x - halfWidth + insetFromLeftEdge;
    }

    private void Activate()
    {
        if (targetCamera == null) return;

        isActive = true;
        barrierX = LeftEdge();
        box.enabled = true;
        Move();
    }

    void FixedUpdate()
    {
        if (!isActive || targetCamera == null) return;

        barrierX = Mathf.Max(barrierX, LeftEdge()); // forward only
        Move();
    }

    // The wall's right edge sits on the camera's left edge
    private void Move()
    {
        rb.position = new Vector2(barrierX - width * 0.5f, targetCamera.transform.position.y);
    }
}