using UnityEngine;

// Data only. One asset shared by every dagger.
[CreateAssetMenu(fileName = "DaggerSettings", menuName = "FBD/Dagger Settings")]
public class DaggerSettings : ScriptableObject
{
    [Header("Cooldowns")]
    [Tooltip("Seconds before a dagger returns after timing out or landing unclaimed.")]
    [SerializeField] private float timeoutCooldown = 3f;
    [Tooltip("Seconds before a dagger returns after being grappled in mid-air.")]
    [SerializeField] private float midAirGrappleCooldown = 3f;

    [Header("Flight")]
    [SerializeField] private float flightSpeed = 30f;
    [SerializeField] private float maxRange = 18f;
    [Tooltip("Seconds a dagger hangs in the air at max range. It can still be grappled.")]
    [SerializeField] private float hoverTime = 1.5f;

    [Header("Embedded")]
    [Tooltip("Seconds before an embedded dagger falls out. 0 = stays until grappled.")]
    [SerializeField] private float embeddedLifetime = 10f;
    [Tooltip("How far outside the surface the grapple point sits. Keeps contact from happening inside the wall.")]
    [SerializeField] private float anchorSurfaceOffset = 0.2f;

    [Header("Cracked Ricochet")]
    [SerializeField] private float bounceUp = 9f;
    [SerializeField] private float bounceForward = 5f;
    [Tooltip("Spin in degrees per second.")]
    [SerializeField] private float bounceSpin = 540f;
    [SerializeField] private float ballisticGravityScale = 2.5f;
    [Tooltip("Safety: a cracked dagger that never lands is removed after this many seconds.")]
    [SerializeField] private float crackedMaxLifetime = 4f;

    [Header("Grab Feel")]
    [Tooltip("How far a moving dagger keeps travelling after you grapple it, in world units. 0 = instant stop.")]
    [SerializeField] private float grabCarryDistance = 1.5f;
    [Tooltip("A cracked dagger keeps spinning while you are pulled to it.")]
    [SerializeField] private bool crackedKeepsSpinning = true;

    [Header("Hover Throw (right-click)")]
    [Tooltip("The dagger flies to the cursor, but never closer than this.")]
    [SerializeField] private float hoverThrowMinRange = 2f;
    [Tooltip("...and never farther than this. Keep it under the grapple's reach.")]
    [SerializeField] private float hoverThrowMaxRange = 10f;
    [SerializeField] private float hoverThrowSpeed = 18f;
    [Tooltip("Seconds it hangs in the air before it falls.")]
    [SerializeField] private float hoverThrowHoverTime = 4f;
    [SerializeField] private float hoverFallGravityScale = 2f;
    [Tooltip("Safety: if it never lands (a pit), it goes on cooldown after this many seconds of falling.")]
    [SerializeField] private float hoverFallTimeout = 3f;
    [Tooltip("Placeholder look until you have art, so it reads differently from the left-click dagger.")]
    [SerializeField] private Color hoverThrowTint = new Color(0.4f, 0.8f, 1f, 1f);
    [SerializeField] private Color shatteredTint = new Color(1f, 0.6f, 0f, 1f);

    [Header("Hover Throw: Arrival and Spin")]
    [Tooltip("The dagger starts slowing down this many units before its target. 0 = stops instantly.")]
    [SerializeField] private float arrivalSlowDistance = 3f;
    [Tooltip("Slowest speed during the arrival, so it always reaches the target.")]
    [SerializeField] private float arrivalMinSpeed = 2f;
    [SerializeField] private bool spinWhileHovering = true;
    [SerializeField] private bool spinClockwise = true;
    [Tooltip("Full turns while hovering. The spin always finishes pointing down.")]
    [SerializeField] private int spinTurns = 4;
    [Tooltip("1 = steady slowdown. Higher = fast start and a long gentle ending.")]
    [SerializeField, Min(1f)] private float spinEase = 2f;

    public float ArrivalSlowDistance => arrivalSlowDistance;
    public float ArrivalMinSpeed => arrivalMinSpeed;
    public bool SpinWhileHovering => spinWhileHovering;
    public bool SpinClockwise => spinClockwise;
    public int SpinTurns => spinTurns;
    public float SpinEase => spinEase;

    public float HoverThrowMinRange => hoverThrowMinRange;
    public float HoverThrowMaxRange => hoverThrowMaxRange;
    public float HoverThrowSpeed => hoverThrowSpeed;
    public float HoverThrowHoverTime => hoverThrowHoverTime;
    public float HoverFallGravityScale => hoverFallGravityScale;
    public float HoverFallTimeout => hoverFallTimeout;
    public Color HoverThrowTint => hoverThrowTint;
    public Color ShatteredTint => shatteredTint;

    public float GrabCarryDistance => grabCarryDistance;
    public bool CrackedKeepsSpinning => crackedKeepsSpinning;

    [Header("Layers")]
    [Tooltip("Flying daggers stick to these (Wall and Ground).")]
    [SerializeField] private LayerMask embedLayers;
    [Tooltip("Flying daggers crack and ricochet off these (Boss).")]
    [SerializeField] private LayerMask bounceLayers;
    [Tooltip("Cracked daggers go on cooldown when they touch these (Ground).")]
    [SerializeField] private LayerMask groundLayers;

    public float TimeoutCooldown => timeoutCooldown;
    public float MidAirGrappleCooldown => midAirGrappleCooldown;
    public float FlightSpeed => flightSpeed;
    public float MaxRange => maxRange;
    public float HoverTime => hoverTime;
    public float EmbeddedLifetime => embeddedLifetime;
    public float AnchorSurfaceOffset => anchorSurfaceOffset;
    public float BounceUp => bounceUp;
    public float BounceForward => bounceForward;
    public float BounceSpin => bounceSpin;
    public float BallisticGravityScale => ballisticGravityScale;
    public float CrackedMaxLifetime => crackedMaxLifetime;
    public LayerMask EmbedLayers => embedLayers;
    public LayerMask BounceLayers => bounceLayers;
    public LayerMask GroundLayers => groundLayers;
}