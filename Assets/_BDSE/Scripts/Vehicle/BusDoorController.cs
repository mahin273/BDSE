using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BDSE.Vehicle
{
    /// <summary>
    /// Tracks front and rear bus door states and fires an event once per departure with doors open.
    /// Zero allocations in Update.
    /// </summary>
    public sealed class BusDoorController : MonoBehaviour
    {
        private const float DoorsOpenDepartureSpeedKmh = 3.0f;

        [SerializeField] private BusController busController;
        [SerializeField] private bool readKeyboardHotkeys = true;

        private bool _frontDoorOpen;
        private bool _rearDoorOpen;
        private bool _departurePenaltyFired;

        public bool FrontDoorOpen => _frontDoorOpen;
        public bool RearDoorOpen => _rearDoorOpen;
        public bool AnyDoorOpen => _frontDoorOpen || _rearDoorOpen;

        public event Action<bool> OnFrontDoorChanged;
        public event Action<bool> OnRearDoorChanged;
        public event Action OnLeftWithDoorsOpen;

        private void Awake()
        {
            if (busController == null)
            {
                busController = GetComponent<BusController>();
            }
        }

        private void Update()
        {
            if (readKeyboardHotkeys)
            {
                Keyboard kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.digit1Key.wasPressedThisFrame) ToggleFrontDoor();
                    if (kb.digit2Key.wasPressedThisFrame) ToggleRearDoor();
                }
            }

            CheckDoorsOpenDeparture();
        }

        public void ToggleFrontDoor()
        {
            SetFrontDoor(!_frontDoorOpen);
        }

        public void ToggleRearDoor()
        {
            SetRearDoor(!_rearDoorOpen);
        }

        public void SetFrontDoor(bool open)
        {
            if (_frontDoorOpen == open)
            {
                return;
            }

            _frontDoorOpen = open;
            if (!AnyDoorOpen)
            {
                _departurePenaltyFired = false;
            }

            OnFrontDoorChanged?.Invoke(_frontDoorOpen);
        }

        public void SetRearDoor(bool open)
        {
            if (_rearDoorOpen == open)
            {
                return;
            }

            _rearDoorOpen = open;
            if (!AnyDoorOpen)
            {
                _departurePenaltyFired = false;
            }

            OnRearDoorChanged?.Invoke(_rearDoorOpen);
        }

        public void CloseAllDoors()
        {
            SetFrontDoor(false);
            SetRearDoor(false);
        }

        private void CheckDoorsOpenDeparture()
        {
            if (busController == null)
            {
                return;
            }

            if (!AnyDoorOpen)
            {
                _departurePenaltyFired = false;
                return;
            }

            float speedKmh = busController.SpeedKmh;
            if (!_departurePenaltyFired && speedKmh > DoorsOpenDepartureSpeedKmh)
            {
                _departurePenaltyFired = true;
                OnLeftWithDoorsOpen?.Invoke();
            }
            else if (speedKmh < 0.5f)
            {
                // Rearm only after coming back to a full stop.
                _departurePenaltyFired = false;
            }
        }
    }
}
