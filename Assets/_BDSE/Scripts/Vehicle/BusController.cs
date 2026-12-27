using UnityEngine;
using UnityEngine.InputSystem;

namespace BDSE.Vehicle
{
    /// <summary>
    /// Physics controller for a 4-wheel placeholder bus driven by BusConfig.
    /// Reads keyboard input in Update and applies WheelCollider forces in FixedUpdate.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class BusController : MonoBehaviour
    {
        private const float MpsToKmh = 3.6f;

        [Header("Configuration")]
        [SerializeField] private BusConfig config;
        [SerializeField] private bool readKeyboardInput = true;

        [Header("Wheel Colliders")]
        [SerializeField] private WheelCollider frontLeftCollider;
        [SerializeField] private WheelCollider frontRightCollider;
        [SerializeField] private WheelCollider rearLeftCollider;
        [SerializeField] private WheelCollider rearRightCollider;

        [Header("Wheel Visuals")]
        [SerializeField] private Transform frontLeftVisual;
        [SerializeField] private Transform frontRightVisual;
        [SerializeField] private Transform rearLeftVisual;
        [SerializeField] private Transform rearRightVisual;

        private Rigidbody _rb;
        private float _throttleInput;
        private float _brakeInput;
        private float _steerInput;
        private float _currentSteerAngle;
        private bool _usingExternalInput;

        public BusConfig Config => config;
        public float SpeedKmh { get; private set; }
        public float ForwardSpeedMps { get; private set; }
        public float CurrentSteerAngle => _currentSteerAngle;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            ApplyBusConfig();
        }

        private void Update()
        {
            if (readKeyboardInput && !_usingExternalInput)
            {
                PollKeyboard();
            }

            SyncWheelVisual(frontLeftCollider, frontLeftVisual);
            SyncWheelVisual(frontRightCollider, frontRightVisual);
            SyncWheelVisual(rearLeftCollider, rearLeftVisual);
            SyncWheelVisual(rearRightCollider, rearRightVisual);
        }

        private void FixedUpdate()
        {
            if (config == null || _rb == null)
            {
                return;
            }

            ForwardSpeedMps = Vector3.Dot(_rb.linearVelocity, transform.forward);
            SpeedKmh = Mathf.Abs(ForwardSpeedMps) * MpsToKmh;

            ApplySteering();
            ApplyDriveAndBrake();
            ApplyAntiRoll(frontLeftCollider, frontRightCollider);
            ApplyAntiRoll(rearLeftCollider, rearRightCollider);
        }

        /// <summary>
        /// Overrides keyboard polling with external inputs (e.g. touch controls or automated tests).
        /// </summary>
        public void SetInputs(float throttle, float brake, float steer)
        {
            _usingExternalInput = true;
            _throttleInput = Mathf.Clamp(throttle, -1f, 1f);
            _brakeInput = Mathf.Clamp01(brake);
            _steerInput = Mathf.Clamp(steer, -1f, 1f);
        }

        public void ClearExternalInput()
        {
            _usingExternalInput = false;
            _throttleInput = 0f;
            _brakeInput = 0f;
            _steerInput = 0f;
        }

        private void ApplyBusConfig()
        {
            if (config == null)
            {
                return;
            }

            _rb.mass = config.MassKg;
            _rb.centerOfMass = config.CenterOfMassOffset;
            _rb.linearDamping = 0.04f;
            _rb.angularDamping = 0.5f;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;

            ConfigureWheel(frontLeftCollider, true);
            ConfigureWheel(frontRightCollider, true);
            ConfigureWheel(rearLeftCollider, false);
            ConfigureWheel(rearRightCollider, false);
        }

        private void ConfigureWheel(WheelCollider wc, bool isFront)
        {
            if (wc == null)
            {
                return;
            }

            wc.radius = config.WheelRadiusMeters;
            wc.mass = 120f;
            wc.suspensionDistance = config.SuspensionDistance;
            wc.wheelDampingRate = 0.5f;

            JointSpring spring = wc.suspensionSpring;
            spring.spring = config.SpringStiffness;
            spring.damper = config.DamperStiffness;
            spring.targetPosition = 0.5f;
            wc.suspensionSpring = spring;

            WheelFrictionCurve forward = wc.forwardFriction;
            forward.extremumSlip = 0.4f;
            forward.extremumValue = 1.0f;
            forward.asymptoteSlip = 0.8f;
            forward.asymptoteValue = 0.7f;
            forward.stiffness = isFront ? 1.1f : 1.25f;
            wc.forwardFriction = forward;

            WheelFrictionCurve sideways = wc.sidewaysFriction;
            sideways.extremumSlip = 0.25f;
            sideways.extremumValue = 1.0f;
            sideways.asymptoteSlip = 0.6f;
            sideways.asymptoteValue = 0.75f;
            sideways.stiffness = isFront ? 1.25f : 1.35f;
            wc.sidewaysFriction = sideways;
        }

        private void PollKeyboard()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                _throttleInput = 0f;
                _brakeInput = 0f;
                _steerInput = 0f;
                return;
            }

            float accel = (kb.wKey.isPressed || kb.upArrowKey.isPressed) ? 1f : 0f;
            float revOrBrake = (kb.sKey.isPressed || kb.downArrowKey.isPressed) ? 1f : 0f;
            float left = (kb.aKey.isPressed || kb.leftArrowKey.isPressed) ? 1f : 0f;
            float right = (kb.dKey.isPressed || kb.rightArrowKey.isPressed) ? 1f : 0f;

            _steerInput = right - left;

            if (accel > 0f)
            {
                if (ForwardSpeedMps < -0.5f)
                {
                    _throttleInput = 0f;
                    _brakeInput = accel;
                }
                else
                {
                    _throttleInput = accel;
                    _brakeInput = 0f;
                }
            }
            else if (revOrBrake > 0f)
            {
                if (ForwardSpeedMps > 0.5f)
                {
                    _throttleInput = 0f;
                    _brakeInput = revOrBrake;
                }
                else
                {
                    _throttleInput = -revOrBrake * 0.6f;
                    _brakeInput = 0f;
                }
            }
            else
            {
                _throttleInput = 0f;
                _brakeInput = 0f;
            }
        }

        private void ApplySteering()
        {
            float speedMultiplier = config.EvaluateSteerMultiplier(SpeedKmh);
            float targetAngle = _steerInput * config.MaxSteerAngleDeg * speedMultiplier;
            float maxDelta = config.SteerRateDegPerSec * Time.fixedDeltaTime;
            _currentSteerAngle = Mathf.MoveTowards(_currentSteerAngle, targetAngle, maxDelta);

            if (frontLeftCollider != null)
            {
                frontLeftCollider.steerAngle = _currentSteerAngle;
            }

            if (frontRightCollider != null)
            {
                frontRightCollider.steerAngle = _currentSteerAngle;
            }
        }

        private void ApplyDriveAndBrake()
        {
            float motorTorquePerWheel = 0f;
            if (_throttleInput > 0f && SpeedKmh < config.MaxSpeedKmh)
            {
                motorTorquePerWheel = _throttleInput * config.MaxMotorTorqueNm * 0.5f * config.EvaluateMotorTorqueMultiplier(SpeedKmh);
            }
            else if (_throttleInput < 0f && SpeedKmh < config.ReverseMaxSpeedKmh)
            {
                motorTorquePerWheel = _throttleInput * config.MaxMotorTorqueNm * 0.5f;
            }

            // Slight natural engine drag when coasting
            float coastBrake = (Mathf.Approximately(_throttleInput, 0f) && _brakeInput <= 0f) ? 350f : 0f;
            float brakeTorquePerWheel = (_brakeInput * config.ServiceBrakeTorqueNm * 0.25f) + coastBrake;

            if (rearLeftCollider != null)
            {
                rearLeftCollider.motorTorque = motorTorquePerWheel;
            }

            if (rearRightCollider != null)
            {
                rearRightCollider.motorTorque = motorTorquePerWheel;
            }

            if (frontLeftCollider != null) frontLeftCollider.brakeTorque = brakeTorquePerWheel;
            if (frontRightCollider != null) frontRightCollider.brakeTorque = brakeTorquePerWheel;
            if (rearLeftCollider != null) rearLeftCollider.brakeTorque = brakeTorquePerWheel;
            if (rearRightCollider != null) rearRightCollider.brakeTorque = brakeTorquePerWheel;
        }

        private void ApplyAntiRoll(WheelCollider left, WheelCollider right)
        {
            if (left == null || right == null || config.AntiRollStiffness <= 0f)
            {
                return;
            }

            float travelL = 1f;
            float travelR = 1f;

            bool groundedL = left.GetGroundHit(out WheelHit hitL);
            if (groundedL)
            {
                travelL = (-left.transform.InverseTransformPoint(hitL.point).y - left.radius) / left.suspensionDistance;
            }

            bool groundedR = right.GetGroundHit(out WheelHit hitR);
            if (groundedR)
            {
                travelR = (-right.transform.InverseTransformPoint(hitR.point).y - right.radius) / right.suspensionDistance;
            }

            float antiRollForce = (travelL - travelR) * config.AntiRollStiffness;

            if (groundedL)
            {
                _rb.AddForceAtPosition(left.transform.up * -antiRollForce, left.transform.position);
            }

            if (groundedR)
            {
                _rb.AddForceAtPosition(right.transform.up * antiRollForce, right.transform.position);
            }
        }

        private static void SyncWheelVisual(WheelCollider wc, Transform visual)
        {
            if (wc == null || visual == null)
            {
                return;
            }

            wc.GetWorldPose(out Vector3 pos, out Quaternion rot);
            visual.SetPositionAndRotation(pos, rot);
        }
    }
}
