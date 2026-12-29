using UnityEngine;
using UnityEngine.InputSystem;

namespace BDSE.Input
{
    /// <summary>
    /// Reads mobile accelerometer tilt via the Input System with deadzone, smoothing, and calibration.
    /// Zero allocations in Update.
    /// </summary>
    public sealed class TiltSteeringInput : MonoBehaviour
    {
        [SerializeField, Range(0f, 0.25f)] private float deadzone = 0.04f;
        [SerializeField, Range(0.2f, 1.0f)] private float sensitivity = 1.0f;
        [SerializeField, Min(1f)] private float smoothSpeed = 8f;

        private float _smoothed;
        private float _zeroOffset;

        public float NormalizedSteer => _smoothed;

        private void OnEnable()
        {
            if (Accelerometer.current != null && !Accelerometer.current.enabled)
            {
                InputSystem.EnableDevice(Accelerometer.current);
            }
        }

        private void Update()
        {
            float raw = 0f;
            Accelerometer accel = Accelerometer.current;
            if (accel != null && accel.enabled)
            {
                raw = accel.acceleration.ReadValue().x - _zeroOffset;
            }

            float processed = EvaluateTilt(raw, deadzone, sensitivity);
            float t = 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime);
            _smoothed = Mathf.Lerp(_smoothed, processed, t);
        }

        public void CalibrateCenter()
        {
            Accelerometer accel = Accelerometer.current;
            if (accel != null && accel.enabled)
            {
                _zeroOffset = accel.acceleration.ReadValue().x;
            }
        }

        public static float EvaluateTilt(float rawX, float deadzoneValue, float sensitivityValue)
        {
            float abs = Mathf.Abs(rawX);
            if (abs <= deadzoneValue)
            {
                return 0f;
            }

            float scaled = (abs - deadzoneValue) / Mathf.Max(0.1f, 0.65f - deadzoneValue);
            return Mathf.Clamp(Mathf.Sign(rawX) * scaled * sensitivityValue, -1f, 1f);
        }
    }
}
