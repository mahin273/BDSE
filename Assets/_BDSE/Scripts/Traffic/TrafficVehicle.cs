using BDSE.Route;
using UnityEngine;

namespace BDSE.Traffic
{
    /// <summary>
    /// Pooled AI traffic vehicle following a SplineLanePath.
    /// Keeps safe following distance and obeys red/yellow traffic lights with zero allocations in Update.
    /// </summary>
    public sealed class TrafficVehicle : MonoBehaviour
    {
        [Header("Motion")]
        [SerializeField, Min(1f)] private float cruiseSpeedMps = 13.8f; // ~50 km/h
        [SerializeField, Min(0.5f)] private float accelMps2 = 3.0f;
        [SerializeField, Min(1f)] private float brakeDecelMps2 = 6.5f;

        [Header("Spacing & Lights")]
        [SerializeField, Min(2f)] private float safeDistanceMeters = 12f;
        [SerializeField] private LayerMask obstacleLayers = ~0;

        private SplineLanePath _lane;
        private float _distanceAlongLane;
        private float _currentSpeed;
        private TrafficLightController _nextLight;
        private float _nextLightStopDistance = -1f;
        private bool _active;

        public bool IsActive => _active;
        public SplineLanePath Lane => _lane;
        public float DistanceAlongLane => _distanceAlongLane;
        public float CurrentSpeedMps => _currentSpeed;

        public void ActivateOnLane(SplineLanePath lane, float startDistance, float targetCruiseSpeedMps)
        {
            _lane = lane;
            _distanceAlongLane = startDistance;
            cruiseSpeedMps = Mathf.Max(1f, targetCruiseSpeedMps);
            _currentSpeed = cruiseSpeedMps * 0.5f;
            _nextLight = null;
            _nextLightStopDistance = -1f;
            _active = true;
            gameObject.SetActive(true);
            SnapToLane();
        }

        public void SetUpcomingLight(TrafficLightController light, float stopDistanceOnLane)
        {
            _nextLight = light;
            _nextLightStopDistance = stopDistanceOnLane;
        }

        public void DeactivateToPool()
        {
            _active = false;
            _lane = null;
            _nextLight = null;
            _nextLightStopDistance = -1f;
            _currentSpeed = 0f;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!_active || _lane == null)
            {
                return;
            }

            float targetSpeed = cruiseSpeedMps;

            if (ShouldYieldForLight() || HasObstacleAhead())
            {
                targetSpeed = 0f;
            }

            float rate = targetSpeed < _currentSpeed ? brakeDecelMps2 : accelMps2;
            _currentSpeed = Mathf.MoveTowards(_currentSpeed, targetSpeed, rate * Time.deltaTime);
            _distanceAlongLane += _currentSpeed * Time.deltaTime;

            if (!_lane.IsLoop && _distanceAlongLane >= _lane.TotalLengthMeters)
            {
                _distanceAlongLane = _lane.TotalLengthMeters;
                _currentSpeed = 0f;
            }

            SnapToLane();
        }

        private bool ShouldYieldForLight()
        {
            if (_nextLight == null || !_nextLight.ShouldStop || _nextLightStopDistance < 0f)
            {
                return false;
            }

            float distToLine = _nextLightStopDistance - _distanceAlongLane;
            return distToLine >= 0f && distToLine <= safeDistanceMeters;
        }

        private bool HasObstacleAhead()
        {
            Vector3 origin = transform.position + Vector3.up * 0.9f + transform.forward * 2.2f;
            return Physics.Raycast(origin, transform.forward, safeDistanceMeters, obstacleLayers, QueryTriggerInteraction.Ignore);
        }

        private void SnapToLane()
        {
            if (_lane.EvaluateAtDistance(_distanceAlongLane, out Vector3 pos, out Vector3 fwd, out Vector3 up))
            {
                transform.SetPositionAndRotation(pos, Quaternion.LookRotation(fwd, up));
            }
        }
    }
}
