using System;
using System.Collections;
using UnityEngine;

// Tracks the player's health. Fires events so UI, audio, and the GameManager can react.
public class PlayerHealth : MonoBehaviour, IDamageable
{
    // Simple persistence: survives the scene reload between days. -1 = start the day at full health.
    private static int carriedHealth = -1;

    [Header("Health")]
    [Tooltip("Base max health. Relics add to or remove from this.")]
    [SerializeField] private int maxHealth = 3;
    [Tooltip("Seconds of protection after taking a hit, so one spike does not hit every frame.")]
    [SerializeField] private float invulnerabilitySeconds = 1f;
    [Tooltip("Health carries over to the next day. Needed for 'heal on extraction' to matter.")]
    [SerializeField] private bool carryHealthBetweenDays = true;

    [Header("Bosses")]
    [Tooltip("Every boss that kills the player on touch.")]
    [SerializeField] private BossChaser[] bosses;

    private int effectiveMax;
    private int currentHealth;
    private bool isInvulnerable;
    private bool isDead;
    private WaitForSeconds invulnerabilityWait;
    private ScoreManager scoreManager;

    private bool bossImmuneHeld;
    private float bossImmuneUntil;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => effectiveMax;
    public bool IsDead => isDead;
    public bool IsBossImmune => bossImmuneHeld || Time.time < bossImmuneUntil;
    public float InvulnerabilitySeconds => invulnerabilitySeconds;


    public event Action<Vector2> HitFrom; // where the damage came from
    public event Action<int, int> HealthChanged; // current, max
    public event Action Damaged;
    public event Action Died;

 

    void Awake()
    {
        effectiveMax = ComputeMax();
        currentHealth = (carryHealthBetweenDays && carriedHealth > 0) ? Mathf.Min(carriedHealth, effectiveMax) : effectiveMax;
        invulnerabilityWait = new WaitForSeconds(invulnerabilitySeconds);

        if (bosses == null || bosses.Length == 0)
            Debug.LogWarning("PlayerHealth: no bosses assigned, being caught will not kill the player.", this);
    }

    void OnEnable()
    {
        PlayerStats.StatsChanged += OnStatsChanged; // static event

        if (bosses == null) return;

        foreach (BossChaser boss in bosses)
        {
            if (boss != null) boss.CaughtPlayer += OnBossCaughtPlayer;
        }
    }

    void OnDisable()
    {
        isInvulnerable = false;
        PlayerStats.StatsChanged -= OnStatsChanged;
        if (scoreManager != null) scoreManager.ExtractionScored -= OnExtracted;

        if (bosses == null) return;

        foreach (BossChaser boss in bosses)
        {
            if (boss != null) boss.CaughtPlayer -= OnBossCaughtPlayer;
        }
    }

    void Start()
    {
        scoreManager = ScoreManager.Instance;
        if (scoreManager != null) scoreManager.ExtractionScored += OnExtracted;

        // The HUD subscribes in its own Awake/OnEnable, so it hears the starting value
        HealthChanged?.Invoke(currentHealth, effectiveMax);
    }

    private int ComputeMax()
    {
        return Mathf.Max(1, maxHealth + PlayerStats.MaxHealthBonus);
    }

    // A relic changed the max health. Gaining max heals the difference, losing it clamps (never kills).
    private void OnStatsChanged()
    {
        if (isDead) return;

        int newMax = ComputeMax();
        int delta = newMax - effectiveMax;
        if (delta == 0) return;

        effectiveMax = newMax;
        if (delta > 0) currentHealth += delta;
        currentHealth = Mathf.Clamp(currentHealth, 1, effectiveMax);

        HealthChanged?.Invoke(currentHealth, effectiveMax);
    }

    // Extraction: use the single-use heal (only if hurt), then carry the health into the next day
    private void OnExtracted(int earned, int toll, int kept)
    {
        if (isDead) return;

        if (currentHealth < effectiveMax)
        {
            int heal = RelicInventory.ConsumeHealOnExtraction();
            if (heal > 0) currentHealth = Mathf.Min(effectiveMax, currentHealth + heal);
        }

        carriedHealth = currentHealth;
        HealthChanged?.Invoke(currentHealth, effectiveMax);
    }

    private void OnBossCaughtPlayer()
    {
        if (IsBossImmune) return;
        Kill();
    }

    // GrappleSystem holds this on for the whole pull, then lets it run out
    public void SetBossImmuneHeld(bool held)
    {
        bossImmuneHeld = held;
    }

    public void ExtendBossImmunity(float seconds)
    {
        bossImmuneUntil = Mathf.Max(bossImmuneUntil, Time.time + seconds);
    }

    [ContextMenu("Take 1 Damage")]
    private void TestDamage() => TakeDamage(1);

    // No source given: the player is pushed backward
    public void TakeDamage(int amount)
    {
        TakeDamage(amount, (Vector2)transform.position + Vector2.right);
    }

    // IDamageable: hazards call this. The "double damage" debuff multiplies the amount.
    public void TakeDamage(int amount, Vector2 sourcePosition)
    {
        if (isDead || isInvulnerable || amount <= 0) return;

        amount = Mathf.Max(1, Mathf.RoundToInt(amount * PlayerStats.HazardDamageMultiplier));

        currentHealth = Mathf.Max(0, currentHealth - amount);
        Damaged?.Invoke();
        HealthChanged?.Invoke(currentHealth, effectiveMax);

        if (currentHealth == 0)
        {
            Die();
            return;
        }

        StartCoroutine(InvulnerabilityRoutine());
        HitFrom?.Invoke(sourcePosition);
    }

    // Ignores invulnerability. Used by the boss.
    [ContextMenu("Kill")]
    public void Kill()
    {
        if (isDead) return;

        currentHealth = 0;
        HealthChanged?.Invoke(currentHealth, effectiveMax);
        Die();
    }

    public void Heal(int amount)
    {
        if (isDead || amount <= 0) return;

        currentHealth = Mathf.Min(effectiveMax, currentHealth + amount);
        HealthChanged?.Invoke(currentHealth, effectiveMax);
    }

    private void Die()
    {
        carriedHealth = -1; // a new run starts at full health
        isDead = true;
        Died?.Invoke();
    }

    private IEnumerator InvulnerabilityRoutine()
    {
        isInvulnerable = true;
        yield return invulnerabilityWait;
        isInvulnerable = false;
    }
}