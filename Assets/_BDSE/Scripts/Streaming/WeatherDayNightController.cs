using System;
using UnityEngine;

namespace BDSE.Streaming
{
    /// <summary>
    /// Lightweight mobile-friendly day/night cycle and weather state controller.
    /// Modulates directional sun light, fog density, and road grip multiplier.
    /// Zero allocations in Update.
    /// </summary>
    public sealed class WeatherDayNightController : MonoBehaviour
    {
        [Header("Time of Day")]
        [SerializeField, Range(0f, 24f)] private float timeOfDayHours = 10f;
        [SerializeField, Min(0f)] private float gameHoursPerRealMinute = 0f;

        [Header("Weather")]
        [SerializeField] private WeatherState initialWeather = WeatherState.Clear;
        [SerializeField] private bool controlFog = true;

        [Header("Lighting")]
        [SerializeField] private Light sunLight;
        [SerializeField] private Color daySunColor = new Color(1.0f, 0.96f, 0.88f);
        [SerializeField] private Color duskSunColor = new Color(1.0f, 0.62f, 0.36f);
        [SerializeField, Range(0f, 2f)] private float maxSunIntensity = 1.15f;
        [SerializeField, Range(0f, 0.5f)] private float nightSunIntensity = 0.08f;

        [Header("Fog Density (500-800m budget)")]
        [SerializeField] private float clearFogDensity = 0.0012f;
        [SerializeField] private float rainFogDensity = 0.0032f;
        [SerializeField] private float fogWeatherDensity = 0.0075f;
        [SerializeField] private float snowFogDensity = 0.0045f;

        private WeatherState _weather;

        public float TimeOfDayHours => timeOfDayHours;
        public WeatherState CurrentWeather => _weather;
        public bool IsNight => timeOfDayHours < 6f || timeOfDayHours >= 20f;
        public float GripMultiplier => GetGripMultiplier(_weather);

        public event Action<WeatherState> OnWeatherChanged;

        private void Awake()
        {
            _weather = initialWeather;
            ApplyAtmosphere();
        }

        private void Update()
        {
            if (gameHoursPerRealMinute > 0f)
            {
                timeOfDayHours += (gameHoursPerRealMinute / 60f) * Time.deltaTime;
                if (timeOfDayHours >= 24f)
                {
                    timeOfDayHours -= 24f;
                }

                ApplyLighting();
            }
        }

        public void SetTimeOfDay(float hours)
        {
            timeOfDayHours = Mathf.Repeat(hours, 24f);
            ApplyLighting();
        }

        public void SetWeather(WeatherState nextWeather)
        {
            if (_weather == nextWeather)
            {
                return;
            }

            _weather = nextWeather;
            ApplyAtmosphere();
            OnWeatherChanged?.Invoke(_weather);
        }

        public static float GetGripMultiplier(WeatherState weather)
        {
            return weather switch
            {
                WeatherState.Rain => 0.72f,
                WeatherState.Fog => 0.92f,
                WeatherState.Snow => 0.55f,
                _ => 1.0f
            };
        }

        private void ApplyAtmosphere()
        {
            ApplyLighting();
            ApplyFog();
        }

        private void ApplyLighting()
        {
            if (sunLight == null)
            {
                return;
            }

            // 06:00 -> 0 deg (sunrise), 12:00 -> 90 deg (noon), 18:00 -> 180 deg (sunset)
            float sunAngle = (timeOfDayHours - 6f) * 15f;
            sunLight.transform.rotation = Quaternion.Euler(sunAngle, 170f, 0f);

            float elevation = Mathf.Sin(sunAngle * Mathf.Deg2Rad);
            float dayFactor = Mathf.Clamp01(elevation);
            float weatherDim = _weather == WeatherState.Clear ? 1f : 0.7f;

            sunLight.intensity = Mathf.Lerp(nightSunIntensity, maxSunIntensity, dayFactor) * weatherDim;
            sunLight.color = Color.Lerp(duskSunColor, daySunColor, Mathf.Clamp01(dayFactor * 1.4f));
        }

        private void ApplyFog()
        {
            if (!controlFog)
            {
                return;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = _weather switch
            {
                WeatherState.Rain => rainFogDensity,
                WeatherState.Fog => fogWeatherDensity,
                WeatherState.Snow => snowFogDensity,
                _ => clearFogDensity
            };
        }
    }
}
