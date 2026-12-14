using UnityEngine;

/// <summary>
/// Saved player settings (PlayerPrefs) and how they are applied.
/// Saved values are applied automatically when the game starts.
/// </summary>
public static class GameSettings
{
    private const string MasterVolumeKey = "settings.masterVolume";
    private const string MusicVolumeKey = "settings.musicVolume";
    private const string EffectsVolumeKey = "settings.effectsVolume";
    private const string MusicOnKey = "settings.musicOn";
    private const string ScreenShakeKey = "settings.screenShake";
    private const string FullscreenKey = "settings.fullscreen";
    private const string QualityKey = "settings.quality";

    public static float MasterVolume
    {
        get => PlayerPrefs.GetFloat(MasterVolumeKey, 1f);
        set { PlayerPrefs.SetFloat(MasterVolumeKey, Mathf.Clamp01(value)); AudioListener.volume = MasterVolume; }
    }

    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(MusicVolumeKey, 0.8f);
        set { PlayerPrefs.SetFloat(MusicVolumeKey, Mathf.Clamp01(value)); UIAudio.SetMusicVolume(MusicVolume); }
    }

    public static float EffectsVolume
    {
        get => PlayerPrefs.GetFloat(EffectsVolumeKey, 0.8f);
        set { PlayerPrefs.SetFloat(EffectsVolumeKey, Mathf.Clamp01(value)); UIAudio.SfxVolume = EffectsVolume; }
    }

    public static bool MusicOn
    {
        get => PlayerPrefs.GetInt(MusicOnKey, 1) == 1;
        set { PlayerPrefs.SetInt(MusicOnKey, value ? 1 : 0); UIAudio.SetMusicMuted(!value); }
    }

    /// <summary>Read by the game when it shakes the camera.</summary>
    public static bool ScreenShake
    {
        get => PlayerPrefs.GetInt(ScreenShakeKey, 1) == 1;
        set => PlayerPrefs.SetInt(ScreenShakeKey, value ? 1 : 0);
    }

    public static bool Fullscreen
    {
        get => PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        set { PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0); Screen.fullScreen = value; }
    }

    public static int Quality
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, QualitySettings.GetQualityLevel()), 0, QualitySettings.names.Length - 1);
        set
        {
            int level = Mathf.Clamp(value, 0, QualitySettings.names.Length - 1);
            PlayerPrefs.SetInt(QualityKey, level);
            QualitySettings.SetQualityLevel(level, true);
        }
    }

    public static void Save()
    {
        PlayerPrefs.Save();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ApplySaved()
    {
        AudioListener.volume = MasterVolume;
        UIAudio.SetMusicVolume(MusicVolume);
        UIAudio.SfxVolume = EffectsVolume;
        UIAudio.SetMusicMuted(!MusicOn);
        if (PlayerPrefs.HasKey(FullscreenKey))
        {
            Screen.fullScreen = Fullscreen;
        }
        if (PlayerPrefs.HasKey(QualityKey))
        {
            QualitySettings.SetQualityLevel(Quality, true);
        }
    }
}
