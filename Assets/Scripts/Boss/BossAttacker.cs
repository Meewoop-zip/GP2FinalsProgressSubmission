using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Picks the boss's attacks from a shuffled bag and runs them one at a time.
// The attacks are the BossAttack components on this same object.
[RequireComponent(typeof(BossChaser))]
public class BossAttacker : MonoBehaviour
{
    [SerializeField] private PlayerHealth player;

    [Header("Timing")]
    [Tooltip("Seconds after the hunt starts before the first attack. Keep it above the boss's start delay.")]
    [SerializeField] private float firstAttackDelay = 4f;
    [SerializeField] private float minGap = 2f;
    [SerializeField] private float maxGap = 4f;

    [Header("Dawn")]
    [Tooltip("The unavoidable attack that runs when the dawn timer expires. Optional.")]
    [SerializeField] private BossAttack finisher;

    [Header("Testing")]
    [Tooltip("If set, the boss only ever uses this attack.")]
    [SerializeField] private BossAttack forcedAttack;

    private BossChaser boss;
    private BossAttack[] attacks;
    private readonly List<BossAttack> bag = new List<BossAttack>();
    private BossAttack lastAttack;
    private BossAttack currentAttack;
    private WaitForSeconds firstDelayWait;
    private DayClock clock;
    private bool finisherStarted;

    public bool IsAttacking { get; private set; }

    // Set by BossScaler. 1 = normal gaps, lower = attacks come more often.
    public float GapMultiplier { get; set; } = 1f;

    // Observer pattern: audio, the animator and the Style system (Near-Miss) listen to these
    public event Action<BossAttack> AttackStarted;
    public event Action<BossAttack> AttackFinished;

    void Awake()
    {
        boss = GetComponent<BossChaser>();
        attacks = GetComponents<BossAttack>();
        firstDelayWait = new WaitForSeconds(firstAttackDelay);

        if (player == null)
        {
            Debug.LogError("BossAttacker: player is not assigned.", this);
            return;
        }

        if (attacks.Length == 0)
            Debug.LogWarning("BossAttacker: no BossAttack components on this object.", this);

        foreach (BossAttack attack in attacks)
        {
            attack.Initialize(transform, player);
        }
    }

    void OnEnable()
    {
        boss.ChaseStarted += OnChaseStarted;
        boss.ChaseStopped += CancelAll;
        boss.Stunned += InterruptAttack;
        if (player != null) player.Died += CancelAll;
    }

    void Start()
    {
        // Subscribed here because DayClock.Instance is set in its own Awake
        clock = DayClock.Instance;
        if (clock != null) clock.DawnExpired += OnDawnExpired;
    }

    void OnDisable()
    {
        boss.ChaseStarted -= OnChaseStarted;
        boss.ChaseStopped -= CancelAll;
        boss.Stunned -= InterruptAttack;
        if (player != null) player.Died -= CancelAll;
        if (clock != null) clock.DawnExpired -= OnDawnExpired;
        CancelAll();
    }

    private void OnChaseStarted()
    {
        if (player == null || attacks.Length == 0) return;

        finisherStarted = false;
        StopAllCoroutines();
        StartCoroutine(AttackLoop());
    }

    private IEnumerator AttackLoop(bool useFirstDelay = true)
    {
        if (useFirstDelay) yield return firstDelayWait;

        while (boss.IsChasing)
        {
            // The gap is random and scaled by rage and day, so this wait can't be cached
            float gap = UnityEngine.Random.Range(minGap, maxGap) * GapMultiplier;
            yield return new WaitForSeconds(gap);

            // A stunned boss does not attack
            while (boss.IsChasing && boss.IsStunned) yield return null;
            if (!boss.IsChasing) break;

            BossAttack attack = DrawAttack();
            if (attack == null) break;

            yield return RunAttack(attack);
        }
    }

    private IEnumerator RunAttack(BossAttack attack)
    {
        currentAttack = attack;
        IsAttacking = true;
        boss.BeginAttack();
        AttackStarted?.Invoke(attack);

        yield return attack.Perform();                         // the attack's own timeline
        yield return new WaitForSeconds(attack.RecoveryTime);  // harmless recovery

        FinishAttack();
    }

    private void FinishAttack()
    {
        if (!IsAttacking) return;

        BossAttack finished = currentAttack;
        IsAttacking = false;
        currentAttack = null;

        boss.EndAttack();
        AttackFinished?.Invoke(finished);
    }

    // Stops everything and hides every cue. Used on death and when the chase stops.
    public void CancelAll()
    {
        StopAllCoroutines();

        if (currentAttack != null) currentAttack.Cancel();
        FinishAttack();
    }

    // The dawn timer ran out: drop whatever the boss is doing and run the unavoidable attack
    [ContextMenu("Test Finisher")]
    private void OnDawnExpired()
    {
        if (finisher == null || finisherStarted || !boss.IsChasing) return;
        finisherStarted = true;

        StopAllCoroutines();
        if (currentAttack != null) currentAttack.Cancel();
        FinishAttack();

        StartCoroutine(RunFinisher());
    }

    private IEnumerator RunFinisher()
    {
        currentAttack = finisher;
        IsAttacking = true;
        boss.BeginAttack(); // chase paused, body contact off
        AttackStarted?.Invoke(finisher);

        yield return finisher.Perform();

        FinishAttack();
    }

    // Shuffled bag: every unlocked attack is used once before any repeats
    private BossAttack DrawAttack()
    {
        if (forcedAttack != null && forcedAttack.enabled) return forcedAttack;

        if (bag.Count == 0) RefillBag();
        if (bag.Count == 0) return null;

        BossAttack next = bag[bag.Count - 1];
        bag.RemoveAt(bag.Count - 1);
        lastAttack = next;
        return next;
    }

    private void RefillBag()
    {
        for (int i = 0; i < attacks.Length; i++)
        {
            BossAttack a = attacks[i];
            if (a != null && a.enabled && a.InBag && a.IsUnlocked) bag.Add(a);
        }

        if (bag.Count == 0)
            Debug.LogWarning("BossAttacker: no attack is unlocked for this day.", this);

        // Fisher-Yates shuffle
        for (int i = bag.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            BossAttack temp = bag[i];
            bag[i] = bag[j];
            bag[j] = temp;
        }

        // Never start a new bag with the attack that just ran
        if (bag.Count > 1 && bag[bag.Count - 1] == lastAttack)
        {
            BossAttack temp = bag[bag.Count - 1];
            bag[bag.Count - 1] = bag[0];
            bag[0] = temp;
        }
    }

    // Shatter-Catch stuns the boss. Drops the current attack and its cues, then carry on after the stun.
    // Dawn finisher cannot be interrupted.
    private void InterruptAttack()
    {
        if (!IsAttacking || finisherStarted) return;

        StopAllCoroutines();                       // stops the attack and the attack loop
        if (currentAttack != null) currentAttack.Cancel();
        FinishAttack();                            // chase resumes from the nearest breadcrumb after the stun

        StartCoroutine(AttackLoop(false));         // restart the loop with no first delay
    }
}