using System;
using UnityEngine;

/// <summary>
/// Plays looping background music (BGM) and one-shot sound effects (SFX),
/// automatically staying synced with SaveManager.Data.settings (volume sliders & mute toggles).
///
/// Attach this script to AppManager (or a dedicated AudioManager GameObject) in MainScene.
/// AudioSources are auto-created if you leave the AudioSource slots empty in the Inspector.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Clips")]
    [Tooltip("Looping background music clip (MP3, WAV, or OGG).")]
    [SerializeField] private AudioClip defaultBgmClip;

    [Tooltip("Optional UI click sound you can trigger on button taps.")]
    [SerializeField] private AudioClip uiClickClip;

    [Header("Audio Sources (Optional — Auto-Created If Empty)")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource sfxSource;

    /// <summary>
    /// Clears the static singleton cleanly between Play Mode runs if Domain Reload is disabled.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticInstance()
    {
        Instance = null;
    }

    private void Awake()
    {
        // Guard against duplicate AudioManagers if a test scene also includes one.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        EnsureAudioSources();
    }

    private void OnEnable()
    {
        // Listen for slider changes, mute toggles, and Reset Save from anywhere in the app.
        SaveManager.OnDataChanged += ApplySavedSettings;
    }

    private void Start()
    {
        // Apply saved volumes/mutes first, then start the looping background track.
        ApplySavedSettings();

        if (defaultBgmClip != null)
        {
            PlayBgm(defaultBgmClip);
        }
    }

    private void OnDisable()
    {
        SaveManager.OnDataChanged -= ApplySavedSettings;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    /// <summary>
    /// Reads the latest SFX/BGM volumes and mute flags from SaveManager and updates both sources.
    /// </summary>
    public void ApplySavedSettings()
    {
        try
        {
            EnsureAudioSources();

            GameSettingsData settings = SaveManager.Data?.settings;
            if (settings == null)
            {
                return;
            }

            if (bgmSource != null)
            {
                bgmSource.volume = Mathf.Clamp01(settings.bgmVolume);
                bgmSource.mute = settings.bgmMuted;

                // Ensure BGM resumes playing if a clip is loaded and the user just unmuted it.
                if (!settings.bgmMuted && bgmSource.clip != null && !bgmSource.isPlaying)
                {
                    bgmSource.Play();
                }
            }

            if (sfxSource != null)
            {
                sfxSource.volume = Mathf.Clamp01(settings.sfxVolume);
                sfxSource.mute = settings.sfxMuted;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[AudioManager] Failed to apply saved audio settings: {ex.Message}");
        }
    }

    /// <summary>
    /// Starts or swaps the looping background music track.
    /// Does nothing if the same clip is already playing.
    /// </summary>
    public void PlayBgm(AudioClip clip)
    {
        try
        {
            if (clip == null)
            {
                return;
            }

            EnsureAudioSources();

            if (bgmSource.clip == clip && bgmSource.isPlaying)
            {
                return;
            }

            bgmSource.clip = clip;
            bgmSource.loop = true;
            bgmSource.Play();

            // Re-apply saved mute/volume immediately so starting a clip never ignores mute.
            ApplySavedSettings();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[AudioManager] Failed to play BGM clip '{clip?.name}': {ex.Message}");
        }
    }

    /// <summary>
    /// Plays any one-shot sound effect respecting the current SFX volume & mute state.
    /// Teammates can call: AudioManager.PlaySfx(myClip);
    /// </summary>
    public static void PlaySfx(AudioClip clip, float volumeScale = 1f)
    {
        if (Instance == null || clip == null)
        {
            return;
        }

        Instance.PlaySfxInternal(clip, volumeScale);
    }

    /// <summary>
    /// Plays the assigned UI click sound. Can also be wired directly to a Button's On Click ().
    /// </summary>
    public void PlayClick()
    {
        if (uiClickClip != null)
        {
            PlaySfxInternal(uiClickClip, 1f);
        }
    }

    private void PlaySfxInternal(AudioClip clip, float volumeScale)
    {
        try
        {
            EnsureAudioSources();

            GameSettingsData settings = SaveManager.Data?.settings;
            if (settings != null && (settings.sfxMuted || settings.sfxVolume <= 0f))
            {
                return;
            }

            sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }
        catch (Exception ex)
        {
            Debug.LogError($"[AudioManager] Failed to play SFX clip '{clip?.name}': {ex.Message}");
        }
    }

    /// <summary>
    /// Guarantees two dedicated AudioSources exist (one for looping BGM, one for SFX).
    /// </summary>
    private void EnsureAudioSources()
    {
        if (bgmSource == null)
        {
            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.playOnAwake = false;
            bgmSource.loop = true;
            bgmSource.spatialBlend = 0f; // Pure 2D UI/music audio
        }

        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f; // Pure 2D sound effects
        }
    }
}