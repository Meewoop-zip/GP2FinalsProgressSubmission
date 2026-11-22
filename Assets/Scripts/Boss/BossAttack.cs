using System.Collections;
using UnityEngine;

// The contract for every boss attack. To add an attack: subclass this and add the component to the boss.
public abstract class BossAttack : MonoBehaviour
{
    [Header("Shared")]
    [Tooltip("Seconds the boss does nothing harmful after the attack ends.")]
    [SerializeField] private float recoveryTime = 1.5f;
    [SerializeField] private int damage = 1;

    [Header("Progression")]
    [Tooltip("This attack joins the boss's attack bag from this day onward.")]
    [SerializeField, Min(1)] private int unlockDay = 1;

    // The dawn finisher overrides this so it never appears in the shuffled bag
    public virtual bool InBag => true;

    public bool IsUnlocked => ScoreManager.Instance == null || ScoreManager.Instance.CurrentDay >= unlockDay;

    protected Transform boss;
    protected PlayerHealth player;
    protected IDamageable playerTarget;

    public float RecoveryTime => recoveryTime;
    protected Vector2 BossPosition => boss.position;
    protected Vector2 PlayerPosition => player.transform.position;

    // Called once by the BossAttacker
    public void Initialize(Transform bossTransform, PlayerHealth playerHealth)
    {
        boss = bossTransform;
        player = playerHealth;
        playerTarget = playerHealth;
        OnInitialized();
    }

    protected virtual void OnInitialized() { }

    // The attack's timeline. Runs as a coroutine started by the BossAttacker.
    public abstract IEnumerator Perform();

    // Hide cues if the attack is cut short (player died, chase stopped)
    public virtual void Cancel() { }

    protected void DamagePlayer()
    {
        if (playerTarget != null) playerTarget.TakeDamage(damage);
    }

    protected bool PlayerWithin(float radius)
    {
        return Vector2.Distance(BossPosition, PlayerPosition) <= radius;
    }

    protected Vector2 DirectionToPlayer(Vector2 from)
    {
        Vector2 toPlayer = PlayerPosition - from;
        return toPlayer.sqrMagnitude > 0.0001f ? toPlayer.normalized : Vector2.right;
    }

    // Moves the boss in a straight line. Damages the player once if they are touched on the way.
    // hitRadius 0 = a harmless move.
    protected IEnumerator DashTo(Vector2 destination, float speed, float hitRadius)
    {
        bool hasHit = false;

        while (((Vector2)boss.position - destination).sqrMagnitude > 0.0001f)
        {
            Vector2 next = Vector2.MoveTowards(boss.position, destination, speed * Time.deltaTime);
            boss.position = new Vector3(next.x, next.y, boss.position.z);

            if (!hasHit && hitRadius > 0f && PlayerWithin(hitRadius))
            {
                hasHit = true;
                DamagePlayer();
            }

            yield return null;
        }
    }
}