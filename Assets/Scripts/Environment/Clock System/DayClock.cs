using System;
using UnityEngine;

public enum DayStage { Day, Dusk, Night, Dawn }

// The day-night clock. Starts when the hunt starts (after prep and the boss cutscene), ends at extraction or death.
[Serializable]
public class StageSettings
{
    public DayStage stage;
    [Tooltip("Seconds this stage lasts (before the length multiplier).")]
    public float duration = 60f;
    [Tooltip("Share of the day's score taken when you extract during this stage. 0.9 = 90%.")]
    [Range(0f, 1f)] public float tollPercent = 0.9f;
    [Tooltip("How enraged the boss is during this stage. Used by the boss scaling later.")]
    [Range(0f, 1f)] public float bossRage = 0f;

    public StageSettings(DayStage stage, float duration, float tollPercent, float bossRage)
    {
        this.stage = stage;
        this.duration = duration;
        this.tollPercent = tollPercent;
        this.bossRage = bossRage;
    }
}

// The day-night clock. Starts when prep starts, pauses in the cutscene, ends at extraction or death.
public class DayClock : MonoBehaviour
{
    public static DayClock Instance { get; private set; }

    [SerializeField] private PhaseController phaseController;

    [Header("Stages (in order)")]
    [SerializeField]
    private StageSettings[] stages =
    {

        new StageSettings(DayStage.Day,  120f, 0.9f, 0f),
        new StageSettings(DayStage.Dusk,  60f, 0.6f, 0.5f),
        new StageSettings(DayStage.Night, 60f, 0.4f, 1f),
        new StageSettings(DayStage.Dawn,  20f, 0f,   1f)
    };

    [Tooltip("Scales every stage length. A relic can change this later (0.8 = 20% shorter days).")]
    [SerializeField, Min(0.1f)] private float lengthMultiplier = 1f;

    private int stageIndex;
    private float stageElapsed;
    private bool running;
    private bool paused;
    private GameManager gameManager;

    public DayStage CurrentStage => stages[stageIndex].stage;
    public float CurrentTollPercent => stages[stageIndex].tollPercent;
    public float CurrentBossRage => stages[stageIndex].bossRage;
    public bool IsDawn => CurrentStage == DayStage.Dawn;
    public bool IsRunning => running;
    public float StageRemaining => Mathf.Max(0f, StageDuration(stageIndex) - stageElapsed);
    public float StageProgress01 => Mathf.Clamp01(stageElapsed / Mathf.Max(0.01f, StageDuration(stageIndex)));

    // Observer pattern: the HUD, boss scaling and audio listen to these
    public event Action<DayStage> StageChanged;
    public event Action DawnExpired; // the finisher attack listens to this later

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (stages == null || stages.Length == 0)
            Debug.LogError("DayClock: no stages configured.", this);
        if (phaseController == null)
            Debug.LogWarning("DayClock: phaseController is not assigned, the clock will not pause in the cutscene.", this);
    }

    void OnEnable()
    {

        if (phaseController != null) phaseController.PhaseChanged += OnPhaseChanged;
    }

    void Start()
    {
        // Subscribed here because GameManager.Instance is set in its own Awake
        gameManager = GameManager.Instance;
        if (gameManager != null) gameManager.RunEnded += StopClock;
    }

    void OnDisable()
    {
        if (phaseController != null) phaseController.PhaseChanged -= OnPhaseChanged;
        if (gameManager != null) gameManager.RunEnded -= StopClock;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (!running || paused || stages == null || stages.Length == 0) return;

        stageElapsed += Time.deltaTime;
        if (stageElapsed < StageDuration(stageIndex)) return;

        if (stageIndex < stages.Length - 1)
        {
            stageIndex++;
            stageElapsed = 0f;
            Debug.Log($"Stage: {CurrentStage} (toll {CurrentTollPercent:P0})"); // temporary, remove once the HUD exists
            StageChanged?.Invoke(CurrentStage);
        }
        else
        {
            running = false; // the last stage (Dawn) ran out
            Debug.Log("Dawn expired!"); // temporary, the finisher will replace this
            DawnExpired?.Invoke();
        }
    }

    private float StageDuration(int index)
    {
        return stages[index].duration * lengthMultiplier;
    }

    private void StartClock()
    {
        if (stages == null || stages.Length == 0) return;

        stageIndex = 0;
        stageElapsed = 0f;
        paused = false;
        running = true;
        StageChanged?.Invoke(CurrentStage);
    }

    private void StopClock()
    {
        running = false;
    }

    private void OnPhaseChanged(GamePhase phase)
    {
        if (phase == GamePhase.Hunt)
        {
            if (!running) StartClock(); // first time the hunt begins
            else paused = false;
        }
        else if (phase == GamePhase.Cutscene) paused = true;
        else if (phase == GamePhase.Extracted) running = false;
    }

    // A relic buff or debuff can call this for shorter or longer days
    public void SetLengthMultiplier(float multiplier)
    {
        lengthMultiplier = Mathf.Max(0.1f, multiplier);
    }
}