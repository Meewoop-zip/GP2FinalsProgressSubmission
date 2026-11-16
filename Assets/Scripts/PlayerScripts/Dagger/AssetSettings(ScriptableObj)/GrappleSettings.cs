using UnityEngine;

// Data only. Tune the grapple feel here while the game is running.
[CreateAssetMenu(fileName = "GrappleSettings", menuName = "FBD/Grapple Settings")]
public class GrappleSettings : ScriptableObject
{
    [Header("Aim Assist")]
    [Tooltip("A dagger within this many world units of the cursor can be picked.")]
    [SerializeField] private float magnetRadius = 3f;
    [Tooltip("A dagger within this angle (degrees) of the cursor direction can be picked.")]
    [SerializeField] private float magnetAngle = 20f;
    [SerializeField] private float maxGrappleDistance = 25f;

    [Header("Pull")]
    [SerializeField] private float pullSpeed = 26f;
    [Tooltip("The pull ends this close to the dagger. Keep it larger than the player's half-size.")]
    [SerializeField] private float contactDistance = 0.8f;
    [Tooltip("Safety: the pull gives up after this many seconds (for example, if a wall blocks you).")]
    [SerializeField] private float maxPullTime = 0.6f;

    [Header("Slingshot")]
    [SerializeField] private float slingshotBoost = 10f;
    [Tooltip("0 = boost goes straight along the pull. Higher = tilts the boost upward.")]
    [SerializeField] private float upwardBias = 0.25f;

    [Header("Air Chain")]
    [Tooltip("Extra boost multiplier gained per additional grapple without touching the ground.")]
    [SerializeField] private float chainMultiplierStep = 0.25f;
    [SerializeField] private float maxChainMultiplier = 2f;

    [Header("Shatter-Catch")]
    [Tooltip("Placeholder for the throw animation: the player pauses this long at the boss.")]
    [SerializeField] private float shatterThrowPause = 0.2f;
    [Tooltip("Boss immunity continues this long after the pull ends.")]
    [SerializeField] private float bossImmunityTail = 0.15f;

    [Header("Grapple Vault")]
    [Tooltip("A jump within this many seconds of grapple contact counts as a vault.")]
    [SerializeField] private float vaultWindow = 0.15f;

    public float ShatterThrowPause => shatterThrowPause;
    public float BossImmunityTail => bossImmunityTail;
    public float VaultWindow => vaultWindow;

    public float MagnetRadius => magnetRadius;
    public float MagnetAngle => magnetAngle;
    public float MaxGrappleDistance => maxGrappleDistance;
    public float PullSpeed => pullSpeed;
    public float ContactDistance => contactDistance;
    public float MaxPullTime => maxPullTime;
    public float SlingshotBoost => slingshotBoost;
    public float UpwardBias => upwardBias;
    public float ChainMultiplierStep => chainMultiplierStep;
    public float MaxChainMultiplier => maxChainMultiplier;
}