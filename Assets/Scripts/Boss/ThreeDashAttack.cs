using System.Collections;
using UnityEngine;

// Dash, dash, final slash. Each hit is re-aimed at the player when ITS cue starts.
public class ThreeDashAttack : BossAttack
{
    [Header("Cues")]
    [SerializeField] private LineTelegraph telegraphPrefab;
    [SerializeField] private Color cueColor = new Color(1f, 0.5f, 0.1f, 0.45f);
    [SerializeField] private float telegraphWidth = 1f;

    [Header("Timing")]
    [SerializeField] private float firstWindup = 0.7f;
    [SerializeField] private float secondWindup = 0.5f;
    [Tooltip("The boss stands still this long before the final slash. This is the punish window.")]
    [SerializeField] private float pauseBeforeSlash = 0.6f;
    [SerializeField] private float slashWindup = 0.4f;

    [Header("Dashes")]
    [SerializeField] private float dashSpeed = 24f;
    [SerializeField] private float dashMaxDistance = 14f;
    [SerializeField] private float dashOvershoot = 1.5f;
    [SerializeField] private float dashHitRadius = 1.2f;

    [Header("Final Slash")]
    [SerializeField] private float slashSpeed = 22f;
    [SerializeField] private float slashMaxDistance = 4f;
    [SerializeField] private float slashHitRadius = 1.8f;

    private LineTelegraph telegraph;
    private WaitForSeconds firstWait;
    private WaitForSeconds secondWait;
    private WaitForSeconds pauseWait;
    private WaitForSeconds slashWait;

    protected override void OnInitialized()
    {
        if (telegraphPrefab == null)
        {
            Debug.LogError("ThreeDashAttack: telegraphPrefab is not assigned.", this);
            return;
        }

        telegraph = Instantiate(telegraphPrefab);
        firstWait = new WaitForSeconds(firstWindup);
        secondWait = new WaitForSeconds(secondWindup);
        pauseWait = new WaitForSeconds(pauseBeforeSlash);
        slashWait = new WaitForSeconds(slashWindup);
    }

    public override IEnumerator Perform()
    {
        if (telegraph == null) yield break;

        yield return AimedDash(firstWait, dashSpeed, dashMaxDistance, dashOvershoot, dashHitRadius);
        yield return AimedDash(secondWait, dashSpeed, dashMaxDistance, dashOvershoot, dashHitRadius);

        yield return pauseWait;
        yield return AimedDash(slashWait, slashSpeed, slashMaxDistance, 0f, slashHitRadius);
    }

    // Cue at the player's CURRENT position, wait, then dash there
    private IEnumerator AimedDash(WaitForSeconds windup, float speed, float maxDistance, float overshoot, float hitRadius)
    {
        Vector2 start = BossPosition;
        Vector2 direction = DirectionToPlayer(start);
        float distance = Mathf.Min(Vector2.Distance(start, PlayerPosition) + overshoot, maxDistance);
        Vector2 destination = start + direction * distance;

        telegraph.Show(start, destination, telegraphWidth, cueColor);
        yield return windup;
        telegraph.Hide();

        yield return DashTo(destination, speed, hitRadius);
    }

    public override void Cancel()
    {
        if (telegraph != null) telegraph.Hide();
    }
}