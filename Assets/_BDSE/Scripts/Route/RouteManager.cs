using System;
using UnityEngine;

namespace BDSE.Route
{
    /// <summary>
    /// Tracks active route progression through ordered BusStopBay instances.
    /// </summary>
    public sealed class RouteManager : MonoBehaviour
    {
        [SerializeField] private RouteConfig routeConfig;
        [SerializeField] private BusStopBay[] bays;

        private int _currentStopIndex;
        private bool _routeComplete;

        public RouteConfig RouteConfig => routeConfig;
        public BusStopBay[] Bays => bays;
        public int CurrentStopIndex => _currentStopIndex;
        public bool IsRouteComplete => _routeComplete;

        public BusStopBay CurrentBay =>
            bays != null && _currentStopIndex >= 0 && _currentStopIndex < bays.Length
                ? bays[_currentStopIndex]
                : null;

        public StopConfig CurrentStop =>
            routeConfig != null && routeConfig.Stops != null && _currentStopIndex >= 0 && _currentStopIndex < routeConfig.Stops.Length
                ? routeConfig.Stops[_currentStopIndex]
                : null;

        public event Action<int, StopConfig> OnStopAdvanced;
        public event Action OnRouteCompleted;

        public void ResetRoute()
        {
            _currentStopIndex = 0;
            _routeComplete = false;
        }

        public bool IsCurrentBay(BusStopBay bay)
        {
            if (_routeComplete || bay == null)
            {
                return false;
            }

            return bay == CurrentBay;
        }

        public void AdvanceToNextStop()
        {
            if (_routeComplete || bays == null)
            {
                return;
            }

            _currentStopIndex++;
            if (_currentStopIndex >= bays.Length)
            {
                _routeComplete = true;
                OnRouteCompleted?.Invoke();
                return;
            }

            OnStopAdvanced?.Invoke(_currentStopIndex, CurrentStop);
        }
    }
}
