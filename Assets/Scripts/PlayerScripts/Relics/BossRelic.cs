using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The boss's relic in the prep room. Stand near it and HOLD E to wake the boss early.
[RequireComponent(typeof(Collider2D))]
public class BossRelic : MonoBehaviour
{
    [Header("Hold")]
    [SerializeField] private float holdSeconds = 1.5f;
    [Tooltip("How much faster the bar empties than it fills when you let go.")]
    [SerializeField] private float releaseSpeedMultiplier = 2f;

    [Header("Prompt (a world-space canvas child)")]
    [SerializeField] private GameObject promptRoot;
    [SerializeField] private TMP_Text promptText;
    [Tooltip("An Image set to Type: Filled.")]
    [SerializeField] private Image fillImage;
    [SerializeField] private string message = "Hold E to wake the boss early";

    private PlayerMovement player;
    private float progress;
    private bool finished;

    void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;

        if (promptRoot == null) Debug.LogError("BossRelic: promptRoot is not assigned.", this);
        if (promptText == null) Debug.LogError("BossRelic: promptText is not assigned.", this);
        if (fillImage == null) Debug.LogError("BossRelic: fillImage is not assigned.", this);

        if (promptText != null) promptText.text = message;
        SetPrompt(false);
    }

    void OnEnable()
    {
        PrepPhaseTimer.OnPrepEnded += OnPrepEnded; // static event
    }

    void OnDisable()
    {
        PrepPhaseTimer.OnPrepEnded -= OnPrepEnded;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (finished || !other.TryGetComponent(out PlayerMovement p)) return;

        player = p;
        SetPrompt(true);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.TryGetComponent(out PlayerMovement p) || p != player) return;

        player = null;
        progress = 0f;
        SetFill();
        SetPrompt(false);
    }

    void Update()
    {
        if (finished || player == null) return;

        Keyboard kb = Keyboard.current;
        bool holding = kb != null && kb.eKey.isPressed && CanHold();
        float step = Time.deltaTime / Mathf.Max(0.05f, holdSeconds);

        progress = holding ? progress + step : Mathf.Max(0f, progress - step * releaseSpeedMultiplier);
        SetFill();

        if (progress >= 1f) Activate();
    }

    // Prep only, and not while a puzzle (or anything else) holds the movement lock
    private bool CanHold()
    {
        PhaseController phase = PhaseController.Instance;
        if (phase == null || phase.CurrentPhase != GamePhase.Prep) return false;
        return PrepPhaseTimer.IsPrepOpen && !player.IsMovementLocked;
    }

    private void Activate()
    {
        finished = true;
        SetPrompt(false);

        PhaseController phase = PhaseController.Instance;
        if (phase != null) phase.SkipPrep(); // ends the shared timer, which starts the cutscene
    }

    // The timer ran out or every relic was collected: the relic is no longer usable
    private void OnPrepEnded()
    {
        finished = true;
        progress = 0f;
        SetPrompt(false);
    }

    private void SetFill()
    {
        if (fillImage != null) fillImage.fillAmount = progress;
    }

    private void SetPrompt(bool visible)
    {
        if (promptRoot != null) promptRoot.SetActive(visible);
    }
}