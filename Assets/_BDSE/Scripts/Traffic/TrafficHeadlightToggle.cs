using BDSE.Streaming;
using UnityEngine;

namespace BDSE.Traffic
{
    /// <summary>
    /// Toggles AI traffic vehicle headlight meshes/lights at night or in heavy fog/rain.
    /// Zero allocations in Update.
    /// </summary>
    public sealed class TrafficHeadlightToggle : MonoBehaviour
    {
        [SerializeField] private WeatherDayNightController weatherController;
        [SerializeField] private GameObject headlightGroup;

        private bool _lastState;

        private void Update()
        {
            if (headlightGroup == null || weatherController == null)
            {
                return;
            }

            bool shouldBeOn = weatherController.IsNight || weatherController.CurrentWeather != WeatherState.Clear;
            if (shouldBeOn != _lastState)
            {
                _lastState = shouldBeOn;
                headlightGroup.SetActive(shouldBeOn);
            }
        }
    }
}
