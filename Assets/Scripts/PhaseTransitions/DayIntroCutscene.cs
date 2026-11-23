using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Plays at the start of every scene load: black screen, "DAY N", then a reveal.
// The game is frozen (timeScale 0) until the reveal finishes, so the prep timer and clock wait.
public class DayIntroCutscene : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The overlay object. Keep it INACTIVE in the scene: the script switches it on.")]
    [SerializeField] private GameObject overlayRoot;
    [SerializeField] private Image blackout;
    [SerializeField] private TMP_Text dayText;
    [SerializeField] private TMP_Text subText;
    [Tooltip("Optional. Locked during the intro so no key presses are stored.")]
    [SerializeField] private PlayerMovement player;

    [Header("Timing")]
    [SerializeField] private float holdBefore = 0.4f;
    [SerializeField] private float titleTime = 0.9f;
    [SerializeField] private float titleStartSpacing = 40f;
    [SerializeField] private float titleStartScale = 1.3f;
    [SerializeField] private float subFadeTime = 0.6f;
    [SerializeField] private float holdTime = 1.2f;
    [SerializeField] private float textFadeOutTime = 0.4f;
    [SerializeField] private float revealTime = 0.9f;

    [Header("Text")]
    [Tooltip("One line per day (day 1, day 2...). The last line is used for later days. Leave empty for none.")]
    [SerializeField]
    private string[] subtitles =
    {
        "The relics are waiting...",
        "They remember you.",
        "They hate you more."
    };

    private Sequence sequence;

    void Awake()
    {
        if (overlayRoot == null || blackout == null || dayText == null || subText == null)
        {
            Debug.LogError("DayIntroCutscene: a reference is not assigned.", this);
            return;
        }

        // Frozen and black BEFORE the first frame is drawn
        Time.timeScale = 0f;
        if (player != null) player.SetMovementLocked(true);

        overlayRoot.SetActive(true);
        SetAlpha(blackout, 1f);
        SetAlpha(dayText, 0f);
        SetAlpha(subText, 0f);
        dayText.characterSpacing = titleStartSpacing;
        dayText.rectTransform.localScale = Vector3.one * titleStartScale;
    }

    void Start()
    {
        if (overlayRoot == null || blackout == null || dayText == null || subText == null) return;

        int day = ScoreManager.Instance != null ? ScoreManager.Instance.CurrentDay : 1;
        dayText.text = $"DAY {day}";
        subText.text = PickSubtitle(day);

        sequence = DOTween.Sequence().SetUpdate(true).SetTarget(this);
        sequence.AppendInterval(holdBefore);

        // The title pops in: it scales down, fades up and its letters close together
        sequence.Append(dayText.DOFade(1f, titleTime).SetEase(Ease.OutCubic));
        sequence.Join(dayText.rectTransform.DOScale(1f, titleTime).SetEase(Ease.OutCubic));
        sequence.Join(DOTween.To(() => dayText.characterSpacing, v => dayText.characterSpacing = v, 0f, titleTime)
                             .SetEase(Ease.OutCubic));

        sequence.Append(subText.DOFade(1f, subFadeTime));
        sequence.AppendInterval(holdTime);

        sequence.Append(dayText.DOFade(0f, textFadeOutTime));
        sequence.Join(subText.DOFade(0f, textFadeOutTime));

        // The black screen clears over a frozen world
        sequence.Append(blackout.DOFade(0f, revealTime));
        sequence.OnComplete(Finish);
    }

    private string PickSubtitle(int day)
    {
        if (subtitles == null || subtitles.Length == 0) return string.Empty;
        return subtitles[Mathf.Clamp(day - 1, 0, subtitles.Length - 1)];
    }

    private void Finish()
    {
        Time.timeScale = 1f;
        if (player != null) player.SetMovementLocked(false);
        overlayRoot.SetActive(false);
    }

    void OnDestroy()
    {
        DOTween.Kill(this);
        Time.timeScale = 1f; // never leave the game frozen if the scene unloads mid-intro
    }

    private static void SetAlpha(Graphic graphic, float alpha)
    {
        Color c = graphic.color;
        c.a = alpha;
        graphic.color = c;
    }
}