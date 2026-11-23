using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// The extraction point. Stand inside and press E. Works inside a chunk prefab (no scene reference needed).
[RequireComponent(typeof(Collider2D))]
public class ExitGate : MonoBehaviour
{
    [Tooltip("Optional. Leave empty inside prefabs: PhaseController.Instance is used.")]
    [SerializeField] private PhaseController phaseController;
    [Tooltip("Where the player walks to during the cutscene. Empty = the gate's center.")]
    [SerializeField] private Transform walkThroughPoint;
    [Tooltip("Optional world-space text above the gate.")]
    [SerializeField] private TMP_Text promptText;

    private bool playerInside;
    private bool promptShown;
    private ScoreManager score;
    private DayClock clock;

    void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        SetPrompt(null);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.TryGetComponent(out PlayerMovement player)) return;

        playerInside = true;

        // Observer pattern: the prompt only rebuilds when something changes
        score = ScoreManager.Instance;
        clock = DayClock.Instance;
        if (score != null) score.ScoreChanged += OnScoreChanged;
        if (clock != null) clock.StageChanged += OnStageChanged;

        RefreshPrompt();
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.TryGetComponent(out PlayerMovement player)) return;
        Leave();
    }

    void OnDisable()
    {
        Leave();
    }

    private void Leave()
    {
        if (!playerInside) return;
        playerInside = false;

        if (score != null) score.ScoreChanged -= OnScoreChanged;
        if (clock != null) clock.StageChanged -= OnStageChanged;
        SetPrompt(null);
    }

    private void OnScoreChanged(int day, int banked) { RefreshPrompt(); }
    private void OnStageChanged(DayStage stage) { RefreshPrompt(); }

    void Update()
    {
        if (!playerInside) return;

        if (phaseController == null) phaseController = PhaseController.Instance;
        if (phaseController == null) return;

        // The run is over (extracting): hide the prompt
        if (promptShown && phaseController.CurrentPhase != GamePhase.Hunt) SetPrompt(null);

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.eKey.wasPressedThisFrame)
            phaseController.TryExtract(walkThroughPoint != null ? walkThroughPoint : transform);
    }

    private void RefreshPrompt()
    {
        if (phaseController == null) phaseController = PhaseController.Instance;
        if (phaseController == null || phaseController.CurrentPhase != GamePhase.Hunt) return;

        if (score == null || score.CanExtract)
        {
            float toll = clock != null ? clock.CurrentTollPercent : 0f;
            SetPrompt($"Press E to extract (toll {toll:P0})");
        }
        else
        {
            SetPrompt($"Gate locked: needs {score.MinimumToLeave} (you have {score.DayScore})");
        }
    }

    private void SetPrompt(string text)
    {
        promptShown = text != null;
        if (promptText == null) return;

        promptText.gameObject.SetActive(promptShown);
        if (promptShown) promptText.text = text;
    }
}