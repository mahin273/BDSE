using BDSE.Vehicle;
using UnityEngine;

namespace BDSE.Streaming
{
    /// <summary>
    /// Bridges WeatherDayNightController to BusController road grip and rain/snow ParticleSystems.
    /// Zero allocations in Update.
    /// </summary>
    public sealed class WeatherEffectsBridge : MonoBehaviour
    {
        [SerializeField] private WeatherDayNightController weatherController;
        [SerializeField] private BusController busController;
        [SerializeField] private Transform followTarget;
        [SerializeField] private ParticleSystem rainParticles;
        [SerializeField] private ParticleSystem snowParticles;
        [SerializeField] private Vector3 emitterOffset = new Vector3(0f, 16f, 12f);

        private void OnEnable()
        {
            if (weatherController != null)
            {
                weatherController.OnWeatherChanged += ApplyWeather;
                ApplyWeather(weatherController.CurrentWeather);
            }
        }

        private void OnDisable()
        {
            if (weatherController != null)
            {
                weatherController.OnWeatherChanged -= ApplyWeather;
            }
        }

        private void LateUpdate()
        {
            if (followTarget == null)
            {
                return;
            }

            Vector3 targetPos = followTarget.position + emitterOffset;
            if (rainParticles != null && rainParticles.gameObject.activeSelf)
            {
                rainParticles.transform.position = targetPos;
            }

            if (snowParticles != null && snowParticles.gameObject.activeSelf)
            {
                snowParticles.transform.position = targetPos;
            }
        }

        private void ApplyWeather(WeatherState state)
        {
            if (busController != null)
            {
                busController.SetGripMultiplier(WeatherDayNightController.GetGripMultiplier(state));
            }

            SetParticles(rainParticles, state == WeatherState.Rain);
            SetParticles(snowParticles, state == WeatherState.Snow);
        }

        private static void SetParticles(ParticleSystem ps, bool active)
        {
            if (ps == null)
            {
                return;
            }

            ps.gameObject.SetActive(active);
            if (active)
            {
                if (!ps.isPlaying) ps.Play();
            }
            else
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }
}
