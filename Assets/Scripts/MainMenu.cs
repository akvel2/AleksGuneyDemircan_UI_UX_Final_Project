using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Wires the Main Menu buttons. Waits for the button punch to finish before leaving the scene.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [SerializeField] private UnityEngine.UI.Button playButton;
    [SerializeField] private UnityEngine.UI.Button settingsButton;
    [SerializeField] private UnityEngine.UI.Button quitButton;
    [SerializeField] private SettingsPanel settingsPanel;
    [SerializeField] private string gameSceneName = "Game";
    [SerializeField] private float clickDelay = 0.25f;

    private bool leaving;

    public void Configure(UnityEngine.UI.Button play, UnityEngine.UI.Button settings, UnityEngine.UI.Button quit, SettingsPanel panel)
    {
        playButton = play;
        settingsButton = settings;
        quitButton = quit;
        settingsPanel = panel;
    }

    private void Awake()
    {
        if (playButton != null) playButton.onClick.AddListener(OnPlay);
        if (settingsButton != null) settingsButton.onClick.AddListener(OnSettings);
        if (quitButton != null) quitButton.onClick.AddListener(OnQuit);
    }

    private void OnPlay()
    {
        if (leaving) return;
        if (!Application.CanStreamedLevelBeLoaded(gameSceneName))
        {
            Debug.LogWarning($"Scene '{gameSceneName}' is not in the Build Profiles scene list.");
            return;
        }
        leaving = true;
        DOVirtual.DelayedCall(clickDelay, () => SceneManager.LoadScene(gameSceneName)).SetUpdate(true);
    }

    private void OnSettings()
    {
        if (settingsPanel != null)
        {
            settingsPanel.Open();
        }
        else
        {
            Debug.Log("Settings screen is not built yet.");
        }
    }

    private void OnQuit()
    {
        if (leaving) return;
        leaving = true;
        DOVirtual.DelayedCall(clickDelay, () =>
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }).SetUpdate(true);
    }
}
