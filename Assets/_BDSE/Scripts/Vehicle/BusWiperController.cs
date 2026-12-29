using BDSE.Streaming;
using UnityEngine;

namespace BDSE.Vehicle
{
    /// <summary>
    /// Animates windshield wiper blade pivot(s), automatically activating in Rain or Snow.
    /// Zero allocations in Update.
    /// </summary>
    public sealed class BusWiperController : MonoBehaviour
    {
        [SerializeField] private WeatherDayNightController weatherController;
        [SerializeField] private Transform leftWiperPivot;
        [SerializeField] private Transform rightWiperPivot;
        [SerializeField] private Vector3 sweepAxis = Vector3.forward;
        [SerializeField, Range(30f, 110f)] private float sweepAngleDeg = 78f;
        [SerializeField, Range(0.5f, 4f)] private float sweepsPerSecond = 1.4f;

        private Quaternion _leftRest;
        private Quaternion _rightRest;
        private float _phase;
        private bool _manualOn;

        public bool IsActive => _manualOn || IsWetWeather();

        private void Awake()
        {
            if (leftWiperPivot != null) _leftRest = leftWiperPivot.localRotation;
            if (rightWiperPivot != null) _rightRest = rightWiperPivot.localRotation;
        }

        private void Update()
        {
            bool active = IsActive;
            if (active)
            {
                _phase += Time.deltaTime * sweepsPerSecond * Mathf.PI * 2f;
                float t = (Mathf.Sin(_phase) * 0.5f) + 0.5f;
                ApplyAngle(t * sweepAngleDeg);
            }
            else if (_phase != 0f)
            {
                _phase = 0f;
                ApplyAngle(0f);
            }
        }

        public void ToggleManual()
        {
            _manualOn = !_manualOn;
        }

        private bool IsWetWeather()
        {
            if (weatherController == null) return false;
            return weatherController.CurrentWeather == WeatherState.Rain || weatherController.CurrentWeather == WeatherState.Snow;
        }

        private void ApplyAngle(float angle)
        {
            if (leftWiperPivot != null) leftWiperPivot.localRotation = _leftRest * Quaternion.AngleAxis(angle, sweepAxis);
            if (rightWiperPivot != null) rightWiperPivot.localRotation = _rightRest * Quaternion.AngleAxis(-angle, sweepAxis);
        }
    }
}
