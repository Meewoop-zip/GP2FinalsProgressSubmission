using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Walk through the gate, black out, show "Extracted", wait for a key, then open the NPC panel.
public class ExtractionCutscene : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private Transform player;
    [Tooltip("Optional. Gets this trigger when the walk starts, for your future animation.")]
    [SerializeField] private Animator playerAnimator;
    [SerializeField] private string extractTrigger = "Extract";

    [Header("Walk through the gate")]
    [SerializeField] private float walkDuration = 1.2f;
    [SerializeField, Range(0.3f, 1f)] private float endScale = 0.7f;

    [Header("Screen")]
    [Tooltip("The overlay object. Keep it INACTIVE in the scene: the script switches it on.")]
    [SerializeField] private GameObject overlayRoot;
    [SerializeField] private Image blackout;
    [SerializeField] private float fadeToBlackTime = 0.8f;

    [Header("Title")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private float titleTime = 1f;
    [SerializeField] private float titleStartSpacing = 40f;
    [SerializeField] private float titleStartScale = 1.3f;

    [Header("Subtext")]
    [SerializeField] private TMP_Text subText;
    [SerializeField] private float subDelay = 0.6f;
    [SerializeField] private float subFadeTime = 0.8f;

    [Header("Continue")]
    [SerializeField] private TMP_Text continuePrompt;
    [Tooltip("Keys are ignored until the prompt appears, so the E press cannot skip it.")]
    [SerializeField] private float promptDelay = 0.8f;
    [Tooltip("Seconds for the prompt to fade from dim to bright.")]
    [SerializeField] private float promptPulseTime = 0.8f;
    [SerializeField] private float textFadeOutTime = 0.4f;

    [Header("Next")]
    [SerializeField] private IntermissionPanel intermission;

    private Rigidbody2D playerBody;
    private SpriteRenderer playerSprite;
    private Sequence sequence;
    private Tween pulse;
    private bool waitingForKey;

    public bool IsPlaying { get; private set; }

    // Observer pattern: audio and the HUD can listen
    public event Action Finished;

    void Awake()
    {
        if (player == null) Debug.LogError("ExtractionCutscene: player is not assigned.", this);
        if (overlayRoot == null) Debug.LogError("ExtractionCutscene: overlayRoot is not assigned.", this);
        if (blackout == null) Debug.LogError("ExtractionCutscene: blackout is not assigned.", this);
        if (titleText == null) Debug.LogError("ExtractionCutscene: titleText is not assigned.", this);
        if (subText == null) Debug.LogError("ExtractionCutscene: subText is not assigned.", this);
        if (continuePrompt == null) Debug.LogError("ExtractionCutscene: continuePrompt is not assigned.", this);
        if (intermission == null) Debug.LogWarning("ExtractionCutscene: no intermission assigned, the next day loads straight after.", this);

        if (player != null)
        {
            playerBody = player.GetComponent<Rigidbody2D>();
            playerSprite = player.GetComponentInChildren<SpriteRenderer>();
        }

        if (overlayRoot != null) overlayRoot.SetActive(false);
    }

    void OnDestroy()
    {
        DOTween.Kill(this);
    }

    // PhaseController calls this after it has stopped the bosses and locked the player
    public void Play(Transform gate)
    {
        if (IsPlaying || player == null || overlayRoot == null) return;
        IsPlaying = true;

        // The player cannot be hurt while the physics body is off
        if (playerBody != null)
        {
            playerBody.linearVelocity = Vector2.zero;
            playerBody.simulated = false;
        }

        if (playerAnimator != null) playerAnimator.SetTrigger(extractTrigger);

        overlayRoot.SetActive(true);
        SetAlpha(blackout, 0f);
        SetAlpha(titleText, 0f);
        SetAlpha(subText, 0f);
        SetAlpha(continuePrompt, 0f);
        titleText.characterSpacing = titleStartSpacing;
        titleText.rectTransform.localScale = Vector3.one * titleStartScale;

        Vector3 endPosition = new Vector3(gate.position.x, gate.position.y, player.position.z);

        sequence = DOTween.Sequence().SetUpdate(true).SetTarget(this);

        // 1) Walk into the gate, shrinking and fading
        sequence.Append(player.DOMove(endPosition, walkDuration).SetEase(Ease.InOutSine));
        sequence.Join(player.DOScale(player.localScale * endScale, walkDuration).SetEase(Ease.InOutSine));
        if (playerSprite != null) sequence.Join(playerSprite.DOFade(0f, walkDuration));

        // 2) Fade to black
        sequence.Append(blackout.DOFade(1f, fadeToBlackTime));

        // 3) The title pops in
        sequence.Append(titleText.DOFade(1f, titleTime).SetEase(Ease.OutCubic));
        sequence.Join(titleText.rectTransform.DOScale(1f, titleTime).SetEase(Ease.OutCubic));
        sequence.Join(DOTween.To(() => titleText.characterSpacing, v => titleText.characterSpacing = v, 0f, titleTime)
                             .SetEase(Ease.OutCubic));

        // 4) The subtext fades in
        sequence.AppendInterval(subDelay);
        sequence.Append(subText.DOFade(1f, subFadeTime));

        // 5) Then the prompt starts pulsing
        sequence.AppendInterval(promptDelay);
        sequence.AppendCallback(ShowPrompt);
    }

    private void ShowPrompt()
    {
        SetAlpha(continuePrompt, 0.3f);
        pulse = continuePrompt.DOFade(1f, promptPulseTime)
                              .SetEase(Ease.InOutSine)
                              .SetLoops(-1, LoopType.Yoyo)
                              .SetUpdate(true)
                              .SetTarget(this);
        waitingForKey = true;
    }

    void Update()
    {
        if (!waitingForKey || !AnyKeyPressed()) return;

        waitingForKey = false;
        if (pulse != null) pulse.Kill();

        // 6) Text fades out and the NPC panel opens over the black screen
        sequence = DOTween.Sequence().SetUpdate(true).SetTarget(this);
        sequence.Append(titleText.DOFade(0f, textFadeOutTime));
        sequence.Join(subText.DOFade(0f, textFadeOutTime));
        sequence.Join(continuePrompt.DOFade(0f, textFadeOutTime));
        sequence.OnComplete(OpenNext);
    }

    private void OpenNext()
    {
        IsPlaying = false;
        Finished?.Invoke();

        if (intermission != null) intermission.Open();
        else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private static bool AnyKeyPressed()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.anyKey.wasPressedThisFrame) return true;

        Mouse mouse = Mouse.current;
        return mouse != null && mouse.leftButton.wasPressedThisFrame;
    }

    // Graphic is the base class of both Image and TMP_Text
    private static void SetAlpha(Graphic graphic, float alpha)
    {
        Color c = graphic.color;
        c.a = alpha;
        graphic.color = c;
    }
}