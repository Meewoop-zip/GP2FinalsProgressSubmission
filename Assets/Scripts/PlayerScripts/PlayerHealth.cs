using System;
using System.Collections;
using UnityEngine;

// Tracks the player's health. Fires events so UI, audio, and the GameManager can react.
public class PlayerHealth : MonoBehaviour, IDamageable
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 3;
    [Tooltip("Seconds of protection after taking a hit, so one spike does not hit every frame.")]
    [SerializeField] private float invulnerabilitySeconds = 1f;

    [Header("Bosses")]
    [Tooltip("Every boss that kills the player on touch.")]
    [SerializeField] private BossChaser[] bosses;

    private int currentHealth;
    private bool isInvulnerable;
    private bool isDead;
    private bool bossImmuneHeld;
    private float bossImmuneUntil;

    public bool IsBossImmune => bossImmuneHeld || Time.time < bossImmuneUntil;

    // GrappleSystem holds this on for the whole pull, then lets it run out
    public void SetBossImmuneHeld(bool held)
    {
        bossImmuneHeld = held;
    }

    public void ExtendBossImmunity(float seconds)
    {
        bossImmuneUntil = Mathf.Max(bossImmuneUntil, Time.time + seconds);
    }
    private WaitForSeconds invulnerabilityWait;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead => isDead;

    // Observer pattern: the HUD, audio, and GameManager listen to these
    public event Action<int, int> HealthChanged; // current, max
    public event Action Damaged;
    public event Action Died;

    void Awake()
    {
        currentHealth = maxHealth;
        invulnerabilityWait = new WaitForSeconds(invulnerabilitySeconds);

        if (bosses == null || bosses.Length == 0)
            Debug.LogWarning("PlayerHealth: no bosses assigned, being caught will not kill the player.", this);
    }

    void OnEnable()
    {
        if (bosses == null) return;

        foreach (BossChaser boss in bosses)
        {
            if (boss != null) boss.CaughtPlayer += OnBossCaughtPlayer;
        }
    }

    void OnDisable()
    {
        isInvulnerable = false;

        if (bosses == null) return;

        foreach (BossChaser boss in bosses)
        {
            if (boss != null) boss.CaughtPlayer -= OnBossCaughtPlayer;
        }
    }

    void Start()
    {
        // The HUD subscribes in its own Awake/OnEnable, so it hears the starting value
        HealthChanged?.Invoke(currentHealth, maxHealth);
    }

    private void OnBossCaughtPlayer()
    {
        if (IsBossImmune) return;
        Kill();
    }

    // IDamageable: hazards call this
    [ContextMenu("Take 1 Damage")]
    public void TakeDamage(int amount)
    {
        if (isDead || isInvulnerable || amount <= 0) return;

        currentHealth = Mathf.Max(0, currentHealth - amount);
        Damaged?.Invoke();
        HealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth == 0)
        {
            Die();
            return;
        }

        StartCoroutine(InvulnerabilityRoutine());
    }

    // Ignores invulnerability. Used by the boss.
    [ContextMenu("Kill")]
    public void Kill()
    {
        if (isDead) return;

        currentHealth = 0;
        HealthChanged?.Invoke(currentHealth, maxHealth);
        Die();
    }

    public void Heal(int amount)
    {
        if (isDead || amount <= 0) return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        HealthChanged?.Invoke(currentHealth, maxHealth);
    }

    // Relic buffs and debuffs can call this later (for example, -1 for a debuff)
    public void ModifyMaxHealth(int delta)
    {
        maxHealth = Mathf.Max(1, maxHealth + delta);
        currentHealth = Mathf.Min(currentHealth, maxHealth);
        HealthChanged?.Invoke(currentHealth, maxHealth);
    }

    private void Die()
    {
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