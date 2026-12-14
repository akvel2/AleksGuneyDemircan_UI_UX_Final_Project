using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Pause menu: freezes the game (timeScale 0), pops in on the parchment,
/// and offers Resume, Settings and Main Menu. Esc is routed here by GameManager.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform panel;
    [SerializeField] private UnityEngine.UI.Button resumeButton;
    [SerializeField] private UnityEngine.UI.Button settingsButton;
    [SerializeField] private UnityEngine.UI.Button mainMenuButton;
    [SerializeField] private SettingsPanel settingsPanel;
    [SerializeField] private string menuSceneName = "MainMenu";

    [Header("Animation (seconds)")]
    [SerializeField] private float openDuration = 0.35f;
    [SerializeField] private float closeDuration = 0.18f;
    [SerializeField] private float clickDelay = 0.25f;

    private Sequence transition;
    private bool leaving;

    public bool IsPaused { get; private set; }

    public void Configure(CanvasGroup canvasGroup, RectTransform panelRect, UnityEngine.UI.Button resume,
        UnityEngine.UI.Button settings, UnityEngine.UI.Button mainMenu, SettingsPanel settingsScreen)
    {
        group = canvasGroup;
        panel = panelRect;
        resumeButton = resume;
        settingsButton = settings;
        mainMenuButton = mainMenu;
        settingsPanel = settingsScreen;
    }

    private void Awake()
    {
        resumeButton.onClick.AddListener(Resume);
        settingsButton.onClick.AddListener(OpenSettings);
        mainMenuButton.onClick.AddListener(GoToMainMenu);
    }

    /// <summary>Esc: close Settings if it is open, otherwise toggle the pause.</summary>
    public void HandleEscape()
    {
        if (leaving) return;
        if (settingsPanel != null && settingsPanel.IsOpen)
        {
            settingsPanel.Close();
        }
        else if (IsPaused)
        {
            Resume();
        }
        else
        {
            Pause();
        }
    }

    public void Pause()
    {
        if (IsPaused) return;
        IsPaused = true;
        Time.timeScale = 0f;
        gameObject.SetActive(true);

        transition?.Kill();
        group.alpha = 0f;
        group.blocksRaycasts = true;
        group.interactable = false;
        panel.localScale = Vector3.one * 0.85f;
        transition = DOTween.Sequence().SetUpdate(true)
            .Append(group.DOFade(1f, openDuration * 0.8f))
            .Join(panel.DOScale(1f, openDuration).SetEase(Ease.OutBack))
            .OnComplete(() => group.interactable = true);
    }

    public void Resume()
    {
        if (!IsPaused || leaving) return;
        if (settingsPanel != null && settingsPanel.IsOpen) settingsPanel.Close();
        IsPaused = false;
        Time.timeScale = 1f;

        transition?.Kill();
        group.interactable = false;
        transition = DOTween.Sequence().SetUpdate(true)
            .Append(group.DOFade(0f, closeDuration))
            .Join(panel.DOScale(0.9f, closeDuration).SetEase(Ease.InSine))
            .OnComplete(() =>
            {
                group.blocksRaycasts = false;
                gameObject.SetActive(false);
            });
    }

    private void OpenSettings()
    {
        if (settingsPanel != null) settingsPanel.Open();
    }

    private void GoToMainMenu()
    {
        if (leaving) return;
        leaving = true;
        DOVirtual.DelayedCall(clickDelay, () =>
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(menuSceneName);
        }).SetUpdate(true);
    }

    private void OnDestroy()
    {
        transition?.Kill();
    }
}
