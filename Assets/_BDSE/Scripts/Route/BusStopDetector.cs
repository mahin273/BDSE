using System;
using BDSE.Vehicle;
using UnityEngine;

namespace BDSE.Route
{
    /// <summary>
    /// Detects when the bus enters, aligns/stops inside, and exits a BusStopBay trigger.
    /// Zero allocations in Update.
    /// </summary>
    public sealed class BusStopDetector : MonoBehaviour
    {
        [SerializeField] private BusController busController;
        [SerializeField, Range(0.2f, 3.0f)] private float maxStopSpeedKmh = 1.0f;
        [SerializeField, Range(0.5f, 0.99f)] private float minHeadingAlignment = 0.85f;

        private BusStopBay _currentBay;
        private bool _wasStoppedInBay;

        public BusStopBay CurrentBay => _currentBay;
        public bool IsInsideBay => _currentBay != null;
        public bool IsProperlyStoppedInBay => _wasStoppedInBay;

        public event Action<BusStopBay> OnEnteredBay;
        public event Action<BusStopBay> OnStoppedInBay;
        public event Action<BusStopBay> OnExitedBay;

        private void Awake()
        {
            if (busController == null)
            {
                busController = GetComponent<BusController>();
            }
        }

        private void Update()
        {
            if (_currentBay == null || busController == null)
            {
                return;
            }

            float alignment = Vector3.Dot(transform.forward, _currentBay.transform.forward);
            bool stoppedAndAligned = busController.SpeedKmh <= maxStopSpeedKmh && alignment >= minHeadingAlignment;

            if (stoppedAndAligned && !_wasStoppedInBay)
            {
                _wasStoppedInBay = true;
                OnStoppedInBay?.Invoke(_currentBay);
            }
            else if (!stoppedAndAligned && _wasStoppedInBay)
            {
                _wasStoppedInBay = false;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            var bay = other.GetComponent<BusStopBay>();
            if (bay == null || bay == _currentBay)
            {
                return;
            }

            _currentBay = bay;
            _wasStoppedInBay = false;
            OnEnteredBay?.Invoke(bay);
        }

        private void OnTriggerExit(Collider other)
        {
            var bay = other.GetComponent<BusStopBay>();
            if (bay == null || bay != _currentBay)
            {
                return;
            }

            BusStopBay exited = _currentBay;
            _currentBay = null;
            _wasStoppedInBay = false;
            OnExitedBay?.Invoke(exited);
        }
    }
}
