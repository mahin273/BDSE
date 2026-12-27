using System;
using BDSE.Route;
using BDSE.Vehicle;
using UnityEngine;

namespace BDSE.Traffic
{
    /// <summary>
    /// Detects speeding warnings and red-light violations with grace tolerances and cooldowns.
    /// Calls TripScoreTracker.RecordSpeedingWarning / RecordRedLight. Zero allocations in Update.
    /// </summary>
    public sealed class TrafficViolationDetector : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private BusController busController;
        [SerializeField] private TripScoreTracker scoreTracker;

        [Header("Speed Limit")]
        [SerializeField, Min(10f)] private float defaultSpeedLimitKmh = 50f;
        [SerializeField, Min(0f)] private float speedGraceKmh = 5f;
        [SerializeField, Min(1f)] private float speedingWarningCooldown = 6f;

        [Header("Red Light")]
        [SerializeField, Min(1f)] private float redLightCooldown = 4f;

        private float _currentSpeedLimitKmh;
        private float _speedingTimer;
        private float _redLightTimer;
        private int _speedingWarnings;
        private int _redLightViolations;

        public float CurrentSpeedLimitKmh => _currentSpeedLimitKmh;
        public int SpeedingWarnings => _speedingWarnings;
        public int RedLightViolations => _redLightViolations;
        public bool IsSpeeding => busController != null && busController.SpeedKmh > (_currentSpeedLimitKmh + speedGraceKmh);

        public event Action<float> OnSpeedLimitChanged;
        public event Action<float> OnSpeedingWarning;
        public event Action OnRedLightViolation;

        private void Awake()
        {
            _currentSpeedLimitKmh = defaultSpeedLimitKmh;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_speedingTimer > 0f) _speedingTimer -= dt;
            if (_redLightTimer > 0f) _redLightTimer -= dt;

            if (IsSpeeding && _speedingTimer <= 0f)
            {
                TriggerSpeedingWarning();
            }
        }

        public void SetSpeedLimit(float limitKmh)
        {
            float clamped = Mathf.Max(10f, limitKmh);
            if (Mathf.Approximately(clamped, _currentSpeedLimitKmh))
            {
                return;
            }

            _currentSpeedLimitKmh = clamped;
            OnSpeedLimitChanged?.Invoke(_currentSpeedLimitKmh);
        }

        public void ResetToDefaultSpeedLimit()
        {
            SetSpeedLimit(defaultSpeedLimitKmh);
        }

        public void TriggerSpeedingWarning()
        {
            _speedingTimer = speedingWarningCooldown;
            _speedingWarnings++;
            if (scoreTracker != null)
            {
                scoreTracker.RecordSpeedingWarning();
            }

            float speed = busController != null ? busController.SpeedKmh : 0f;
            OnSpeedingWarning?.Invoke(speed);
        }

        public void ReportRedLightCrossing()
        {
            if (_redLightTimer > 0f)
            {
                return;
            }

            _redLightTimer = redLightCooldown;
            _redLightViolations++;
            if (scoreTracker != null)
            {
                scoreTracker.RecordRedLight();
            }

            OnRedLightViolation?.Invoke();
        }

        public void ResetStats()
        {
            _currentSpeedLimitKmh = defaultSpeedLimitKmh;
            _speedingTimer = 0f;
            _redLightTimer = 0f;
            _speedingWarnings = 0;
            _redLightViolations = 0;
        }
    }
}
