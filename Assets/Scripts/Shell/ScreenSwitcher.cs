using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Loads the shared save once on app startup and switches between the four
/// main screen prefabs inside ContentArea when BottomNavBar tabs are tapped.
/// Attach this script to the AppManager GameObject in MainScene.
/// </summary>
public class ScreenSwitcher : MonoBehaviour
{
    [Header("Screens (drag from Hierarchy under ContentArea)")]
    [SerializeField] private GameObject campaignView;
    [SerializeField] private GameObject dungeonView;
    [SerializeField] private GameObject partyView;
    [SerializeField] private GameObject settingsView;

    [Header("Bottom Nav Button Backgrounds")]
    [SerializeField] private Image campaignTabBg;
    [SerializeField] private Image dungeonTabBg;
    [SerializeField] private Image partyTabBg;
    [SerializeField] private Image settingsTabBg;

    [Header("Tab Highlight Colors")]
    [SerializeField] private Color activeColor = new Color(0.55f, 0.35f, 0.14f, 1f);
    [SerializeField] private Color inactiveColor = new Color(0.20f, 0.14f, 0.10f, 1f);

    private void Awake()
    {
        // Load player save once before any screen reads SaveManager.Data in Start().
        SaveManager.Load();
    }

    private void Start()
    {
        // Default landing screen when launching the app.
        ShowCampaign();
    }

    // Wire these four public methods to each BottomNavBar button's On Click () list.
    public void ShowCampaign() => SwitchTo(campaignView, campaignTabBg, "Campaign");
    public void ShowDungeon() => SwitchTo(dungeonView, dungeonTabBg, "Dungeon");
    public void ShowParty() => SwitchTo(partyView, partyTabBg, "Party");
    public void ShowSettings() => SwitchTo(settingsView, settingsTabBg, "Settings");

    /// <summary>
    /// Shows the chosen screen, hides the other three, and highlights the matching tab button.
    /// Tip: If you later want Campaign auto-battles to keep ticking while players browse
    /// other tabs, keep campaignView active and toggle a CanvasGroup instead of SetActive.
    /// </summary>
    private void SwitchTo(GameObject activeScreen, Image activeTab, string screenName)
    {
        AudioManager.Instance?.PlayClick();
        try
        {
            SetScreenActive(campaignView, activeScreen == campaignView, "CampaignView");
            SetScreenActive(dungeonView, activeScreen == dungeonView, "DungeonView");
            SetScreenActive(partyView, activeScreen == partyView, "PartyView");
            SetScreenActive(settingsView, activeScreen == settingsView, "SettingsView");

            SetTabColor(campaignTabBg, activeTab == campaignTabBg);
            SetTabColor(dungeonTabBg, activeTab == dungeonTabBg);
            SetTabColor(partyTabBg, activeTab == partyTabBg);
            SetTabColor(settingsTabBg, activeTab == settingsTabBg);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[ScreenSwitcher] Error switching to {screenName}: {ex.Message}");
        }
    }

    /// <summary>
    /// Null-safe helper to toggle a screen GameObject and warn clearly if an Inspector slot is missing.
    /// </summary>
    private void SetScreenActive(GameObject target, bool isActive, string slotLabel)
    {
        if (target == null)
        {
            Debug.LogWarning($"[ScreenSwitcher] '{slotLabel}' is not assigned in the Inspector on {name}.");
            return;
        }

        target.SetActive(isActive);
    }

    /// <summary>
    /// Null-safe helper to tint a bottom navigation button background.
    /// </summary>
    private void SetTabColor(Image tabImage, bool isSelected)
    {
        if (tabImage != null)
        {
            tabImage.color = isSelected ? activeColor : inactiveColor;
        }
    }
}