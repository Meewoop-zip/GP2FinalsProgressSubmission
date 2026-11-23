using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The NPC between days. Spend banked score to remove debuffs, confirm, then continue to the next day.
public class IntermissionPanel : MonoBehaviour
{
    [Header("Panel")]
    [Tooltip("The visual panel (a child with a CanvasGroup). Keep it INACTIVE: the script switches it on.")]
    [SerializeField] private CanvasGroup panel;
    [SerializeField] private float fadeInTime = 0.5f;

    [Header("NPC")]
    [Tooltip("The NPC's root RectTransform. If it sits in a layout group, assign the group's object instead.")]
    [SerializeField] private RectTransform npcImage;
    [SerializeField] private float bobHeight = 8f;
    [Tooltip("Seconds for one up or down movement.")]
    [SerializeField] private float bobDuration = 1.2f;
    [Tooltip("Optional. Triggers used: Talk, Cleanse, Farewell.")]
    [SerializeField] private Animator npcAnimator;
    [SerializeField] private TMP_Text dialogueText;
    [Tooltip("Characters per second.")]
    [SerializeField] private float typeSpeed = 40f;

    [Header("Lines")]
    [SerializeField]
    private string[] greetingLines =
    {
        "Back from the dark, thief? The relics cling to you.",
        "You are still breathing. Good. Let us see what they did to you."
    };
    [SerializeField]
    private string[] cleanseLines =
    {
        "One curse lifted. They will not forgive you for this.",
        "Gone. For now."
    };
    [SerializeField]
    private string[] cantAffordLines =
    {
        "Your purse is too light for that one.",
        "I do not work for free, thief."
    };
    [SerializeField]
    private string[] nothingLeftLines =
    {
        "Not a single curse on you. Greedy or lucky?"
    };
    [SerializeField]
    private string[] farewellLines =
    {
        "The relics are waiting. Go."
    };

    [Header("Cleanse list")]
    [SerializeField] private Transform listRoot;
    [SerializeField] private CleanseRow rowPrefab;
    [SerializeField] private GameObject emptyListNote;
    [SerializeField] private TMP_Text summaryText;
    [SerializeField] private TMP_Text bankText;
    [SerializeField] private Button continueButton;
    [SerializeField] private float rowPopTime = 0.3f;
    [SerializeField] private float rowStagger = 0.08f;

    [Header("Confirm popup")]
    [Tooltip("The whole popup (dimmer + box). Keep it INACTIVE: the script switches it on.")]
    [SerializeField] private CanvasGroup confirmGroup;
    [SerializeField] private RectTransform confirmBox;
    [SerializeField] private Button yesButton;
    [SerializeField] private Button noButton;

    [Header("Leaving")]
    [Tooltip("How long the NPC's farewell stays before the screen fades out.")]
    [SerializeField] private float farewellHold = 1.2f;
    [SerializeField] private float closeFadeTime = 0.7f;

    private readonly List<CleanseRow> rows = new List<CleanseRow>();

    private ScoreManager score;
    private Tween typeTween;
    private Tween bankTween;
    private float typeCounter;
    private int shownBank;
    private bool isOpen;
    private bool confirmOpen;
    private bool closing;
    private int lastEarned;
    private int lastToll;
    private int lastKept;

    // Observer pattern: audio and the Style system can listen
    public event Action<RelicEffect> Cleansed;

    void Awake()
    {
        if (panel == null) Debug.LogError("IntermissionPanel: panel is not assigned.", this);
        if (listRoot == null) Debug.LogError("IntermissionPanel: listRoot is not assigned.", this);
        if (rowPrefab == null) Debug.LogError("IntermissionPanel: rowPrefab is not assigned.", this);
        if (dialogueText == null) Debug.LogError("IntermissionPanel: dialogueText is not assigned.", this);
        if (confirmGroup == null) Debug.LogError("IntermissionPanel: confirmGroup is not assigned.", this);
        if (confirmBox == null) Debug.LogError("IntermissionPanel: confirmBox is not assigned.", this);

        if (continueButton == null) Debug.LogError("IntermissionPanel: continueButton is not assigned.", this);
        else continueButton.onClick.AddListener(OpenConfirm);

        if (yesButton == null) Debug.LogError("IntermissionPanel: yesButton is not assigned.", this);
        else yesButton.onClick.AddListener(OnYes);

        if (noButton == null) Debug.LogError("IntermissionPanel: noButton is not assigned.", this);
        else noButton.onClick.AddListener(OnNo);

        if (panel != null) panel.gameObject.SetActive(false);
        if (confirmGroup != null) confirmGroup.gameObject.SetActive(false);
    }

    void Start()
    {
        // Subscribed here because ScoreManager.Instance is set in its own Awake
        score = ScoreManager.Instance;
        if (score != null) score.ExtractionScored += OnExtractionScored;
    }

    void OnDestroy()
    {
        DOTween.Kill(this);

        if (score != null) score.ExtractionScored -= OnExtractionScored;
        if (continueButton != null) continueButton.onClick.RemoveListener(OpenConfirm);
        if (yesButton != null) yesButton.onClick.RemoveListener(OnYes);
        if (noButton != null) noButton.onClick.RemoveListener(OnNo);
    }

    // Remembers the numbers for the summary line
    private void OnExtractionScored(int earned, int toll, int kept)
    {
        lastEarned = earned;
        lastToll = toll;
        lastKept = kept;
    }

    // ExtractionCutscene calls this
    public void Open()
    {
        if (isOpen || panel == null) return;
        isOpen = true;
        closing = false;

        panel.alpha = 0f;
        panel.interactable = true;
        panel.blocksRaycasts = true;
        panel.gameObject.SetActive(true);
        continueButton.interactable = true;

        if (score != null && summaryText != null)
            summaryText.text = $"Day {score.CurrentDay - 1} cleared\nEarned {lastEarned}   Toll -{lastToll}   Kept {lastKept}";

        shownBank = score != null ? score.BankedScore : 0;
        if (bankText != null) bankText.text = $"Banked: {shownBank}";

        Rebuild(true);
        StartBob();

        panel.DOFade(1f, fadeInTime).SetUpdate(true).SetTarget(this).OnComplete(Greet);
    }

    private void Greet()
    {
        Say(PickLine(HasDebuffs() ? greetingLines : nothingLeftLines), "Talk");
    }

    // The NPC floats up and down forever
    private void StartBob()
    {
        if (npcImage == null) return;

        Vector2 start = npcImage.anchoredPosition;
        npcImage.DOAnchorPosY(start.y + bobHeight, bobDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true)
                .SetTarget(this);
    }

    private bool HasDebuffs()
    {
        IReadOnlyList<RelicEffect> held = RelicInventory.Held;
        for (int i = 0; i < held.Count; i++)
        {
            if (held[i].IsDebuff) return true;
        }
        return false;
    }

    // Builds one row for every debuff the player holds. Rows pop in one after another.
    private void Rebuild(bool animate)
    {
        for (int i = rows.Count - 1; i >= 0; i--)
        {
            Destroy(rows[i].gameObject);
        }
        rows.Clear();

        int banked = score != null ? score.BankedScore : 0;

        IReadOnlyList<RelicEffect> held = RelicInventory.Held;
        for (int i = 0; i < held.Count; i++)
        {
            RelicEffect effect = held[i];
            if (!effect.IsDebuff) continue;

            CleanseRow row = Instantiate(rowPrefab, listRoot);
            row.Setup(effect, banked >= effect.CleanseCost, OnCleanseClicked);

            if (animate)
            {
                row.transform.localScale = Vector3.zero;
                row.transform.DOScale(1f, rowPopTime)
                             .SetEase(Ease.OutBack)
                             .SetDelay(rows.Count * rowStagger)
                             .SetUpdate(true)
                             .SetTarget(this);
            }

            rows.Add(row);
        }

        if (emptyListNote != null) emptyListNote.SetActive(rows.Count == 0);
    }

    private void OnCleanseClicked(RelicEffect effect)
    {
        if (score == null || closing) return;

        if (score.SpendBanked(effect.CleanseCost))
        {
            RelicInventory.Remove(effect);
            Cleansed?.Invoke(effect);

            AnimateBank(score.BankedScore);
            Rebuild(false);
            Say(PickLine(HasDebuffs() ? cleanseLines : nothingLeftLines), "Cleanse");
        }
        else
        {
            Say(PickLine(cantAffordLines), "Talk");
        }
    }

    // The bank number counts down and the text punches
    private void AnimateBank(int target)
    {
        if (bankText == null) return;

        if (bankTween != null) bankTween.Kill();
        bankTween = DOTween.To(() => shownBank, v => { shownBank = v; bankText.text = $"Banked: {v}"; }, target, 0.4f)
                           .SetEase(Ease.OutQuad)
                           .SetUpdate(true)
                           .SetTarget(this);

        bankText.rectTransform.DOComplete(); // finishes a previous punch first, so the scale never drifts
        bankText.rectTransform.DOPunchScale(Vector3.one * 0.2f, 0.3f, 6, 0.5f).SetUpdate(true).SetTarget(this);
    }

    // ---- Confirm popup ----

    private void OpenConfirm()
    {
        if (confirmOpen || closing || confirmGroup == null) return;
        confirmOpen = true;

        confirmGroup.alpha = 0f;
        confirmGroup.interactable = true;
        confirmGroup.blocksRaycasts = true; // the dimmer blocks the buttons behind it
        confirmGroup.gameObject.SetActive(true);
        yesButton.interactable = true;
        noButton.interactable = true;

        confirmBox.localScale = Vector3.one * 0.8f;
        confirmGroup.DOFade(1f, 0.2f).SetUpdate(true).SetTarget(this);
        confirmBox.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetUpdate(true).SetTarget(this);
    }

    private void OnNo()
    {
        if (!confirmOpen || closing) return;
        confirmOpen = false;

        confirmGroup.blocksRaycasts = false;
        confirmGroup.DOFade(0f, 0.15f)
                    .SetUpdate(true)
                    .SetTarget(this)
                    .OnComplete(() => confirmGroup.gameObject.SetActive(false));
    }

    private void OnYes()
    {
        if (!confirmOpen || closing) return;
        confirmOpen = false;
        closing = true;

        yesButton.interactable = false;
        noButton.interactable = false;
        confirmGroup.blocksRaycasts = false;
        confirmGroup.DOFade(0f, 0.15f).SetUpdate(true).SetTarget(this);
        panel.interactable = false;

        // Farewell, a short hold, then the panel fades into the black screen behind it
        Say(PickLine(farewellLines), "Farewell");

        Sequence leave = DOTween.Sequence().SetUpdate(true).SetTarget(this);
        leave.AppendInterval(farewellHold);
        leave.Append(panel.DOFade(0f, closeFadeTime));
        leave.AppendCallback(LoadNextDay);
    }

    private void LoadNextDay()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); // the next day
    }

    // ---- Dialogue ----

    private string PickLine(string[] lines)
    {
        if (lines == null || lines.Length == 0) return string.Empty;
        return lines[UnityEngine.Random.Range(0, lines.Length)];
    }

    // The NPC speaks: a tweened typewriter effect, plus an optional animation trigger
    private void Say(string line, string animTrigger)
    {
        if (dialogueText == null) return;

        if (typeTween != null) typeTween.Kill();

        dialogueText.text = line;
        dialogueText.maxVisibleCharacters = 0;
        typeCounter = 0f;

        float seconds = line.Length / Mathf.Max(1f, typeSpeed);
        typeTween = DOTween.To(() => typeCounter, v =>
        {
            typeCounter = v;
            dialogueText.maxVisibleCharacters = Mathf.FloorToInt(v);
        }, line.Length, seconds)
                    .SetEase(Ease.Linear)
                    .SetUpdate(true)
                    .SetTarget(this)
                    .OnComplete(() => dialogueText.maxVisibleCharacters = int.MaxValue);

        if (npcAnimator != null && !string.IsNullOrEmpty(animTrigger)) npcAnimator.SetTrigger(animTrigger);
    }
}