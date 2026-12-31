using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsViewController : MonoBehaviour
{
    [Header("Sound Effects (SFX) — Required")]
    [SerializeField] private Button sfxMuteButton;
    [SerializeField] private TMP_Text sfxMuteLabel;
    [SerializeField] private Slider sfxVolumeSlider;
    [SerializeField] private TMP_Text sfxVolumeValueText;

    [Header("Background Music (BGM) — Optional")]
    [SerializeField] private Button bgmMuteButton;
    [SerializeField] private TMP_Text bgmMuteLabel;
    [SerializeField] private Slider bgmVolumeSlider;
    [SerializeField] private TMP_Text bgmVolumeValueText;

    [Header("Text Size Controls")]
    [SerializeField] private Button textSmallButton;
    [SerializeField] private Button textMediumButton;
    [SerializeField] private Button textLargeButton;
    [SerializeField] private TMP_Text textSizePreviewLabel;

    [Header("Text Size Multipliers")]
    [SerializeField] private float smallScale = 0.85f;
    [SerializeField] private float mediumScale = 1.0f;
    [SerializeField] private float largeScale = 1.2f;

    [Header("Reset Save & Confirmation Panel")]
    [SerializeField] private Button resetSaveButton;
    [SerializeField] private GameObject resetConfirmPanel;
    [SerializeField] private Button confirmResetButton;
    [SerializeField] private Button cancelResetButton;
    [SerializeField] private TMP_Text statusText;

    [Header("Button State Colors")]
    [SerializeField] private Color activeColor = new Color(0.72f, 0.51f, 0.16f, 1f);
    [SerializeField] private Color inactiveColor = new Color(0.24f, 0.19f, 0.16f, 1f);
    [SerializeField] private Color mutedColor = new Color(0.55f, 0.16f, 0.16f, 1f);

    // Prevents slider value updates inside Refresh() from triggering Save() in a loop.
    private bool _isRefreshing;

    // Caches every TMP_Text's original Inspector font size (by InstanceID) so scaling never compounds.
    private struct BaseFontMetrics
    {
        public float size;
        public float min;
        public float max;
    }

    private static readonly Dictionary<EntityId, BaseFontMetrics> _baseFontCache = new Dictionary<EntityId, BaseFontMetrics>();

    // Countdown timer for briefly displaying inline status feedback (e.g., "Save reset!").
    private float _statusTimer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticCache()
    {
        _baseFontCache.Clear();
    }

    /// <summary>
    /// Applies the saved text size to all UI labels right when MainScene loads,
    /// even while SettingsView starts hidden.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ApplySavedScaleOnStartup()
    {
        string savedSize = SaveManager.Data?.settings?.textSize;
        ApplyScaleToAllCanvases(GetTextScale(savedSize));
    }

    private void Awake()
    {
        // Always start with the confirmation popup hidden so it never blocks Settings on launch.
        if (resetConfirmPanel != null)
        {
            resetConfirmPanel.SetActive(false);
        }
    }

    private void OnEnable()
    {
        // Stay synced if another UI control (like TopHud's Btn_Mute) updates SaveManager.
        SaveManager.OnDataChanged += Refresh;

        // Wire UI controls in code so teammates never miss an Inspector On Click () entry.
        RegisterUiListeners();

        // Ensure popups and temporary messages start clean whenever the tab opens.
        if (resetConfirmPanel != null)
        {
            resetConfirmPanel.SetActive(false);
        }

        ClearStatus();
        Refresh();
    }

    private void OnDisable()
    {
        SaveManager.OnDataChanged -= Refresh;
        UnregisterUiListeners();
        ClearStatus();
    }

    private void Update()
    {
        // Auto-clear inline status text using unscaled time so it still clears if paused.
        if (_statusTimer > 0f)
        {
            _statusTimer -= Time.unscaledDeltaTime;
            if (_statusTimer <= 0f)
            {
                ClearStatus();
            }
        }
    }

    /// <summary>
    /// Shared helper other screens (such as Dungeon quizzes) can call to scale text
    /// according to the player's chosen setting in SaveManager.
    /// </summary>
    public static float GetTextScale(string sizeKey)
    {
        switch (sizeKey)
        {
            case "sm": return 0.85f;
            case "lg": return 1.2f;
            default: return 1.0f;
        }
    }

    /// <summary>
    /// Convenience helper for future AudioSource playback: returns 0 if muted, else volume [0..1].
    /// </summary>
    public static float GetEffectiveSfxVolume()
    {
        GameSettingsData settings = SaveManager.Data?.settings;
        if (settings == null || settings.sfxMuted)
        {
            return 0f;
        }

        return Mathf.Clamp01(settings.sfxVolume);
    }

    /// <summary>
    /// Convenience helper for future BGM AudioSource playback: returns 0 if muted, else volume [0..1].
    /// </summary>
    public static float GetEffectiveBgmVolume()
    {
        GameSettingsData settings = SaveManager.Data?.settings;
        if (settings == null || settings.bgmMuted)
        {
            return 0f;
        }

        return Mathf.Clamp01(settings.bgmVolume);
    }

    /// <summary>
    /// Pulls the latest settings from SaveManager.Data and updates all UI controls safely.
    /// </summary>
    public void Refresh()
    {
        try
        {
            GameSaveData data = SaveManager.Data;
            if (data == null || data.settings == null)
            {
                return;
            }

            _isRefreshing = true;
            GameSettingsData settings = data.settings;

            // Update SFX slider, percentage text, and mute button.
            ApplyAudioRow(
                sfxVolumeSlider,
                sfxVolumeValueText,
                sfxMuteButton,
                sfxMuteLabel,
                settings.sfxVolume,
                settings.sfxMuted
            );

            // Update optional BGM slider, percentage text, and mute button.
            ApplyAudioRow(
                bgmVolumeSlider,
                bgmVolumeValueText,
                bgmMuteButton,
                bgmMuteLabel,
                settings.bgmVolume,
                settings.bgmMuted
            );

            // Update Text Size button highlights and scale all UI text in the Canvas.
            string sizeKey = string.IsNullOrEmpty(settings.textSize) ? "md" : settings.textSize;
            SetButtonColor(textSmallButton, sizeKey == "sm" ? activeColor : inactiveColor);
            SetButtonColor(textMediumButton, sizeKey == "md" ? activeColor : inactiveColor);
            SetButtonColor(textLargeButton, sizeKey == "lg" ? activeColor : inactiveColor);

            ApplyTextScaleToAll(sizeKey);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SettingsViewController] Failed to refresh Settings UI: {ex.Message}");
        }
        finally
        {
            _isRefreshing = false;
        }
    }

    // ---------- Event Registration ----------

    /// <summary>
    /// Subscribes to assigned UI controls. Removes first so listeners can never stack twice.
    /// </summary>
    private void RegisterUiListeners()
    {
        UnregisterUiListeners();

        if (sfxMuteButton != null) sfxMuteButton.onClick.AddListener(OnToggleSfxMute);
        if (sfxVolumeSlider != null) sfxVolumeSlider.onValueChanged.AddListener(OnSfxVolumeChanged);

        if (bgmMuteButton != null) bgmMuteButton.onClick.AddListener(OnToggleBgmMute);
        if (bgmVolumeSlider != null) bgmVolumeSlider.onValueChanged.AddListener(OnBgmVolumeChanged);

        if (textSmallButton != null) textSmallButton.onClick.AddListener(OnSelectSmallText);
        if (textMediumButton != null) textMediumButton.onClick.AddListener(OnSelectMediumText);
        if (textLargeButton != null) textLargeButton.onClick.AddListener(OnSelectLargeText);

        if (resetSaveButton != null) resetSaveButton.onClick.AddListener(OnResetButtonClicked);
        if (confirmResetButton != null) confirmResetButton.onClick.AddListener(OnConfirmResetClicked);
        if (cancelResetButton != null) cancelResetButton.onClick.AddListener(OnCancelResetClicked);
    }

    private void UnregisterUiListeners()
    {
        if (sfxMuteButton != null) sfxMuteButton.onClick.RemoveListener(OnToggleSfxMute);
        if (sfxVolumeSlider != null) sfxVolumeSlider.onValueChanged.RemoveListener(OnSfxVolumeChanged);

        if (bgmMuteButton != null) bgmMuteButton.onClick.RemoveListener(OnToggleBgmMute);
        if (bgmVolumeSlider != null) bgmVolumeSlider.onValueChanged.RemoveListener(OnBgmVolumeChanged);

        if (textSmallButton != null) textSmallButton.onClick.RemoveListener(OnSelectSmallText);
        if (textMediumButton != null) textMediumButton.onClick.RemoveListener(OnSelectMediumText);
        if (textLargeButton != null) textLargeButton.onClick.RemoveListener(OnSelectLargeText);

        if (resetSaveButton != null) resetSaveButton.onClick.RemoveListener(OnResetButtonClicked);
        if (confirmResetButton != null) confirmResetButton.onClick.RemoveListener(OnConfirmResetClicked);
        if (cancelResetButton != null) cancelResetButton.onClick.RemoveListener(OnCancelResetClicked);
    }

    // ---------- Audio Handlers ----------

    private void OnToggleSfxMute()
    {
        AudioManager.Instance?.PlayClick();
        try
        {
            GameSettingsData settings = SaveManager.Data.settings;
            settings.sfxMuted = !settings.sfxMuted;
            SaveManager.Save(); // Fires OnDataChanged -> syncs Settings & TopHud automatically.
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SettingsViewController] Error toggling SFX mute: {ex.Message}");
        }
    }

    private void OnSfxVolumeChanged(float newValue)
    {
        if (_isRefreshing) return;

        try
        {
            float clamped = Mathf.Clamp01(newValue);
            SaveManager.Data.settings.sfxVolume = clamped;
            UpdatePercentageLabel(sfxVolumeValueText, clamped);
            SaveManager.Save();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SettingsViewController] Error updating SFX volume: {ex.Message}");
        }
    }

    private void OnToggleBgmMute()
    {
        AudioManager.Instance?.PlayClick();
        try
        {
            GameSettingsData settings = SaveManager.Data.settings;
            settings.bgmMuted = !settings.bgmMuted;
            SaveManager.Save();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SettingsViewController] Error toggling BGM mute: {ex.Message}");
        }
    }

    private void OnBgmVolumeChanged(float newValue)
    {
        if (_isRefreshing) return;

        try
        {
            float clamped = Mathf.Clamp01(newValue);
            SaveManager.Data.settings.bgmVolume = clamped;
            UpdatePercentageLabel(bgmVolumeValueText, clamped);
            SaveManager.Save();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SettingsViewController] Error updating BGM volume: {ex.Message}");
        }
    }

    // ---------- Text Size Handlers ----------

    private void OnSelectSmallText()
    {
        SetTextSize("sm"); 
        AudioManager.Instance?.PlayClick();
    }
    private void OnSelectMediumText()
    {
        SetTextSize("md");
        AudioManager.Instance?.PlayClick();
    }
    private void OnSelectLargeText()
    {
        SetTextSize("lg");
        AudioManager.Instance?.PlayClick();
    }

    private void SetTextSize(string sizeKey)
    {
        try
        {
            SaveManager.Data.settings.textSize = sizeKey;
            SaveManager.Save();
            ShowStatus($"Text size set to {sizeKey.ToUpper()}.");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SettingsViewController] Error updating text size: {ex.Message}");
        }
    }

    // ---------- Reset Save Handlers ----------

    private void OnResetButtonClicked()
    {
        AudioManager.Instance?.PlayClick();

        if (resetConfirmPanel == null)
        {
            Debug.LogWarning($"[SettingsViewController] 'resetConfirmPanel' is not assigned on {name}. Assign a confirmation panel before allowing resets.");
            ShowStatus("Confirmation panel not linked!");
            return;
        }

        resetConfirmPanel.SetActive(true);
    }

    private void OnCancelResetClicked()
    {
        AudioManager.Instance?.PlayClick();

        if (resetConfirmPanel != null)
        {
            resetConfirmPanel.SetActive(false);
        }
    }

    private void OnConfirmResetClicked()
    {
        AudioManager.Instance?.PlayClick();

        try
        {
            if (resetConfirmPanel != null)
            {
                resetConfirmPanel.SetActive(false);
            }

            // Deletes save_data.json, restores defaults, and refreshes TopHud + Settings.
            SaveManager.ResetSave();
            ShowStatus("Save reset to starter defaults!");
            Debug.Log($"[SettingsViewController] Save data reset.");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SettingsViewController] Failed to reset save: {ex.Message}");
            ShowStatus("Could not reset save—check Console.");
        }
    }

    // ---------- Visual Helpers ----------

    private void ApplyAudioRow(
        Slider slider,
        TMP_Text valueLabel,
        Button muteButton,
        TMP_Text muteLabel,
        float volume,
        bool isMuted)
    {
        float clamped = Mathf.Clamp01(volume);

        if (slider != null)
        {
            // Keep slider range normalized [0..1] to match GameSettingsData.
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.SetValueWithoutNotify(clamped);
        }

        UpdatePercentageLabel(valueLabel, clamped);

        if (muteLabel != null)
        {
            muteLabel.text = isMuted ? "MUTED" : "ON";
        }

        SetButtonColor(muteButton, isMuted ? mutedColor : activeColor);
    }

    private void UpdatePercentageLabel(TMP_Text label, float normalizedVolume)
    {
        if (label != null)
        {
            label.text = $"{Mathf.RoundToInt(normalizedVolume * 100f)}%";
        }
    }

    private void SetButtonColor(Button button, Color targetColor)
    {
        if (button == null || button.image == null)
        {
            return;
        }

        button.image.color = targetColor;
    }

    private void ApplyTextScaleToAll(string sizeKey)
    {
        float multiplier = sizeKey == "sm" ? smallScale : (sizeKey == "lg" ? largeScale : mediumScale);
        Canvas rootCanvas = GetComponentInParent<Canvas>()?.rootCanvas;

        if (rootCanvas != null)
        {
            ApplyScaleToCanvas(rootCanvas, multiplier);
        }
        else
        {
            ApplyScaleToAllCanvases(multiplier);
        }
    }

    private static void ApplyScaleToAllCanvases(float multiplier)
    {
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < canvases.Length; i++)
        {
            if (canvases[i] != null && canvases[i].isRootCanvas)
            {
                ApplyScaleToCanvas(canvases[i], multiplier);
            }
        }
    }

    private static void ApplyScaleToCanvas(Canvas rootCanvas, float multiplier)
    {
        // Include inactive children so hidden tabs (Campaign, Dungeon, Party) scale too.
        TMP_Text[] labels = rootCanvas.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < labels.Length; i++)
        {
            TMP_Text label = labels[i];
            if (label == null) continue;

            EntityId id = label.GetEntityId();
            if (!_baseFontCache.TryGetValue(id, out BaseFontMetrics baseMetrics))
            {
                baseMetrics = new BaseFontMetrics
                {
                    size = label.fontSize,
                    min = label.fontSizeMin,
                    max = label.fontSizeMax
                };
                _baseFontCache[id] = baseMetrics;
            }

            if (label.enableAutoSizing)
            {
                label.fontSizeMin = baseMetrics.min * multiplier;
                label.fontSizeMax = baseMetrics.max * multiplier;
            }
            else
            {
                label.fontSize = baseMetrics.size * multiplier;
            }
        }
    }

    private void ShowStatus(string message)
    {
        if (statusText == null)
        {
            return;
        }

        statusText.text = message;
        statusText.gameObject.SetActive(true);
        _statusTimer = 2.5f;
    }

    private void ClearStatus()
    {
        _statusTimer = 0f;
        if (statusText != null)
        {
            statusText.text = string.Empty;
            statusText.gameObject.SetActive(false);
        }
    }
}