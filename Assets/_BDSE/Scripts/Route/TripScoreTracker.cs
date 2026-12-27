using System;
using BDSE.Input;
using BDSE.Vehicle;
using UnityEngine;

namespace BDSE.Route
{
    /// <summary>
    /// Tracks trip elapsed time, timetable lateness, passenger comfort, and score events.
    /// Scoring values match docs/BDSE.md. Zero allocations in Update/FixedUpdate.
    /// </summary>
    public sealed class TripScoreTracker : MonoBehaviour
    {
        private const float LateGraceSeconds = 120f;
        private const float HarshBrakeDecelMps2 = 6.0f;
        private const float SharpTurnLatAccelMps2 = 4.5f;
        private const float ComfortEventCooldown = 1.5f;

        [Header("References")]
        [SerializeField] private RouteManager routeManager;
        [SerializeField] private BusStopDetector stopDetector;
        [SerializeField] private BusController busController;
        [SerializeField] private BusDoorController doorController;
        [SerializeField] private BusInputController inputController;

        private Rigidbody _busRb;
        private float _tripElapsedSeconds;
        private int _score;
        private float _comfort = 100f;

        private int _onTimeStops;
        private int _lateStops;
        private int _indicatorsUsed;
        private int _smoothSections;
        private int _collisions;
        private int _doorsOpenDepartures;
        private int _harshBrakes;
        private int _sharpTurns;

        private int _lastScoredStopIndex = -1;
        private bool _sectionHadFault;
        private float _prevForwardSpeed;
        private float _harshBrakeCooldown;
        private float _sharpTurnCooldown;
        private float _collisionCooldown;
        private bool _tripActive = true;

        public float TripElapsedSeconds => _tripElapsedSeconds;
        public int Score => _score;
        public float Comfort => _comfort;
        public int OnTimeStops => _onTimeStops;
        public int LateStops => _lateStops;
        public int IndicatorsUsed => _indicatorsUsed;
        public int SmoothSections => _smoothSections;
        public int Collisions => _collisions;
        public int DoorsOpenDepartures => _doorsOpenDepartures;
        public int HarshBrakes => _harshBrakes;
        public int SharpTurns => _sharpTurns;

        public event Action<ScoreEventType, int> OnScoreEvent;

        private void OnEnable()
        {
            if (doorController != null)
            {
                doorController.OnLeftWithDoorsOpen += HandleLeftWithDoorsOpen;
            }

            if (stopDetector != null)
            {
                stopDetector.OnStoppedInBay += HandleStoppedInBay;
            }
        }

        private void OnDisable()
        {
            if (doorController != null)
            {
                doorController.OnLeftWithDoorsOpen -= HandleLeftWithDoorsOpen;
            }

            if (stopDetector != null)
            {
                stopDetector.OnStoppedInBay -= HandleStoppedInBay;
            }
        }

        private void Awake()
        {
            if (busController != null)
            {
                _busRb = busController.GetComponent<Rigidbody>();
            }
        }

        private void Update()
        {
            if (_tripActive)
            {
                _tripElapsedSeconds += Time.deltaTime;
            }

            if (_harshBrakeCooldown > 0f) _harshBrakeCooldown -= Time.deltaTime;
            if (_sharpTurnCooldown > 0f) _sharpTurnCooldown -= Time.deltaTime;
            if (_collisionCooldown > 0f) _collisionCooldown -= Time.deltaTime;
        }

        private void FixedUpdate()
        {
            if (!_tripActive || busController == null || _busRb == null)
            {
                return;
            }

            float dt = Time.fixedDeltaTime;
            float fwd = busController.ForwardSpeedMps;
            float prevSpeed = _prevForwardSpeed;
            float decel = (prevSpeed - fwd) / dt;
            _prevForwardSpeed = fwd;

            if (_harshBrakeCooldown <= 0f && prevSpeed > 2f && decel > HarshBrakeDecelMps2)
            {
                _harshBrakeCooldown = ComfortEventCooldown;
                _harshBrakes++;
                _sectionHadFault = true;
                AdjustComfort(-4f);
            }

            float lateralAccel = Mathf.Abs(_busRb.angularVelocity.y * fwd);
            if (_sharpTurnCooldown <= 0f && Mathf.Abs(fwd) > 2f && lateralAccel > SharpTurnLatAccelMps2)
            {
                _sharpTurnCooldown = ComfortEventCooldown;
                _sharpTurns++;
                _sectionHadFault = true;
                AdjustComfort(-4f);
            }
        }

        public void ResetTrip()
        {
            _tripElapsedSeconds = 0f;
            _score = 0;
            _comfort = 100f;
            _onTimeStops = 0;
            _lateStops = 0;
            _indicatorsUsed = 0;
            _smoothSections = 0;
            _collisions = 0;
            _doorsOpenDepartures = 0;
            _harshBrakes = 0;
            _sharpTurns = 0;
            _lastScoredStopIndex = -1;
            _sectionHadFault = false;
            _prevForwardSpeed = 0f;
            _harshBrakeCooldown = 0f;
            _sharpTurnCooldown = 0f;
            _collisionCooldown = 0f;
            _tripActive = true;
        }

        public void SetTripActive(bool active)
        {
            _tripActive = active;
        }

        public void RecordCollision(float impactSpeedMps)
        {
            if (!_tripActive || _collisionCooldown > 0f || impactSpeedMps < 1.5f)
            {
                return;
            }

            _collisionCooldown = ComfortEventCooldown;
            _collisions++;
            _sectionHadFault = true;

            float t = Mathf.InverseLerp(1.5f, 12f, impactSpeedMps);
            int penalty = -Mathf.RoundToInt(Mathf.Lerp(50f, 200f, t));
            AdjustComfort(-Mathf.Lerp(8f, 20f, t));
            AddScore(ScoreEventType.Collision, penalty);
        }

        public void RecordRedLight()
        {
            if (!_tripActive) return;
            _sectionHadFault = true;
            AdjustComfort(-6f);
            AddScore(ScoreEventType.RedLight, -100);
        }

        public void RecordSpeedingWarning()
        {
            if (!_tripActive) return;
            _sectionHadFault = true;
            AdjustComfort(-3f);
            AddScore(ScoreEventType.SpeedingWarning, -20);
        }

        public void RecordStopArrival(BusStopBay bay, float arrivalTimeSeconds)
        {
            if (!_tripActive || routeManager == null || bay == null)
            {
                return;
            }

            if (!routeManager.IsCurrentBay(bay) || _lastScoredStopIndex == routeManager.CurrentStopIndex)
            {
                return;
            }

            StopConfig stop = bay.StopConfig;
            if (stop == null)
            {
                return;
            }

            _lastScoredStopIndex = routeManager.CurrentStopIndex;

            if (arrivalTimeSeconds <= stop.ScheduledSecondsFromStart + LateGraceSeconds)
            {
                _onTimeStops++;
                AddScore(ScoreEventType.OnTimeStop, 50);
            }
            else
            {
                _lateStops++;
                _sectionHadFault = true;
                AdjustComfort(-8f);
                AddScore(ScoreEventType.LateStop, -30);
            }

            if (inputController != null && (inputController.Indicator == IndicatorState.Right || inputController.Indicator == IndicatorState.Hazard))
            {
                _indicatorsUsed++;
                AddScore(ScoreEventType.IndicatorUsed, 5);
            }

            if (!_sectionHadFault)
            {
                _smoothSections++;
                AddScore(ScoreEventType.SmoothSection, 20);
            }

            _sectionHadFault = false;
        }

        private void HandleStoppedInBay(BusStopBay bay)
        {
            RecordStopArrival(bay, _tripElapsedSeconds);
        }

        private void HandleLeftWithDoorsOpen()
        {
            if (!_tripActive)
            {
                return;
            }

            _doorsOpenDepartures++;
            _sectionHadFault = true;
            AdjustComfort(-10f);
            AddScore(ScoreEventType.LeftWithDoorsOpen, -100);
        }

        private void AddScore(ScoreEventType eventType, int delta)
        {
            _score += delta;
            OnScoreEvent?.Invoke(eventType, delta);
        }

        private void AdjustComfort(float delta)
        {
            _comfort = Mathf.Clamp(_comfort + delta, 0f, 100f);
        }
    }
}
