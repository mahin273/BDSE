using BDSE.Vehicle;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BDSE.Input
{
    /// <summary>
    /// Reads touch HoldButtons and keyboard fallback in Update and forwards values to BusController.
    /// Physics itself runs strictly inside BusController.FixedUpdate (zero allocations).
    /// </summary>
    public sealed class BusInputController : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private BusController targetBus;

        [Header("On-Screen Touch Pedals & Steering")]
        [SerializeField] private HoldButton steerLeftButton;
        [SerializeField] private HoldButton steerRightButton;
        [SerializeField] private HoldButton throttleButton;
        [SerializeField] private HoldButton brakeButton;

        [Header("Options")]
        [SerializeField] private bool enableKeyboardFallback = true;

        private BusInputState _state;

        public BusInputState CurrentState => _state;
        public IndicatorState Indicator => _state.Indicator;

        private void Update()
        {
            float throttle = (throttleButton != null && throttleButton.IsPressed) ? 1f : 0f;
            float brake = (brakeButton != null && brakeButton.IsPressed) ? 1f : 0f;
            float steerLeft = (steerLeftButton != null && steerLeftButton.IsPressed) ? 1f : 0f;
            float steerRight = (steerRightButton != null && steerRightButton.IsPressed) ? 1f : 0f;

            if (enableKeyboardFallback)
            {
                PollKeyboard(ref throttle, ref brake, ref steerLeft, ref steerRight);
            }

            _state.Throttle = Mathf.Clamp01(throttle);
            _state.Brake = Mathf.Clamp01(brake);
            _state.Steer = Mathf.Clamp(steerRight - steerLeft, -1f, 1f);

            if (targetBus != null)
            {
                targetBus.SetPedals(_state.Throttle, _state.Brake, _state.Steer);
            }
        }

        public void OnGearUpClicked()
        {
            if (targetBus != null)
            {
                targetBus.ShiftUp();
            }
        }

        public void OnGearDownClicked()
        {
            if (targetBus != null)
            {
                targetBus.ShiftDown();
            }
        }

        public void OnParkingBrakeClicked()
        {
            if (targetBus != null)
            {
                targetBus.ToggleParkingBrake();
            }
        }

        public void OnRetarderClicked()
        {
            if (targetBus != null)
            {
                targetBus.ToggleRetarder();
            }
        }

        public void OnLeftIndicatorClicked()
        {
            _state.Indicator = _state.Indicator == IndicatorState.Left
                ? IndicatorState.Off
                : IndicatorState.Left;
        }

        public void OnRightIndicatorClicked()
        {
            _state.Indicator = _state.Indicator == IndicatorState.Right
                ? IndicatorState.Off
                : IndicatorState.Right;
        }

        public void OnHazardClicked()
        {
            _state.Indicator = _state.Indicator == IndicatorState.Hazard
                ? IndicatorState.Off
                : IndicatorState.Hazard;
        }

        public void SetIndicator(IndicatorState indicator)
        {
            _state.Indicator = indicator;
        }

        private void PollKeyboard(ref float throttle, ref float brake, ref float steerLeft, ref float steerRight)
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return;
            }

            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) throttle = 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) brake = 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steerLeft = 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steerRight = 1f;

            if (kb.eKey.wasPressedThisFrame) OnGearUpClicked();
            else if (kb.qKey.wasPressedThisFrame) OnGearDownClicked();

            if (kb.spaceKey.wasPressedThisFrame) OnParkingBrakeClicked();
            if (kb.rKey.wasPressedThisFrame) OnRetarderClicked();

            if (kb.zKey.wasPressedThisFrame) OnLeftIndicatorClicked();
            if (kb.cKey.wasPressedThisFrame) OnRightIndicatorClicked();
            if (kb.xKey.wasPressedThisFrame) OnHazardClicked();
        }
    }
}
