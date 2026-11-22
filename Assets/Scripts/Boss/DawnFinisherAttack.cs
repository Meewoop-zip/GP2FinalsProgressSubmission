using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// The unavoidable attack. The screen turns red, then the player is killed.
// It is run by the BossAttacker when the dawn timer expires, and is never in the shuffled bag.
public class DawnFinisherAttack : BossAttack
{
    [Header("Finisher")]
    [Tooltip("A full-screen UI Image on your Canvas. Starts invisible.")]
    [SerializeField] private Image screenTint;
    [SerializeField] private Color tintColor = new Color(0.8f, 0f, 0f, 1f);
    [Tooltip("Seconds of warning before the kill.")]
    [SerializeField] private float cueTime = 2.5f;
    [SerializeField, Range(0f, 1f)] private float maxCueAlpha = 0.6f;

    public override bool InBag => false;

    protected override void OnInitialized()
    {
        if (screenTint == null)
        {
            Debug.LogWarning("DawnFinisherAttack: screenTint is not assigned, there will be no warning visual.", this);
            return;
        }

        SetTint(0f);
    }

    public override IEnumerator Perform()
    {
        float elapsed = 0f;

        // The warning ramps up. The player can still leave through the gate during this time.
        while (elapsed < cueTime)
        {
            elapsed += Time.deltaTime;
            SetTint(Mathf.Lerp(0f, maxCueAlpha, elapsed / cueTime));
            yield return null;
        }

        SetTint(1f); // the flash
        player.Kill(); // ignores invulnerability and boss immunity
    }

    // Hides the warning if the attack is cut short (the player extracted). A real kill keeps the tint.
    public override void Cancel()
    {
        if (player != null && player.IsDead) return;
        SetTint(0f);
    }

    private void SetTint(float alpha)
    {
        if (screenTint == null) return;

        Color c = tintColor;
        c.a = alpha;
        screenTint.color = c;
    }
}