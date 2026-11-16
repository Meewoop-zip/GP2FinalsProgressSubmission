using System;
using System.Collections;
using UnityEngine;

public enum GamePhase { Prep, Cutscene, Hunt, Extracted }

// Runs the flow of one round: Prep, Cutscene, Hunt, Extracted.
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
    [Tooltip("Seconds to collect relics before the boss breaks free.")]
    [SerializeField] private float prepDuration = 60f;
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

    private GamePhase phase;
    private float prepRemaining;
    private Rigidbody2D playerBody;
    private GameManager gameManager;
    private WaitForSeconds cutsceneWait;
    private WaitForSeconds returnBlendWait;

    public GamePhase CurrentPhase => phase;
    public float PrepRemaining => prepRemaining;

    // Observer pattern: the HUD, audio, boss and relics listen to these
    public event Action<GamePhase> PhaseChanged;
    public event Action<float> PrepTimeChanged; // seconds remaining
    public event Action BossAwakened;           // animator hook: the boss escapes its relic
    public event Action HuntStarted;
    public event Action RunExtracted;

    void Awake()
    {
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

    void OnEnable()
    {
        gameManager = GameManager.Instance;
        if (gameManager != null) gameManager.RunEnded += OnRunEnded;
    }

    void OnDisable()
    {
        if (gameManager != null) gameManager.RunEnded -= OnRunEnded;
    }

    void Start()
    {
        EnterPrep();
    }

    void Update()
    {
        if (phase != GamePhase.Prep) return;

        prepRemaining = Mathf.Max(0f, prepRemaining - Time.deltaTime);
        PrepTimeChanged?.Invoke(prepRemaining);

        if (prepRemaining <= 0f) BeginCutscene();
    }

    private void EnterPrep()
    {
        prepRemaining = prepDuration;
        if (bossCamera != null) bossCamera.SetActive(false);

        SetDaggerAbilities(daggersDuringPrep);
        SetPhase(GamePhase.Prep);
        PrepTimeChanged?.Invoke(prepRemaining);
    }

    // The boss relic calls this later to skip the countdown
    [ContextMenu("Skip Prep")]
    public void SkipPrep()
    {
        if (phase == GamePhase.Prep) BeginCutscene();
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
                if (boss != null) boss.StartChase();
            }
        }

        SetPhase(GamePhase.Hunt);
        HuntStarted?.Invoke();
    }

    // The ExitGate calls this
    public void CompleteRun()
    {
        if (phase != GamePhase.Hunt) return;

        if (bosses != null)
        {
            foreach (BossChaser boss in bosses)
            {
                if (boss != null) boss.StopChase();
            }
        }

        if (daggerThrower != null) daggerThrower.RestoreShatteredDaggers();

        SetPhase(GamePhase.Extracted);
        RunExtracted?.Invoke();

        // Temporary: the NPC intermission and score screen will replace this
        Debug.Log("Run extracted!");
        if (restartAfterExtract && GameManager.Instance != null) GameManager.Instance.RestartRun();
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