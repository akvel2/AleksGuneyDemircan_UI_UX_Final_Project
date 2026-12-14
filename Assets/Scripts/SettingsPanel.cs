using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The Settings panel: pops and fades in on Open, closes faster on Back (or Esc).
/// Every change is applied at once and saved when the panel closes.
/// </summary>
public class SettingsPanel : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform panel;

    [Header("Controls")]
    [SerializeField] private UnityEngine.UI.Slider masterVolumeSlider;
    [SerializeField] private UnityEngine.UI.Slider musicVolumeSlider;
    [SerializeField] private UnityEngine.UI.Slider effectsVolumeSlider;
    [SerializeField] private UnityEngine.UI.Toggle musicToggle;
    [SerializeField] private UnityEngine.UI.Toggle screenShakeToggle;
    [SerializeField] private UnityEngine.UI.Toggle fullscreenToggle;
    [SerializeField] private OptionCycler qualityCycler;
    [SerializeField] private UnityEngine.UI.Button backButton;

    [Header("Animation (seconds)")]
    [SerializeField] private float openDuration = 0.35f;
    [SerializeField] private float closeDuration = 0.18f;

    [Tooltip("Off in the Game scene, where Esc goes through the pause menu instead.")]
    [SerializeField] private bool closeWithEscape = true;

    private Sequence transition;

    public bool IsOpen { get; private set; }

    public void Configure(CanvasGroup canvasGroup, RectTransform panelRect,
        UnityEngine.UI.Slider master, UnityEngine.UI.Slider music, UnityEngine.UI.Slider effects,
        UnityEngine.UI.Toggle musicOn, UnityEngine.UI.Toggle shake, UnityEngine.UI.Toggle fullscreen,
        OptionCycler quality, UnityEngine.UI.Button back)
    {
        group = canvasGroup;
        panel = panelRect;
        masterVolumeSlider = master;
        musicVolumeSlider = music;
        effectsVolumeSlider = effects;
        musicToggle = musicOn;
        screenShakeToggle = shake;
        fullscreenToggle = fullscreen;
        qualityCycler = quality;
        backButton = back;
    }

    private void Awake()
    {
        masterVolumeSlider.onValueChanged.AddListener(v => GameSettings.MasterVolume = v);
        musicVolumeSlider.onValueChanged.AddListener(v => GameSettings.MusicVolume = v);
        effectsVolumeSlider.onValueChanged.AddListener(v => GameSettings.EffectsVolume = v);
        musicToggle.onValueChanged.AddListener(on => GameSettings.MusicOn = on);
        screenShakeToggle.onValueChanged.AddListener(on => GameSettings.ScreenShake = on);
        fullscreenToggle.onValueChanged.AddListener(on => GameSettings.Fullscreen = on);
        qualityCycler.ValueChanged += level => GameSettings.Quality = level;
        backButton.onClick.AddListener(Close);
    }

    private void Update()
    {
        if (closeWithEscape && IsOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Close();
        }
    }

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        gameObject.SetActive(true);
        LoadValues();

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

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        GameSettings.Save();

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

    private void LoadValues()
    {
        masterVolumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
        musicVolumeSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
        effectsVolumeSlider.SetValueWithoutNotify(GameSettings.EffectsVolume);
        SetToggle(musicToggle, GameSettings.MusicOn);
        SetToggle(screenShakeToggle, GameSettings.ScreenShake);
        SetToggle(fullscreenToggle, GameSettings.Fullscreen);
        qualityCycler.SetOptions(QualitySettings.names, GameSettings.Quality);
    }

    private static void SetToggle(UnityEngine.UI.Toggle toggle, bool isOn)
    {
        toggle.SetIsOnWithoutNotify(isOn);
        var text = toggle.GetComponent<ToggleText>();
        if (text != null) text.Refresh(isOn);
    }

    private void OnDestroy()
    {
        transition?.Kill();
    }
}
