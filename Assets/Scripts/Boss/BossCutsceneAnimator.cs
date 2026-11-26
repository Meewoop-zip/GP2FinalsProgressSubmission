using Unity.Cinemachine;
using UnityEngine;

// Plays the boss awakening. The boss stays disabled during prep and is enabled here.
// Put this on an ACTIVE object (not on the boss, which is inactive during prep).
public class BossCutsceneAnimator : MonoBehaviour
{
    [Header("Boss")]
    [SerializeField] private GameObject boss;
    [Tooltip("Optional. If the boss Animator's default state is the awakening clip, no trigger is needed.")]
    [SerializeField] private Animator bossAnimator;
    [SerializeField] private string bossTrigger = "";

    [Header("Relic")]
    [SerializeField] private Animator relicAnimator;
    [SerializeField] private string relicTrigger = "Crack";

    [Header("Camera shake (optional)")]
    [SerializeField] private CinemachineImpulseSource impulse;
    [SerializeField] private float shakeDelay = 1f;
    [SerializeField] private float shakeForce = 1.5f;

    private PhaseController phase;

    void Awake()
    {
        if (boss == null)
        {
            Debug.LogError("BossCutsceneAnimator: boss is not assigned.", this);
            return;
        }

        boss.SetActive(false); // the boss sleeps in its relic until the cutscene
    }

    void Start()
    {
        // Subscribed here because PhaseController.Instance is set in its own Awake
        phase = PhaseController.Instance;
        if (phase != null) phase.BossAwakened += OnBossAwakened;
        else Debug.LogError("BossCutsceneAnimator: no PhaseController in the scene.", this);
    }

    void OnDisable()
    {
        if (phase != null) phase.BossAwakened -= OnBossAwakened;
    }

    // Runs for every trigger: time up, all relics collected, or the boss relic
    private void OnBossAwakened()
    {
        if (boss == null) return;

        boss.SetActive(true);

        if (bossAnimator != null && !string.IsNullOrEmpty(bossTrigger)) bossAnimator.SetTrigger(bossTrigger);
        if (relicAnimator != null && !string.IsNullOrEmpty(relicTrigger)) relicAnimator.SetTrigger(relicTrigger);

        if (impulse != null) Invoke(nameof(Shake), shakeDelay);
    }

    private void Shake()
    {
        impulse.GenerateImpulseWithForce(shakeForce);
    }
}