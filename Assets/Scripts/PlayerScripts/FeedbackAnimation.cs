using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

// Everything the player feels when hit by a hazard or attack: knockback, blink, red flash, camera shake.
public class FeedbackAnimation : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The player's sprite. Found automatically if empty.")]
    [SerializeField] private SpriteRenderer sprite;
    [Tooltip("A full-screen red UI Image with a CanvasGroup. Optional.")]
    [SerializeField] private CanvasGroup redFlash;
    [Tooltip("A Cinemachine Impulse Source on the player. Optional.")]
    [SerializeField] private CinemachineImpulseSource impulse;

    [Header("Knockback")]
    [SerializeField] private float knockbackX = 7f;
    [SerializeField] private float knockbackUp = 6f;
    [Tooltip("Seconds the player cannot steer, so the knockback is not overwritten.")]
    [SerializeField] private float controlLockTime = 0.1f;
    [Tooltip("A source closer than this sideways pushes the player backward instead.")]
    [SerializeField] private float minSideDistance = 0.3f;

    [Header("Blink")]
    [SerializeField, Range(0f, 1f)] private float blinkAlpha = 0.25f;
    [SerializeField] private float blinkInterval = 0.08f;

    [Header("Red flash")]
    [SerializeField, Range(0f, 1f)] private float flashPeak = 0.45f;
    [SerializeField] private float flashTime = 0.35f;

    [Header("Camera shake")]
    [SerializeField] private float shakeForce = 1f;

    private Rigidbody2D rb;
    private PlayerMovement movement;
    private PlayerHealth health;
    private PhaseController phase;
    private WaitForSeconds lockWait;
    private WaitForSeconds blinkWait;
    private Coroutine blinkRoutine;
    private Coroutine flashRoutine;
    private Coroutine knockbackRoutine;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        movement = GetComponent<PlayerMovement>();
        health = GetComponent<PlayerHealth>();

        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
        if (sprite == null) Debug.LogWarning("HitFeedback: no SpriteRenderer found, the blink will not work.", this);
        if (redFlash == null) Debug.LogWarning("HitFeedback: redFlash is not assigned, there will be no red flash.", this);
        if (impulse == null) Debug.LogWarning("HitFeedback: impulse is not assigned, there will be no camera shake.", this);

        lockWait = new WaitForSeconds(controlLockTime);
        blinkWait = new WaitForSeconds(blinkInterval);

        if (redFlash != null)
        {
            redFlash.alpha = 0f;
            redFlash.blocksRaycasts = false;
            redFlash.interactable = false;
        }
    }

    void Start()
    {
        phase = PhaseController.Instance;
    }

    void OnEnable()
    {
        health.HitFrom += OnHit;
        health.Died += OnDied;
    }

    void OnDisable()
    {
        health.HitFrom -= OnHit;
        health.Died -= OnDied;
        SetSpriteAlpha(1f);
    }

    // Prep and hunt only. The cutscene and extraction own the sprite and the movement lock.
    private bool IsGameplayPhase =>
        phase == null || phase.CurrentPhase == GamePhase.Prep || phase.CurrentPhase == GamePhase.Hunt;

    private void OnHit(Vector2 source)
    {
        if (!IsGameplayPhase) return;

        // Knockback only if nothing else (dash, grapple, puzzle) holds the movement lock
        if (!movement.IsMovementLocked)
        {
            if (knockbackRoutine != null) StopCoroutine(knockbackRoutine);
            knockbackRoutine = StartCoroutine(KnockbackRoutine(source));
        }

        if (blinkRoutine != null) StopCoroutine(blinkRoutine);
        blinkRoutine = StartCoroutine(BlinkRoutine());

        if (flashRoutine != null) StopCoroutine(flashRoutine);
        if (redFlash != null) flashRoutine = StartCoroutine(FlashRoutine());

        if (impulse != null) impulse.GenerateImpulseWithForce(shakeForce);
    }

    private IEnumerator KnockbackRoutine(Vector2 source)
    {
        float dx = rb.position.x - source.x;
        float side = Mathf.Abs(dx) < minSideDistance ? -1f : Mathf.Sign(dx);

        rb.linearVelocity = new Vector2(side * knockbackX, knockbackUp);
        movement.SetMovementLocked(true);

        yield return lockWait;

        knockbackRoutine = null;
        if (!health.IsDead && IsGameplayPhase) movement.SetMovementLocked(false);
    }

    // Dim and normal, back and forth, for as long as the invulnerability lasts
    private IEnumerator BlinkRoutine()
    {
        float end = Time.time + health.InvulnerabilitySeconds;
        bool dim = true;

        while (Time.time < end)
        {
            if (!IsGameplayPhase) { blinkRoutine = null; yield break; } // the cutscene takes over the sprite

            SetSpriteAlpha(dim ? blinkAlpha : 1f);
            dim = !dim;
            yield return blinkWait;
        }

        SetSpriteAlpha(1f);
        blinkRoutine = null;
    }

    private IEnumerator FlashRoutine()
    {
        float t = 0f;

        while (t < flashTime)
        {
            t += Time.deltaTime;
            redFlash.alpha = Mathf.Lerp(flashPeak, 0f, t / Mathf.Max(0.01f, flashTime));
            yield return null;
        }

        redFlash.alpha = 0f;
        flashRoutine = null;
    }

    // A real death: stop everything. The GameManager has frozen the player, so do not unlock.
    private void OnDied()
    {
        StopAllCoroutines();
        blinkRoutine = null;
        flashRoutine = null;
        knockbackRoutine = null;
        SetSpriteAlpha(1f);
    }

    private void SetSpriteAlpha(float alpha)
    {
        if (sprite == null) return;

        Color c = sprite.color;
        c.a = alpha;
        sprite.color = c;
    }

    [ContextMenu("Test Hit (from the right)")]
    private void TestHit()
    {
        if (Application.isPlaying) health.TakeDamage(1, (Vector2)transform.position + Vector2.right * 2f);
    }
}