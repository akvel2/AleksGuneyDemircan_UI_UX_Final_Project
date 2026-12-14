using UnityEngine;

/// <summary>
/// One persistent audio player for UI sounds and menu music.
/// It survives scene changes, so a sound started on one screen keeps playing on the next.
/// </summary>
public static class UIAudio
{
    private const int SfxVoices = 6;
    private static AudioSource[] sfxSources;
    private static int nextSfx;
    private static AudioSource musicSource;
    private static float sfxVolume = 1f;

    /// <summary>Multiplier for every sound effect (the Effects Volume setting).</summary>
    public static float SfxVolume
    {
        get => sfxVolume;
        set => sfxVolume = Mathf.Clamp01(value);
    }

    public static AudioSource Music
    {
        get { EnsureSources(); return musicSource; }
    }

    public static void PlaySfx(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (clip == null) return;
        EnsureSources();
        // Round-robin over a few voices, so changing the pitch never bends a shot that is still ringing.
        AudioSource voice = sfxSources[nextSfx];
        nextSfx = (nextSfx + 1) % sfxSources.Length;
        voice.pitch = pitch;
        voice.PlayOneShot(clip, volume * sfxVolume);
    }

    public static void PlayMusic(AudioClip clip, bool loop = false)
    {
        if (clip == null) return;
        EnsureSources();
        musicSource.clip = clip;
        musicSource.loop = loop;
        musicSource.Play();
    }

    public static void SetMusicVolume(float volume)
    {
        EnsureSources();
        musicSource.volume = Mathf.Clamp01(volume);
    }

    public static void SetMusicMuted(bool muted)
    {
        EnsureSources();
        musicSource.mute = muted;
    }

    private static void EnsureSources()
    {
        if (musicSource != null) return;

        var player = new GameObject("UIAudio");
        Object.DontDestroyOnLoad(player);
        sfxSources = new AudioSource[SfxVoices];
        for (int i = 0; i < SfxVoices; i++)
        {
            sfxSources[i] = player.AddComponent<AudioSource>();
            sfxSources[i].playOnAwake = false;
        }
        nextSfx = 0;
        musicSource = player.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
    }
}
