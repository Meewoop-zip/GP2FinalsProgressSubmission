using System.Collections;
using UnityEngine;

// One long, committed charge. The direction is locked when the cue starts.
public class LungeAttack : BossAttack
{
    [Header("Lunge")]
    [SerializeField] private LineTelegraph telegraphPrefab;
    [SerializeField] private Color cueColor = new Color(1f, 0.2f, 0.2f, 0.45f);
    [SerializeField] private float telegraphWidth = 1.2f;
    [SerializeField] private float cueTime = 0.8f;
    [SerializeField] private float dashSpeed = 28f;
    [Tooltip("How far past the player's locked position the charge continues.")]
    [SerializeField] private float overshoot = 3f;
    [SerializeField] private float hitRadius = 1.3f;

    private LineTelegraph telegraph;
    private WaitForSeconds cueWait;

    protected override void OnInitialized()
    {
        if (telegraphPrefab == null)
        {
            Debug.LogError("LungeAttack: telegraphPrefab is not assigned.", this);
            return;
        }

        telegraph = Instantiate(telegraphPrefab);
        cueWait = new WaitForSeconds(cueTime);
    }

    public override IEnumerator Perform()
    {
        if (telegraph == null) yield break;

        // Cue: lock the target
        Vector2 start = BossPosition;
        Vector2 direction = DirectionToPlayer(start);
        float distance = Vector2.Distance(start, PlayerPosition) + overshoot;
        Vector2 destination = start + direction * distance;

        telegraph.Show(start, destination, telegraphWidth, cueColor);
        yield return cueWait;
        telegraph.Hide();

        // Active: the charge
        yield return DashTo(destination, dashSpeed, hitRadius);
    }

    public override void Cancel()
    {
        if (telegraph != null) telegraph.Hide();
    }
}