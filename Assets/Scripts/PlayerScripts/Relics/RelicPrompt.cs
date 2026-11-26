using DG.Tweening;
using TMPro;
using UnityEngine;

// A popup that shows the relic you just gained, or that the puzzle failed.
// Put it on an ACTIVE object with a CanvasGroup. It hides itself with alpha, so it can still listen.
[RequireComponent(typeof(CanvasGroup))]
public class RelicPrompt : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform box;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text buffText;
    [SerializeField] private TMP_Text debuffText;
    [SerializeField] private TMP_Text detailText;

    [Header("Colors")]
    [SerializeField] private Color successColor = new Color(1f, 0.85f, 0.3f, 1f);
    [SerializeField] private Color failColor = new Color(1f, 0.3f, 0.3f, 1f);
    [SerializeField] private Color buffColor = new Color(0.4f, 1f, 0.5f, 1f);
    [SerializeField] private Color debuffColor = new Color(1f, 0.4f, 0.4f, 1f);

    [Header("Timing")]
    [SerializeField] private float slideDistance = 80f;
    [SerializeField] private float showTime = 0.35f;
    [SerializeField] private float successHold = 3.5f;
    [SerializeField] private float failHold = 1.8f;
    [SerializeField] private float hideTime = 0.3f;

    private CanvasGroup group;
    private Vector2 restPosition;
    private Sequence sequence;

    void Awake()
    {
        group = GetComponent<CanvasGroup>();

        if (box == null) Debug.LogError("RelicPrompt: box is not assigned.", this);
        if (titleText == null) Debug.LogError("RelicPrompt: titleText is not assigned.", this);
        if (buffText == null) Debug.LogError("RelicPrompt: buffText is not assigned.", this);
        if (debuffText == null) Debug.LogError("RelicPrompt: debuffText is not assigned.", this);
        if (detailText == null) Debug.LogError("RelicPrompt: detailText is not assigned.", this);

        group.alpha = 0f;
        group.blocksRaycasts = false; // never blocks the puzzle or other UI
        group.interactable = false;

        if (box != null) restPosition = box.anchoredPosition;
    }

    void OnEnable()
    {
        RelicInventory.RelicClaimed += OnRelicClaimed; // static events
        RelicVault.PuzzleFailed += OnPuzzleFailed;
    }

    void OnDisable()
    {
        RelicInventory.RelicClaimed -= OnRelicClaimed;
        RelicVault.PuzzleFailed -= OnPuzzleFailed;
    }

    void OnDestroy()
    {
        DOTween.Kill(this);
    }

    private void OnRelicClaimed(RelicEffect buff, RelicEffect debuff)
    {
        if (box == null) return;

        titleText.text = "RELIC CLAIMED";
        titleText.color = successColor;

        buffText.gameObject.SetActive(true);
        debuffText.gameObject.SetActive(true);

        buffText.text = buff != null ? $"+ {buff.DisplayName}\n<size=70%>{buff.Description}</size>" : string.Empty;
        buffText.color = buffColor;

        debuffText.text = debuff != null ? $"- {debuff.DisplayName}\n<size=70%>{debuff.Description}</size>" : string.Empty;
        debuffText.color = debuffColor;

        detailText.text = debuff != null ? $"Score bonus +{debuff.ScoreBonus:0.##}x" : string.Empty;

        Play(successHold, false);
    }

    private void OnPuzzleFailed(float lockoutSeconds)
    {
        if (box == null) return;

        titleText.text = "PUZZLE FAILED";
        titleText.color = failColor;

        buffText.gameObject.SetActive(false);
        debuffText.gameObject.SetActive(false);

        detailText.text = $"The vault is locked for {lockoutSeconds:0.#}s";

        Play(failHold, true);
    }

    // Slide and fade in, hold, fade out. A new popup replaces the old one.
    private void Play(float hold, bool shake)
    {
        if (sequence != null) sequence.Kill();
        box.DOKill();

        group.alpha = 0f;
        box.anchoredPosition = restPosition + Vector2.up * slideDistance;

        sequence = DOTween.Sequence().SetUpdate(true).SetTarget(this);
        sequence.Append(group.DOFade(1f, showTime));
        sequence.Join(box.DOAnchorPos(restPosition, showTime).SetEase(Ease.OutBack));

        if (shake) sequence.Append(box.DOShakeAnchorPos(0.35f, 20f, 25, 90f).SetUpdate(true));

        sequence.AppendInterval(hold);
        sequence.Append(group.DOFade(0f, hideTime));
    }
}