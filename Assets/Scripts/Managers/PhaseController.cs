using System;
using System.Collections;
using UnityEngine;

public enum GamePhase { Prep, Cutscene, Hunt, Extracted }

// Runs the flow of one round: Prep, Cutscene, Hunt, Extracted.
// The prep countdown belongs to PrepPhaseTimer. This script only reacts to it ending.
public class PhaseController : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerDash playerDash;
    [SerializeField] private DaggerThrower daggerThrower;
    [SerializeField] private GrappleSystem grappleSystem;

    [Header("Bosses")]
    [Tooltip("Every boss that starts chasing when the hunt begins.")]
    [SerializeField] private BossChaser[] bosses;

    [Header("Prep")]
    [SerializeField] private bool daggersDuringPrep = false;

    [Header("Cutscene")]
    [Tooltip("A deactivated Cinemachine camera pointed at the boss. Activated for the cutscene.")]
    [SerializeField] private GameObject bossCamera;
    [Tooltip("Seconds the boss camera is held. Includes the blend in.")]
    [SerializeField] private float cutsceneDuration = 3f;
    [Tooltip("Seconds to wait for the camera to blend back before the player can move.")]
    [SerializeField] private float returnBlendTime = 0.8f;

    [Header("Extraction")]
    [Tooltip("Placeholder: reloads the scene after extracting, until the NPC intermission exists.")]
    [SerializeField] private bool restartAfterExtract = true;

    [Tooltip("Plays the walk-through, blackout and NPC panel. If empty, the scene just reloads.")]
    [SerializeField] private ExtractionCutscene extractionCutscene;

    public event Action ExtractionDenied; // the HUD can show "gate locked"

    private GamePhase phase;
    private Rigidbody2D playerBody;
    private GameManager gameManager;
    private WaitForSeconds cutsceneWait;
    private WaitForSeconds returnBlendWait;

    public GamePhase CurrentPhase => phase;
    public float PrepRemaining => PrepPhaseTimer.Instance != null ? PrepPhaseTimer.Instance.Remaining : 0f;

    // Observer pattern: the HUD, audio, boss and relics listen to these
    public event Action<GamePhase> PhaseChanged;
    public event Action BossAwakened; // animator hook: the boss escapes its relic
    public event Action HuntStarted;
    public event Action RunExtracted;

    public static PhaseController Instance { get; private set; }
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (playerMovement == null) Debug.LogError("PhaseController: playerMovement is not assigned.", this);
        if (playerDash == null) Debug.LogError("PhaseController: playerDash is not assigned.", this);
        if (daggerThrower == null) Debug.LogError("PhaseController: daggerThrower is not assigned.", this);
        if (grappleSystem == null) Debug.LogError("PhaseController: grappleSystem is not assigned.", this);
        if (bossCamera == null) Debug.LogWarning("PhaseController: no bossCamera assigned, the cutscene will have no camera move.", this);
        if (bosses == null || bosses.Length == 0) Debug.LogWarning("PhaseController: no bosses assigned, the hunt will start with nothing chasing.", this);

        if (playerMovement != null) playerBody = playerMovement.GetComponent<Rigidbody2D>();

        cutsceneWait = new WaitForSeconds(cutsceneDuration);
        returnBlendWait = new WaitForSeconds(returnBlendTime);
    }
    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void OnEnable()
    {
        PrepPhaseTimer.OnPrepEnded += OnPrepEnded; // static event: any end reason starts the cutscene

        gameManager = GameManager.Instance;
        if (gameManager != null) gameManager.RunEnded += OnRunEnded;
    }

    void OnDisable()
    {
        PrepPhaseTimer.OnPrepEnded -= OnPrepEnded;

        if (gameManager != null) gameManager.RunEnded -= OnRunEnded;
    }

    void Start()
    {
        EnterPrep();
    }

    private void EnterPrep()
    {
        if (bossCamera != null) bossCamera.SetActive(false);

        SetDaggerAbilities(daggersDuringPrep);
        SetPhase(GamePhase.Prep);
    }

    // The boss relic and the test menu call this. It ends the shared timer, which starts the cutscene.
    [ContextMenu("Skip Prep")]
    public void SkipPrep()
    {
        if (phase != GamePhase.Prep) return;

        if (PrepPhaseTimer.Instance != null)
            PrepPhaseTimer.Instance.EndPrep(PrepEndReason.BossRelic);
        else
            BeginCutscene(); // no timer in the scene: start directly
    }

    private void OnPrepEnded()
    {
        BeginCutscene();
    }

    private void BeginCutscene()
    {
        if (phase != GamePhase.Prep) return;
        StartCoroutine(CutsceneRoutine());
    }

    private IEnumerator CutsceneRoutine()
    {
        SetPhase(GamePhase.Cutscene);

        // Cancel the dash FIRST, because ending a dash unlocks movement again
        if (playerDash != null) playerDash.CancelDash();
        if (playerMovement != null) playerMovement.SetMovementLocked(true);
        if (playerBody != null) playerBody.linearVelocity = new Vector2(0f, playerBody.linearVelocity.y);

        SetDaggerAbilities(false);

        if (bossCamera != null) bossCamera.SetActive(true); // Cinemachine blends to it
        BossAwakened?.Invoke();

        yield return cutsceneWait;

        if (bossCamera != null) bossCamera.SetActive(false); // blends back to the player
        yield return returnBlendWait;

        StartHunt();
    }

    private void StartHunt()
    {

        if (playerMovement != null) playerMovement.SetMovementLocked(false);
        SetDaggerAbilities(true);

        if (bosses != null)
        {
            foreach (BossChaser boss in bosses)
            {
                if (boss == null) continue;
                if (!boss.gameObject.activeSelf) boss.gameObject.SetActive(true); // safety: a chase cannot start on an inactive boss
                boss.StartChase();
            }
        }

        SetPhase(GamePhase.Hunt);
        HuntStarted?.Invoke();
    }

    // The ExitGate calls this
    // The ExitGate calls this when the player presses E
    public void TryExtract(Transform gate)
    {
        if (phase != GamePhase.Hunt) return;

        // The gate stays locked until the day's minimum is earned (waived at dawn)
        if (ScoreManager.Instance != null && !ScoreManager.Instance.CanExtract)
        {
            ExtractionDenied?.Invoke();
            return;
        }

        if (bosses != null)
        {
            foreach (BossChaser boss in bosses)
            {
                if (boss != null) boss.StopChase(); // also cancels any attack or dawn finisher
            }
        }

        if (daggerThrower != null) daggerThrower.RestoreShatteredDaggers();

        // Abilities off FIRST (switching the grapple off unlocks movement), then cancel the dash, then lock
        SetDaggerAbilities(false);
        if (playerDash != null) playerDash.CancelDash();
        if (playerMovement != null) playerMovement.SetMovementLocked(true);
        if (playerBody != null) playerBody.linearVelocity = Vector2.zero;

        if (ScoreManager.Instance != null) ScoreManager.Instance.Extract(); // toll, bank the rest, next day

        SetPhase(GamePhase.Extracted);
        RunExtracted?.Invoke();

        if (extractionCutscene != null) extractionCutscene.Play(gate);
        else if (restartAfterExtract && GameManager.Instance != null) GameManager.Instance.RestartRun();
    }

    // The player died: stop the cutscene so it cannot unlock a frozen player
    private void OnRunEnded()
    {
        StopAllCoroutines();
    }

    private void SetDaggerAbilities(bool enabledState)
    {
        if (daggerThrower != null) daggerThrower.enabled = enabledState;
        if (grappleSystem != null) grappleSystem.enabled = enabledState;
    }

    private void SetPhase(GamePhase newPhase)
    {
        phase = newPhase;
        PhaseChanged?.Invoke(phase);
    }
}