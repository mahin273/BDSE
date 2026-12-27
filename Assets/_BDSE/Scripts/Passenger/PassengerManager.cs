using System;
using System.Collections.Generic;
using BDSE.Route;
using BDSE.Vehicle;
using UnityEngine;

namespace BDSE.Passenger
{
    /// <summary>
    /// Coordinates pooled waiting, alighting, and boarding passengers across route stops.
    /// Zero allocations in Update.
    /// </summary>
    public sealed class PassengerManager : MonoBehaviour
    {
        private const float QueueSpacingMeters = 0.9f;
        private const float CurbOffsetMeters = 2.8f;
        private const float AlightWalkDistanceMeters = 3.2f;

        [Header("References")]
        [SerializeField] private PassengerPool pool;
        [SerializeField] private RouteManager routeManager;
        [SerializeField] private BusStopDetector stopDetector;
        [SerializeField] private BusController busController;
        [SerializeField] private BusDoorController doorController;

        [Header("Capacity & Timing")]
        [SerializeField, Min(1)] private int fallbackCapacity = 40;
        [SerializeField, Min(0.1f)] private float actionIntervalSeconds = 0.45f;

        private readonly List<PassengerAgent> _waitingQueue = new List<PassengerAgent>(24);
        private readonly List<PassengerAgent> _activeMoving = new List<PassengerAgent>(24);

        private int _onboardCount;
        private int _totalBoarded;
        private int _totalAlighted;
        private int _pendingAlight;
        private int _stopBoarded;
        private int _stopAlighted;
        private int _queuedStopIndex = -1;
        private bool _servingCurrentStop;
        private bool _currentStopServed;
        private float _actionTimer;

        public int OnboardCount => _onboardCount;
        public int TotalBoarded => _totalBoarded;
        public int TotalAlighted => _totalAlighted;
        public int WaitingCount => _waitingQueue.Count;
        public int Capacity => (busController != null && busController.Config != null) ? busController.Config.Seats : fallbackCapacity;
        public bool IsServingStop => _servingCurrentStop;

        public event Action<int> OnPassengerCountChanged;
        public event Action<StopConfig, int, int> OnStopServed;

        private void Start()
        {
            ResetPassengers();
        }

        private void Update()
        {
            UpdateMovingAgents();
            CheckStopService();
        }

        public void ResetPassengers()
        {
            _waitingQueue.Clear();
            _activeMoving.Clear();
            if (pool != null)
            {
                pool.ReleaseAll();
            }

            _onboardCount = 0;
            _totalBoarded = 0;
            _totalAlighted = 0;
            _pendingAlight = 0;
            _queuedStopIndex = -1;
            _servingCurrentStop = false;
            _currentStopServed = false;
            _actionTimer = 0f;

            QueueWaitingForCurrentStop();
            OnPassengerCountChanged?.Invoke(_onboardCount);
        }

        /// <summary>
        /// Spawns pooled waiting passengers at the current active stop bay.
        /// </summary>
        public void QueueWaitingForCurrentStop()
        {
            if (routeManager == null || pool == null || routeManager.IsRouteComplete)
            {
                return;
            }

            if (_queuedStopIndex == routeManager.CurrentStopIndex)
            {
                return;
            }

            ClearWaitingQueue();

            BusStopBay bay = routeManager.CurrentBay;
            StopConfig stop = routeManager.CurrentStop;
            if (bay == null || stop == null)
            {
                return;
            }

            _queuedStopIndex = routeManager.CurrentStopIndex;
            _currentStopServed = false;
            _servingCurrentStop = false;

            int count = stop.WaitingPassengers;
            Vector3 bayPos = bay.transform.position;
            Vector3 right = bay.transform.right;
            Vector3 forward = bay.transform.forward;
            Quaternion faceBus = Quaternion.LookRotation(-right, Vector3.up);

            for (int i = 0; i < count; i++)
            {
                PassengerAgent agent = pool.Rent();
                if (agent == null)
                {
                    break;
                }

                float zOffset = 3.5f - (i * QueueSpacingMeters);
                Vector3 pos = bayPos + right * CurbOffsetMeters + forward * zOffset + Vector3.up * 0.85f;
                agent.SetWaiting(pos, faceBus);
                _waitingQueue.Add(agent);
            }
        }

        /// <summary>
        /// Serves the current stop immediately (used by automated verification tests).
        /// </summary>
        public void CompleteCurrentStopInstantly()
        {
            if (routeManager == null || routeManager.IsRouteComplete)
            {
                return;
            }

            StopConfig stop = routeManager.CurrentStop;
            if (stop == null)
            {
                return;
            }

            int toAlight = stop.IsTerminal ? _onboardCount : Mathf.Min(_onboardCount, stop.AlightingPassengers);
            _onboardCount -= toAlight;
            _totalAlighted += toAlight;

            int space = Mathf.Max(0, Capacity - _onboardCount);
            int toBoard = Mathf.Min(_waitingQueue.Count, space);
            for (int i = 0; i < toBoard; i++)
            {
                int last = _waitingQueue.Count - 1;
                PassengerAgent agent = _waitingQueue[last];
                _waitingQueue.RemoveAt(last);
                pool?.Release(agent);
            }

            _onboardCount += toBoard;
            _totalBoarded += toBoard;
            _pendingAlight = 0;
            _servingCurrentStop = false;
            _currentStopServed = true;

            OnPassengerCountChanged?.Invoke(_onboardCount);
            OnStopServed?.Invoke(stop, toBoard, toAlight);
            routeManager.AdvanceToNextStop();
            QueueWaitingForCurrentStop();
        }

        private void CheckStopService()
        {
            if (routeManager == null || stopDetector == null || doorController == null || busController == null)
            {
                return;
            }

            if (routeManager.IsRouteComplete)
            {
                return;
            }

            BusStopBay targetBay = routeManager.CurrentBay;
            StopConfig stop = routeManager.CurrentStop;
            if (targetBay == null || stop == null)
            {
                return;
            }

            bool ready = stopDetector.CurrentBay == targetBay
                && stopDetector.IsProperlyStoppedInBay
                && doorController.AnyDoorOpen;

            if (!ready)
            {
                _servingCurrentStop = false;
                return;
            }

            if (_currentStopServed)
            {
                return;
            }

            if (!_servingCurrentStop)
            {
                _servingCurrentStop = true;
                _pendingAlight = stop.IsTerminal ? _onboardCount : Mathf.Min(_onboardCount, stop.AlightingPassengers);
                _stopBoarded = 0;
                _stopAlighted = 0;
                _actionTimer = actionIntervalSeconds;
            }

            _actionTimer -= Time.deltaTime;
            if (_actionTimer > 0f)
            {
                return;
            }

            _actionTimer = actionIntervalSeconds;

            if (_pendingAlight > 0)
            {
                SpawnAlightingPassenger();
                _pendingAlight--;
                _onboardCount = Mathf.Max(0, _onboardCount - 1);
                _totalAlighted++;
                _stopAlighted++;
                OnPassengerCountChanged?.Invoke(_onboardCount);
                return;
            }

            if (_waitingQueue.Count > 0 && _onboardCount < Capacity)
            {
                StartBoardingNextPassenger();
                _onboardCount++;
                _totalBoarded++;
                _stopBoarded++;
                OnPassengerCountChanged?.Invoke(_onboardCount);
                return;
            }

            _currentStopServed = true;
            _servingCurrentStop = false;
            OnStopServed?.Invoke(stop, _stopBoarded, _stopAlighted);
            routeManager.AdvanceToNextStop();
            QueueWaitingForCurrentStop();
        }

        private void SpawnAlightingPassenger()
        {
            if (pool == null || busController == null)
            {
                return;
            }

            PassengerAgent agent = pool.Rent();
            if (agent == null)
            {
                return;
            }

            Transform busT = busController.transform;
            Vector3 exitPos = busT.position + busT.right * 1.45f - busT.forward * 2.5f + Vector3.up * 0.85f;
            Vector3 targetPos = exitPos + busT.right * AlightWalkDistanceMeters;
            agent.SetWaiting(exitPos, Quaternion.LookRotation(busT.right, Vector3.up));
            agent.MoveTo(targetPos, PassengerState.Alighting);
            _activeMoving.Add(agent);
        }

        private void StartBoardingNextPassenger()
        {
            if (_waitingQueue.Count == 0 || busController == null)
            {
                return;
            }

            PassengerAgent agent = _waitingQueue[0];
            _waitingQueue.RemoveAt(0);

            Transform busT = busController.transform;
            Vector3 doorPos = busT.position + busT.right * 1.45f + busT.forward * 3.8f + Vector3.up * 0.85f;
            agent.MoveTo(doorPos, PassengerState.Boarding);
            _activeMoving.Add(agent);
        }

        private void UpdateMovingAgents()
        {
            for (int i = _activeMoving.Count - 1; i >= 0; i--)
            {
                PassengerAgent agent = _activeMoving[i];
                if (agent == null || agent.HasReachedTarget)
                {
                    _activeMoving.RemoveAt(i);
                    if (pool != null && agent != null)
                    {
                        pool.Release(agent);
                    }
                }
            }
        }

        private void ClearWaitingQueue()
        {
            for (int i = _waitingQueue.Count - 1; i >= 0; i--)
            {
                pool?.Release(_waitingQueue[i]);
            }

            _waitingQueue.Clear();
        }
    }
}
