using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// COURSE CONCEPT: Audio.
///  - Two separate AudioSources: music (looping, Play) and effects (PlayOneShot, so sounds can overlap).
///  - An AudioMixer with "Music" and "SFX" groups. Sliders give 0..1; the mixer wants decibels:
///        dB = 20 * log10(value), with value never below 0.0001 (log10(0) is minus infinity).
///    Exposed parameter names: "MusicVolume" and "SFXVolume".
///  - If the mixer has not been created yet (it must be made by hand, see README), the volumes
///    are applied straight to the AudioSources instead, so the game always has sound.
/// One AudioManager is placed in every scene; the first one survives scene loads and the others delete themselves.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    public SoundLibrary library;
    public AudioMixer mixer;                  // optional: Assets/Audio/MainMixer.mixer
    public AudioSource musicSource;
    public AudioSource sfxSource;

    float musicVolume = 0.7f;
    float sfxVolume = 0.9f;
    float lastStepTime;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        SaveData save = SaveSystem.Load();
        SetMusicVolume(save.musicVolume, false);
        SetSfxVolume(save.sfxVolume, false);
    }

    void Start()
    {
        // The mixer only accepts SetFloat after it has loaded, so apply again here.
        SetMusicVolume(musicVolume, false);
        SetSfxVolume(sfxVolume, false);
    }

    // ================= Music =================

    public enum Track { Menu, Level, Boss, Story, None }

    public static void PlayMusic(Track track)
    {
        if (Instance == null || Instance.library == null) return;
        SoundLibrary lib = Instance.library;
        AudioClip clip = track switch
        {
            Track.Menu => lib.menuMusic,
            Track.Level => lib.levelMusic,
            Track.Boss => lib.bossMusic,
            Track.Story => lib.storyMusic,
            _ => null
        };
        AudioSource src = Instance.musicSource;
        if (clip == null) { src.Stop(); return; }
        if (src.clip == clip && src.isPlaying) return;   // already playing: don't restart
        src.clip = clip;
        src.loop = true;
        src.Play();
    }

    // ================= Effects =================

    public static void Play(Sfx id, float volumeScale = 1f)
    {
        if (Instance == null || Instance.library == null) return;
        SoundLibrary.Entry e = Instance.library.Find(id);
        if (e == null || e.clips == null || e.clips.Length == 0) return;
        AudioClip clip = e.clips[Random.Range(0, e.clips.Length)];
        if (clip == null) return;

        // Footsteps: never more than ~5 per second.
        if (id == Sfx.Step)
        {
            if (Time.unscaledTime - Instance.lastStepTime < 0.2f) return;
            Instance.lastStepTime = Time.unscaledTime;
        }
        Instance.sfxSource.pitch = 1f;
        Instance.sfxSource.PlayOneShot(clip, e.volume * volumeScale);
    }

    // ================= Volume (sliders call these) =================

    public static float MusicVolume => Instance != null ? Instance.musicVolume : 0.7f;
    public static float SfxVolume => Instance != null ? Instance.sfxVolume : 0.9f;

    public void SetMusicVolume(float value, bool save = true)
    {
        musicVolume = Mathf.Clamp01(value);
        if (!ApplyToMixer("MusicVolume", musicVolume) && musicSource != null) musicSource.volume = musicVolume;
        else if (musicSource != null) musicSource.volume = 1f;
        if (save) SaveSystem.SaveVolumes(musicVolume, sfxVolume);
    }

    public void SetSfxVolume(float value, bool save = true)
    {
        sfxVolume = Mathf.Clamp01(value);
        if (!ApplyToMixer("SFXVolume", sfxVolume) && sfxSource != null) sfxSource.volume = sfxVolume;
        else if (sfxSource != null) sfxSource.volume = 1f;
        if (save) SaveSystem.SaveVolumes(musicVolume, sfxVolume);
    }

    /// <summary>Slider value (0..1) to decibels: 20 * log10(value), minimum 0.0001 (= -80 dB).</summary>
    public static float ToDecibels(float value) => 20f * Mathf.Log10(Mathf.Max(value, 0.0001f));

    bool ApplyToMixer(string exposedName, float value)
    {
        if (mixer == null) return false;
        return mixer.SetFloat(exposedName, ToDecibels(value));   // false if the parameter is not exposed
    }
}
