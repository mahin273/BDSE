using BDSE.Streaming;
using BDSE.Traffic;
using BDSE.Vehicle;
using BDSE.Route;
using TMPro;
using UnityEngine;

namespace BDSE.UI
{
    /// <summary>
    /// Lightweight driving telemetry bar showing Fuel, Condition, Speed Limit, Score, Weather, and Time.
    /// Throttles TMP text updates to avoid per-frame allocations.
    /// </summary>
    public sealed class LiveDriveStatusHud : MonoBehaviour
    {
        private const float RefreshIntervalSeconds = 0.2f;

        [SerializeField] private TMP_Text statusText;
        [SerializeField] private BusConditionTracker conditionTracker;
        [SerializeField] private TrafficViolationDetector violationDetector;
        [SerializeField] private TripScoreTracker scoreTracker;
        [SerializeField] private WeatherDayNightController weatherController;
        [SerializeField] private TrafficLightController trafficLight;

        private float _timer;

        private void Start()
        {
            RefreshText();
        }

        private void Update()
        {
            _timer -= Time.unscaledDeltaTime;
            if (_timer <= 0f)
            {
                _timer = RefreshIntervalSeconds;
                RefreshText();
            }
        }

        public void OnCycleWeatherClicked()
        {
            if (weatherController == null)
            {
                return;
            }

            int next = ((int)weatherController.CurrentWeather + 1) % 4;
            weatherController.SetWeather((WeatherState)next);
            RefreshText();
        }

        public void OnToggleDayNightClicked()
        {
            if (weatherController == null)
            {
                return;
            }

            float nextHour = weatherController.IsNight ? 11.5f : 22.5f;
            weatherController.SetTimeOfDay(nextHour);
            RefreshText();
        }

        public void RefreshText()
        {
            if (statusText == null)
            {
                return;
            }

            int fuelPct = conditionTracker != null ? Mathf.RoundToInt(conditionTracker.FuelRatio * 100f) : 100;
            int condPct = conditionTracker != null ? Mathf.RoundToInt(conditionTracker.ConditionRatio * 100f) : 100;
            int limit = violationDetector != null ? Mathf.RoundToInt(violationDetector.CurrentSpeedLimitKmh) : 50;
            int score = scoreTracker != null ? scoreTracker.Score : 0;
            string weather = weatherController != null ? weatherController.CurrentWeather.ToString() : "Clear";
            string tod = (weatherController != null && weatherController.IsNight) ? "Night" : "Day";
            string lightStr = trafficLight != null ? trafficLight.State.ToString() : "-";

            statusText.text = $"Fuel: {fuelPct}%  |  Cond: {condPct}%  |  Limit: {limit}  |  Score: {score}  |  {weather} / {tod}  |  Light: {lightStr}";
        }
    }
}
