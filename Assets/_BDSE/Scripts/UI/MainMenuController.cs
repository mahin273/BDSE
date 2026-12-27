using BDSE.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BDSE.UI
{
    /// <summary>
    /// Controls Main Menu, Route Selection, and Settings panels plus scene launch.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject routePanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject garagePanel;

        [Header("Services")]
        [SerializeField] private PlayerProfile playerProfile;
        [SerializeField] private GameSettingsService settingsService;
        [SerializeField] private RouteListView routeListView;
        [SerializeField] private GarageView garageView;

        [Header("Labels")]
        [SerializeField] private TMP_Text profileSummaryText;
        [SerializeField] private TMP_Text settingsSummaryText;

        [Header("Scenes")]
        [SerializeField] private string drivingSceneName = "TestTrack";

        public bool IsMainVisible => mainPanel != null && mainPanel.activeSelf;
        public bool IsRoutesVisible => routePanel != null && routePanel.activeSelf;
        public bool IsSettingsVisible => settingsPanel != null && settingsPanel.activeSelf;
        public bool IsGarageVisible => garagePanel != null && garagePanel.activeSelf;

        private void Start()
        {
            ShowMain();
            RefreshLabels();
        }

        public void ShowMain()
        {
            SetActivePanels(true, false, false, false);
            RefreshLabels();
        }

        public void ShowRoutes()
        {
            SetActivePanels(false, true, false, false);
            if (routeListView != null)
            {
                routeListView.Refresh();
            }

            RefreshLabels();
        }

        public void ShowSettings()
        {
            SetActivePanels(false, false, true, false);
            RefreshLabels();
        }

        public void ShowGarage()
        {
            SetActivePanels(false, false, false, true);
            if (garageView != null)
            {
                garageView.Refresh();
            }

            RefreshLabels();
        }

        public void OnCycleGraphicsClicked()
        {
            if (settingsService != null)
            {
                settingsService.CycleGraphicsPreset();
                RefreshLabels();
            }
        }

        public void OnCycleSteeringClicked()
        {
            if (settingsService != null)
            {
                settingsService.CycleSteeringMode();
                RefreshLabels();
            }
        }

        public void OnToggleUnitClicked()
        {
            if (settingsService != null)
            {
                settingsService.ToggleSpeedUnit();
                RefreshLabels();
            }
        }

        public void OnStartDrivingClicked()
        {
            if (!string.IsNullOrEmpty(drivingSceneName))
            {
                SceneManager.LoadScene(drivingSceneName);
            }
        }

        public void RefreshLabels()
        {
            if (profileSummaryText != null && playerProfile != null)
            {
                profileSummaryText.text = $"Level {playerProfile.Level}   |   Balance: {playerProfile.Money}   |   Rep: {playerProfile.Reputation}";
            }

            if (settingsSummaryText != null && settingsService != null)
            {
                settingsSummaryText.text =
                    $"Graphics: {settingsService.Preset}\n" +
                    $"Steering: {settingsService.Steering}\n" +
                    $"Units: {settingsService.Unit}\n" +
                    $"Master Volume: {Mathf.RoundToInt(settingsService.Data.masterVolume * 100f)}%";
            }
        }

        private void SetActivePanels(bool showMain, bool showRoutes, bool showSettings, bool showGarage)
        {
            if (mainPanel != null) mainPanel.SetActive(showMain);
            if (routePanel != null) routePanel.SetActive(showRoutes);
            if (settingsPanel != null) settingsPanel.SetActive(showSettings);
            if (garagePanel != null) garagePanel.SetActive(showGarage);
        }
    }
}
