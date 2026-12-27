using System;
using UnityEngine;

namespace BDSE.Vehicle
{
    /// <summary>
    /// Tracks active bus fuel level, mechanical condition, distance driven, and collision damage.
    /// Zero allocations in FixedUpdate.
    /// </summary>
    public sealed class BusConditionTracker : MonoBehaviour
    {
        private const float MinDamageImpactSpeedMps = 1.5f;
        private const float SecondsPerHour = 3600f;

        [Header("Sources")]
        [SerializeField] private BusController busController;
        [SerializeField] private BusCollisionRelay collisionRelay;

        [Header("Consumption & Damage Tuning")]
        [SerializeField, Min(10f)] private float tankCapacityLiters = 260f;
        [SerializeField, Min(0.01f)] private float litersPerKmAtFullThrottle = 0.42f;
        [SerializeField, Min(0f)] private float idleLitersPerSecond = 0.0008f;
        [SerializeField, Range(0.005f, 0.1f)] private float damagePerMpsImpact = 0.025f;

        private float _fuelRatio = 1.0f;
        private float _conditionRatio = 1.0f;
        private float _totalDistanceKm;
        private bool _fuelDepletedFired;

        public float FuelRatio => _fuelRatio;
        public float ConditionRatio => _conditionRatio;
        public float TotalDistanceKm => _totalDistanceKm;
        public bool IsOutOfFuel => _fuelRatio <= 0.0001f;
        public bool IsDamaged => _conditionRatio < 0.999f;

        public event Action OnFuelDepleted;
        public event Action<float> OnConditionChanged;

        private void Awake()
        {
            if (busController == null) busController = GetComponent<BusController>();
            if (collisionRelay == null) collisionRelay = GetComponent<BusCollisionRelay>();
        }

        private void OnEnable()
        {
            if (collisionRelay != null)
            {
                collisionRelay.OnImpact += HandleImpact;
            }
        }

        private void OnDisable()
        {
            if (collisionRelay != null)
            {
                collisionRelay.OnImpact -= HandleImpact;
            }
        }

        private void FixedUpdate()
        {
            if (busController == null || tankCapacityLiters <= 0f)
            {
                return;
            }

            float dt = Time.fixedDeltaTime;
            float speedKmh = busController.SpeedKmh;
            float distanceKm = speedKmh * (dt / SecondsPerHour);
            _totalDistanceKm += distanceKm;

            float throttleLoad = 0.25f + 0.75f * busController.ThrottleInput;
            float litersUsed = distanceKm * litersPerKmAtFullThrottle * throttleLoad + idleLitersPerSecond * dt;
            ConsumeFuelLiters(litersUsed);
        }

        public void LoadState(float fuelRatio, float conditionRatio)
        {
            _fuelRatio = Mathf.Clamp01(fuelRatio);
            _conditionRatio = Mathf.Clamp01(conditionRatio);
            _fuelDepletedFired = IsOutOfFuel;
            OnConditionChanged?.Invoke(_conditionRatio);
        }

        public void RefuelFull()
        {
            _fuelRatio = 1.0f;
            _fuelDepletedFired = false;
        }

        public void RepairFull()
        {
            _conditionRatio = 1.0f;
            OnConditionChanged?.Invoke(_conditionRatio);
        }

        public void ConsumeFuelLiters(float liters)
        {
            if (liters <= 0f || tankCapacityLiters <= 0f)
            {
                return;
            }

            _fuelRatio = Mathf.Clamp01(_fuelRatio - liters / tankCapacityLiters);
            if (!_fuelDepletedFired && IsOutOfFuel)
            {
                _fuelDepletedFired = true;
                OnFuelDepleted?.Invoke();
            }
        }

        public void ApplyImpactDamage(float impactSpeedMps)
        {
            if (impactSpeedMps <= MinDamageImpactSpeedMps)
            {
                return;
            }

            float damage = (impactSpeedMps - MinDamageImpactSpeedMps) * damagePerMpsImpact;
            float nextCondition = Mathf.Clamp01(_conditionRatio - damage);
            if (!Mathf.Approximately(nextCondition, _conditionRatio))
            {
                _conditionRatio = nextCondition;
                OnConditionChanged?.Invoke(_conditionRatio);
            }
        }

        /// <summary>
        /// Returns a drivetrain effectiveness multiplier (1.0 when healthy, down to 0.65 at severe damage).
        /// </summary>
        public float GetHandlingMultiplier()
        {
            if (_conditionRatio >= 0.7f)
            {
                return 1.0f;
            }

            return Mathf.Lerp(0.65f, 1.0f, _conditionRatio / 0.7f);
        }

        private void HandleImpact(float relativeSpeed)
        {
            ApplyImpactDamage(relativeSpeed);
        }
    }
}
