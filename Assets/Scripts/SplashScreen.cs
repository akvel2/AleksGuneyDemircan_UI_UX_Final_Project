using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Splash sequence: the logo scales and fades in, the loading bar fades in and fills,
/// then the intro plays, the logo and bar punch, the screen fades to black
/// and the Main Menu opens (it is preloaded in the background meanwhile).
/// </summary>
public class SplashScreen : MonoBehaviour
{
    [SerializeField] private CanvasGroup logoGroup;
    [SerializeField] private CanvasGroup barGroup;
    [SerializeField] private UnityEngine.UI.Image barFill;
    [SerializeField] private UnityEngine.UI.Image fadeOverlay;
    [SerializeField] private AudioClip introClip;
    [SerializeField] private string nextSceneName = "MainMenu";

    [Header("Timing (seconds)")]
    [SerializeField] private float startDelay = 0.3f;
    [SerializeField] private float logoInDuration = 1.2f;
    [SerializeField] private float barInDuration = 0.4f;
    [SerializeField] private float loadDuration = 3f;
    [SerializeField] private float holdAfterLoaded = 1.2f;
    [SerializeField] private float fadeOutDuration = 0.8f;

    private Sequence sequence;
    private AsyncOperation preload;

    public void Configure(CanvasGroup logo, CanvasGroup bar, UnityEngine.UI.Image fill, UnityEngine.UI.Image fade, AudioClip intro)
    {
        logoGroup = logo;
        barGroup = bar;
        barFill = fill;
        fadeOverlay = fade;
        introClip = intro;
    }

    private void Start()
    {
        Transform logo = logoGroup.transform;
        Transform bar = barGroup.transform;

        logoGroup.alpha = 0f;
        logo.localScale = Vector3.one * 0.85f;
        barGroup.alpha = 0f;
        barFill.fillAmount = 0f;
        fadeOverlay.color = new Color(0f, 0f, 0f, 0f);

        if (Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            preload = SceneManager.LoadSceneAsync(nextSceneName);
            preload.allowSceneActivation = false;
        }
        else
        {
            Debug.LogWarning($"Scene '{nextSceneName}' is not in the Build Profiles scene list.");
        }

        // Normal (scaled) time: Unity caps each frame's step, so a hitch while the scene
        // starts cannot make the animation jump past the loading bar.
        Time.timeScale = 1f;
        sequence = DOTween.Sequence()
            .AppendInterval(startDelay)
            .Append(logoGroup.DOFade(1f, logoInDuration))
            .Join(logo.DOScale(1f, logoInDuration).SetEase(Ease.OutBack))
            .Append(barGroup.DOFade(1f, barInDuration))
            .Append(barFill.DOFillAmount(1f, loadDuration).SetEase(Ease.InOutSine))
            .AppendCallback(OnLoaded)
            .Append(logo.DOPunchScale(Vector3.one * 0.08f, 0.5f, 6, 0.6f))
            .Join(bar.DOPunchScale(new Vector3(0.04f, 0.5f, 0f), 0.45f, 6, 0.6f))
            .AppendInterval(holdAfterLoaded)
            .Append(fadeOverlay.DOFade(1f, fadeOutDuration))
            .OnComplete(OpenNextScene);
    }

    private void OnLoaded()
    {
        UIAudio.PlayMusic(introClip);
    }

    private void OpenNextScene()
    {
        if (preload != null)
        {
            preload.allowSceneActivation = true;
        }
    }

    private void OnDestroy()
    {
        sequence?.Kill();
    }
}
