using UnityEngine;

// Makes the boss stronger as the day goes on and as the days pass.
// It only sets multipliers, so BossSettings is never edited.
[RequireComponent(typeof(BossChaser))]
[RequireComponent(typeof(BossAttacker))]
public class BossScaler : MonoBehaviour
{
    [Header("Rage (from the day clock)")]
    [Tooltip("Extra speed at full rage. 0.5 = +50%.")]
    [SerializeField] private float speedBonusAtFullRage = 0.5f;
    [Tooltip("Attack gaps shrink by this much at full rage. 0.4 = 40% shorter.")]
    [SerializeField, Range(0f, 0.8f)] private float gapReductionAtFullRage = 0.4f;
    [Tooltip("How fast the boss's rage follows the clock, per second.")]
    [SerializeField] private float rageChangeSpeed = 0.1f;

    [Header("Days")]
    [SerializeField] private float speedBonusPerDay = 0.05f;
    [SerializeField] private float maxDaySpeedBonus = 0.5f;
    [SerializeField] private float gapReductionPerDay = 0.05f;
    [SerializeField] private float maxDayGapReduction = 0.25f;

    [Tooltip("Attack gaps never shrink below this share of normal.")]
    [SerializeField, Range(0.1f, 1f)] private float minGapMultiplier = 0.3f;

    private BossChaser boss;
    private BossAttacker attacker;
    private float rage;

    public float Rage => rage;

    void Awake()
    {
        boss = GetComponent<BossChaser>();
        attacker = GetComponent<BossAttacker>();
    }

    void Update()
    {
        // Rage only builds while the boss is hunting
        float targetRage = (boss.IsChasing && DayClock.Instance != null) ? DayClock.Instance.CurrentBossRage : 0f;
        rage = Mathf.MoveTowards(rage, targetRage, rageChangeSpeed * Time.deltaTime);

        int day = ScoreManager.Instance != null ? ScoreManager.Instance.CurrentDay : 1;
        float daySpeed = Mathf.Min((day - 1) * speedBonusPerDay, maxDaySpeedBonus);
        float dayGap = Mathf.Min((day - 1) * gapReductionPerDay, maxDayGapReduction);

        boss.SpeedMultiplier = 1f + daySpeed + rage * speedBonusAtFullRage;
        attacker.GapMultiplier = Mathf.Max(minGapMultiplier, 1f - dayGap - rage * gapReductionAtFullRage);
    }
}