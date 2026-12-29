using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Keeps the fixed TopHud bar (Gold, Stage, and Quick Mute toggle) synced with
/// SaveManager. Whenever any teammate's screen calls SaveManager.Save(), Refresh()
/// runs automatically through the OnDataChanged event.
/// Attach this script to the AppManager GameObject in MainScene.
/// </summary>
public class TopHudController : MonoBehaviour
{
    [Header("Top HUD References")]
    [SerializeField] private TMP_Text goldText;

    private void OnEnable()
    {
        // Subscribe whenever this component becomes active to avoid duplicate listeners.
        SaveManager.OnDataChanged += Refresh;
    }

    private void Start()
    {
        // Perform the initial UI sync after ScreenSwitcher.Awake() has loaded the save.
        Refresh();
    }

    private void OnDisable()
    {
        // Always unsubscribe so destroyed objects are never called by the static event.
        SaveManager.OnDataChanged -= Refresh;
    }

    /// <summary>
    /// Reads the latest Gold, Stage, and mute flags from SaveManager.Data and updates the HUD.
    /// </summary>
    public void Refresh()
    {
        try
        {
            GameSaveData data = SaveManager.Data;
            if (data == null)
            {
                return;
            }

            if (goldText != null)
            {
                goldText.text = data.gold.ToString();
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[TopHudController] Failed to refresh Top HUD: {ex.Message}");
        }
    }

}