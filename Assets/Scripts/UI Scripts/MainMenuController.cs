using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [Header("Screens")]
    [SerializeField] private CanvasGroup mainGroup;
    [SerializeField] private CanvasGroup settingsGroup;
    [SerializeField] private CanvasGroup controlsGroup;

    [Header("Animated Controls")]
    [SerializeField] private Transform title;
    [SerializeField] private Transform[] buttonTransforms;
    [SerializeField] private CanvasGroup fadeOverlay;

    [Header("Settings Controls")]
    [SerializeField] private Toggle fullscreenToggle;

    [Header("Scenes")]
    [SerializeField] private string gameSceneName = "MovementText";
    //[SerializeField] private string tutorialSceneName = "Tutorial";
    [SerializeField] private Button tutorialButton;

    [Header("Timing")]
    [SerializeField] private float duration = 0.3f;
    [SerializeField] private float stagger = 0.08f;

    private Sequence currentTween;
    private CanvasGroup currentScreen;
    private bool isBusy;

    private void Awake()
    {
        Time.timeScale = 1f;
        HideNow(mainGroup);
        HideNow(settingsGroup);
        HideNow(controlsGroup);

        if (fullscreenToggle != null)
        {
            fullscreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
            fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
        }

        //if (tutorialButton != null)
            //tutorialButton.interactable = Application.CanStreamedLevelBeLoaded(tutorialSceneName);
    }

    private void Start()
    {
        fadeOverlay.alpha = 1f;
        fadeOverlay.blocksRaycasts = true;
        fadeOverlay.DOFade(0f, 0.5f).SetUpdate(true).OnComplete(() => fadeOverlay.blocksRaycasts = false);

        if (title != null)
        {
            title.localScale = Vector3.one * 0.5f;
            title.DOScale(1f, 0.6f).SetEase(Ease.OutBack).SetUpdate(true);
        }

        OpenScreen(mainGroup);
    }

    private void Update()
    {
        //escape goes back to the main screen from Settings or Controls.
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && currentScreen != mainGroup)
            OpenScreen(mainGroup);
    }


    public void OnStartGamePressed() { LoadScene(gameSceneName); }
    //public void OnPlayTutorialPressed() { LoadScene(tutorialSceneName); }
    public void OnSettingsPressed() { OpenScreen(settingsGroup); }
    public void OnControlsPressed() { OpenScreen(controlsGroup); }
    public void OnBackPressed() { OpenScreen(mainGroup); }

    public void OnExitPressed()
    {
        if (isBusy) return;
        isBusy = true;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    //----- Settings -----

    public void SetFullscreen(bool isOn)
    {
        Screen.fullScreen = isOn;
    }

    //----- Screens -----

    private void OpenScreen(CanvasGroup next)
    {
        //ignores clicks while a screen change is already playing.
        if (isBusy || next == currentScreen) return;
        isBusy = true;

        currentTween?.Kill();

        CanvasGroup old = currentScreen;
        currentScreen = next;

        if (next == mainGroup) PrepareButtons();

        currentTween = DOTween.Sequence().SetUpdate(true);

        if (old != null)
        {
            old.interactable = false;
            currentTween.Append(old.DOFade(0f, duration));
            currentTween.AppendCallback(() => old.blocksRaycasts = false);
        }

        next.blocksRaycasts = true;
        currentTween.Append(next.DOFade(1f, duration));

        if (next == mainGroup) currentTween.Join(CreateButtonIntro());

        currentTween.OnComplete(() =>
        {
            next.interactable = true;
            isBusy = false;
        });

        currentTween.OnKill(() => currentTween = null);
    }

    private Sequence CreateButtonIntro()
    {
        Sequence buttons = DOTween.Sequence();

        for (int i = 0; i < buttonTransforms.Length; i++)
        {
            buttons.Insert(i * stagger, buttonTransforms[i].DOScale(1f, 0.2f).SetEase(Ease.OutBack));
        }

        return buttons;
    }

    private void PrepareButtons()
    {
        for (int i = 0; i < buttonTransforms.Length; i++)
            buttonTransforms[i].localScale = Vector3.one * 0.85f;
    }

    private void HideNow(CanvasGroup group)
    {
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    //----- Scenes -----

    private void LoadScene(string sceneName)
    {
        if (isBusy) return;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("Scene '" + sceneName + "' is not in Build Settings, or the name is misspelled.", this);
            return;
        }

        isBusy = true;
        fadeOverlay.blocksRaycasts = true;
        fadeOverlay.DOFade(1f, 0.5f).SetUpdate(true).OnComplete(() => SceneManager.LoadScene(sceneName));
    }
}