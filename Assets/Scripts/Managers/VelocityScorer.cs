using UnityEngine;

// Turns the player's rightward speed into score during the hunt, and awards burst bonuses.
[RequireComponent(typeof(Rigidbody2D))]
public class VelocityScorer : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GrappleSystem grapple;
    [SerializeField] private PlayerHealth health;

    [Header("Velocity score")]
    [Tooltip("Speed below this earns nothing. Base running is about 6.")]
    [SerializeField] private float minSpeed = 2f;
    [Tooltip("Points per second for every unit of speed above the minimum.")]
    [SerializeField] private float pointsPerSpeedUnit = 0.4f;
    [Tooltip("Speed above this counts as this, so one huge slingshot cannot dominate.")]
    [SerializeField] private float maxCountedSpeed = 25f;

    [Header("Burst bonuses (points)")]
    [SerializeField] private int shatterCatchPoints = 50;
    [SerializeField] private int airChainPoints = 25;
    [Tooltip("The air chain bonus is given for each grapple from this count onward.")]
    [SerializeField, Min(2)] private int airChainMinimum = 2;
    [SerializeField] private int grappleVaultPoints = 15;

    [Header("Pacing estimate (context menu)")]
    [SerializeField] private float assumedAverageSpeed = 8f;

    private Rigidbody2D rb;
    private PhaseController phase;
    private ScoreManager score;

    // Readable for a HUD or for debugging
    public float PointsPerSecond { get; private set; }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (grapple == null) Debug.LogWarning("VelocityScorer: grapple is not assigned, the burst bonuses will not work.", this);
        if (health == null) Debug.LogWarning("VelocityScorer: health is not assigned, scoring will not stop on death.", this);
    }

    void OnEnable()
    {
        if (grapple == null) return;

        grapple.ShatterCaught += OnShatterCaught;
        grapple.AirChainChanged += OnAirChainChanged;
        grapple.GrappleVaulted += OnGrappleVaulted;
    }

    void Start()
    {
        phase = PhaseController.Instance;
        score = ScoreManager.Instance;

        if (phase == null) Debug.LogError("VelocityScorer: no PhaseController in the scene.", this);
        if (score == null) Debug.LogError("VelocityScorer: no ScoreManager in the scene.", this);
    }

    void OnDisable()
    {
        if (grapple == null) return;

        grapple.ShatterCaught -= OnShatterCaught;
        grapple.AirChainChanged -= OnAirChainChanged;
        grapple.GrappleVaulted -= OnGrappleVaulted;
    }

    void Update()
    {
        PointsPerSecond = 0f;

        if (!IsScoring()) return;

        Vector2 velocity = rb.linearVelocity;
        if (velocity.x <= 0f) return; // only the right half of the plane counts

        float speed = Mathf.Min(velocity.magnitude, maxCountedSpeed);
        if (speed <= minSpeed) return;

        PointsPerSecond = (speed - minSpeed) * pointsPerSpeedUnit;
        score.AddScore(PointsPerSecond * Time.deltaTime);
    }

    // Only during the hunt, and not once the player is dead
    private bool IsScoring()
    {
        if (score == null || phase == null) return false;
        if (health != null && health.IsDead) return false;
        return phase.CurrentPhase == GamePhase.Hunt;
    }

    private void OnShatterCaught() { Award(shatterCatchPoints); }
    private void OnGrappleVaulted() { Award(grappleVaultPoints); }

    private void OnAirChainChanged(int chain)
    {
        if (chain >= airChainMinimum) Award(airChainPoints);
    }

    private void Award(int points)
    {
        if (points <= 0 || !IsScoring()) return;
        score.AddScore((float)points);
    }

    [ContextMenu("Log Pacing Estimate")]
    private void LogPacingEstimate()
    {
        float rate = Mathf.Max(0f, assumedAverageSpeed - minSpeed) * pointsPerSpeedUnit;

        if (ScoreManager.Instance != null) rate *= ScoreManager.Instance.CurrentMultiplier;

        int minimum = ScoreManager.Instance != null ? ScoreManager.Instance.MinimumToLeave : 100;

        if (rate <= 0f)
        {
            Debug.Log("Pacing: the assumed speed earns nothing. Lower Min Speed or raise the assumed speed.");
            return;
        }

        Debug.Log($"Pacing: at speed {assumedAverageSpeed} you earn {rate:F2} points/s, so {minimum} points takes about {minimum / rate:F0} seconds (before relic debuffs).");
    }
}