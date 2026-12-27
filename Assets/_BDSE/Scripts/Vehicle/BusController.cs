using UnityEngine;
using UnityEngine.InputSystem;

namespace BDSE.Vehicle
{
    /// <summary>
    /// Physics controller for a 4-wheel placeholder bus driven by BusConfig.
    /// Supports automatic gearbox (R/N/D), service brake, parking brake, and retarder.
    /// Reads input in Update and applies WheelCollider forces in FixedUpdate (zero allocations).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class BusController : MonoBehaviour
    {
        private const float MpsToKmh = 3.6f;
        private const float ShiftDirectionMaxSpeedKmh = 3.0f;
        private const float RetarderMinSpeedKmh = 3.0f;
        private const float HoldBrakeSpeedMps = 0.4f;
        private const float DriveDamping = 0.04f;
        private const float CoastInGearDamping = 0.14f;
        private const int ForwardAutoGears = 6;

        [Header("Configuration")]
        [SerializeField] private BusConfig config;
        [SerializeField] private bool readKeyboardInput = true;
        [SerializeField] private GearMode startingGear = GearMode.Drive;
        [SerializeField] private bool startWithParkingBrake;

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

        private GearMode _currentGear;
        private bool _parkingBrakeEngaged;
        private bool _retarderEngaged;
        private float _gripMultiplier = 1.0f;

        public BusConfig Config => config;
        public float SpeedKmh { get; private set; }
        public float ForwardSpeedMps { get; private set; }
        public float CurrentSteerAngle => _currentSteerAngle;
        public GearMode CurrentGear => _currentGear;
        public int AutoGearNumber { get; private set; }
        public bool ParkingBrakeEngaged => _parkingBrakeEngaged;
        public bool RetarderEngaged => _retarderEngaged;
        public float GripMultiplier => _gripMultiplier;
        public float ThrottleInput => _throttleInput;
        public float BrakeInput => _brakeInput;
        public float SteerInput => _steerInput;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _currentGear = startingGear;
            _parkingBrakeEngaged = startWithParkingBrake;
            _retarderEngaged = false;
            ApplyBusConfig();
        }

        private void Update()
        {
            if (readKeyboardInput)
            {
                PollKeyboardToggles();

                if (!_usingExternalInput)
                {
                    PollKeyboardPedals();
                }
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
            AutoGearNumber = ComputeAutoGearNumber();

            ApplySteering();
            ApplyDriveAndBrake();
            ApplyAntiRoll(frontLeftCollider, frontRightCollider);
            ApplyAntiRoll(rearLeftCollider, rearRightCollider);
        }

        /// <summary>
        /// Overrides pedal/steer polling with external inputs (touch controls or tests).
        /// Throttle is always [0..1] and follows CurrentGear (R/N/D).
        /// </summary>
        public void SetPedals(float throttle, float serviceBrake, float steer)
        {
            _usingExternalInput = true;
            _throttleInput = Mathf.Clamp01(throttle);
            _brakeInput = Mathf.Clamp01(serviceBrake);
            _steerInput = Mathf.Clamp(steer, -1f, 1f);
        }

        public void SetGripMultiplier(float grip)
        {
            _gripMultiplier = Mathf.Clamp(grip, 0.3f, 1.0f);
        }

        /// <summary>
        /// Kept for backwards compatibility with Chunk 6 callers.
        /// </summary>
        public void SetInputs(float throttle, float brake, float steer)
        {
            if (throttle < 0f)
            {
                TrySetGear(GearMode.Reverse);
                SetPedals(-throttle, brake, steer);
            }
            else
            {
                SetPedals(throttle, brake, steer);
            }
        }

        public void ClearExternalInput()
        {
            _usingExternalInput = false;
            _throttleInput = 0f;
            _brakeInput = 0f;
            _steerInput = 0f;
        }

        /// <summary>
        /// Changes gearbox selector (R/N/D). Blocks direct reversals above ShiftDirectionMaxSpeedKmh.
        /// </summary>
        public bool TrySetGear(GearMode targetGear)
        {
            if (targetGear == _currentGear)
            {
                return true;
            }

            bool switchingDirection =
                (_currentGear == GearMode.Drive && targetGear == GearMode.Reverse) ||
                (_currentGear == GearMode.Reverse && targetGear == GearMode.Drive);

            if (switchingDirection && SpeedKmh > ShiftDirectionMaxSpeedKmh)
            {
                return false;
            }

            _currentGear = targetGear;
            return true;
        }

        public bool ShiftUp()
        {
            if (_currentGear == GearMode.Reverse)
            {
                return TrySetGear(GearMode.Neutral);
            }

            if (_currentGear == GearMode.Neutral)
            {
                return TrySetGear(GearMode.Drive);
            }

            return false;
        }

        public bool ShiftDown()
        {
            if (_currentGear == GearMode.Drive)
            {
                return TrySetGear(GearMode.Neutral);
            }

            if (_currentGear == GearMode.Neutral)
            {
                return TrySetGear(GearMode.Reverse);
            }

            return false;
        }

        public void SetParkingBrake(bool engaged)
        {
            bool released = _parkingBrakeEngaged && !engaged;
            _parkingBrakeEngaged = engaged;

            if (released && _rb != null)
            {
                _rb.WakeUp();
            }
        }

        public void ToggleParkingBrake()
        {
            SetParkingBrake(!_parkingBrakeEngaged);
        }

        public void SetRetarder(bool engaged)
        {
            _retarderEngaged = engaged;
        }

        public void ToggleRetarder()
        {
            _retarderEngaged = !_retarderEngaged;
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

        private void PollKeyboardToggles()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return;
            }

            if (kb.eKey.wasPressedThisFrame)
            {
                ShiftUp();
            }
            else if (kb.qKey.wasPressedThisFrame)
            {
                ShiftDown();
            }

            if (kb.spaceKey.wasPressedThisFrame)
            {
                ToggleParkingBrake();
            }

            if (kb.rKey.wasPressedThisFrame)
            {
                ToggleRetarder();
            }
        }

        private void PollKeyboardPedals()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                _throttleInput = 0f;
                _brakeInput = 0f;
                _steerInput = 0f;
                return;
            }

            _throttleInput = (kb.wKey.isPressed || kb.upArrowKey.isPressed) ? 1f : 0f;
            _brakeInput = (kb.sKey.isPressed || kb.downArrowKey.isPressed) ? 1f : 0f;

            float left = (kb.aKey.isPressed || kb.leftArrowKey.isPressed) ? 1f : 0f;
            float right = (kb.dKey.isPressed || kb.rightArrowKey.isPressed) ? 1f : 0f;
            _steerInput = right - left;
        }

        private int ComputeAutoGearNumber()
        {
            if (_currentGear != GearMode.Drive || config.MaxSpeedKmh <= 0f)
            {
                return 0;
            }

            float ratio = Mathf.Clamp01(SpeedKmh / config.MaxSpeedKmh);
            int gear = Mathf.FloorToInt(ratio * ForwardAutoGears) + 1;
            return Mathf.Clamp(gear, 1, ForwardAutoGears);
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
            if (!_parkingBrakeEngaged && _throttleInput > 0f)
            {
                if (_currentGear == GearMode.Drive && SpeedKmh < config.MaxSpeedKmh)
                {
                    motorTorquePerWheel = _throttleInput * config.MaxMotorTorqueNm * 0.5f * config.EvaluateMotorTorqueMultiplier(SpeedKmh);
                }
                else if (_currentGear == GearMode.Reverse && SpeedKmh < config.ReverseMaxSpeedKmh)
                {
                    motorTorquePerWheel = -_throttleInput * config.MaxMotorTorqueNm * 0.5f * 0.65f;
                }
            }

            if (rearLeftCollider != null)
            {
                rearLeftCollider.motorTorque = motorTorquePerWheel;
            }

            if (rearRightCollider != null)
            {
                rearRightCollider.motorTorque = motorTorquePerWheel;
            }

            // Use damping for smooth coasting (avoids Unity WheelCollider lockup from tiny brakeTorque).
            bool isCoastingInGear = !_parkingBrakeEngaged && _currentGear != GearMode.Neutral && _throttleInput <= 0f && _brakeInput <= 0f;
            _rb.linearDamping = isCoastingInGear ? CoastInGearDamping : DriveDamping;

            float wheelRadius = Mathf.Max(0.1f, config.WheelRadiusMeters);
            bool anyGrounded = IsAnyWheelGrounded();
            float absSpeedMps = Mathf.Abs(ForwardSpeedMps);

            // Service brake & retarder apply ABS-smooth braking force while rolling (zero wheel lockup).
            float serviceBrakeForce = 0f;
            float retarderForce = 0f;
            bool retarderActive = _retarderEngaged && _throttleInput <= 0.05f && SpeedKmh > RetarderMinSpeedKmh;

            if (anyGrounded && absSpeedMps > HoldBrakeSpeedMps)
            {
                if (_brakeInput > 0f)
                {
                    serviceBrakeForce = (_brakeInput * config.ServiceBrakeTorqueNm * _gripMultiplier) / wheelRadius;
                }

                if (retarderActive)
                {
                    retarderForce = config.RetarderTorqueNm / wheelRadius;
                }

                float totalBrakeForce = serviceBrakeForce + retarderForce;
                if (totalBrakeForce > 0f)
                {
                    float direction = Mathf.Sign(ForwardSpeedMps);
                    _rb.AddForce(-transform.forward * (direction * totalBrakeForce), ForceMode.Force);
                }
            }

            // WheelCollider brakeTorque is reserved for parking brake and stationary service-brake hold.
            float stationaryHold = (_brakeInput > 0f && absSpeedMps <= HoldBrakeSpeedMps)
                ? (_brakeInput * config.ServiceBrakeTorqueNm * 0.25f)
                : 0f;
            float parkingBrakeRear = _parkingBrakeEngaged ? (config.ParkingBrakeTorqueNm * 0.5f) : 0f;

            float frontBrake = stationaryHold;
            float rearBrake = stationaryHold + parkingBrakeRear;

            if (frontLeftCollider != null) frontLeftCollider.brakeTorque = frontBrake;
            if (frontRightCollider != null) frontRightCollider.brakeTorque = frontBrake;
            if (rearLeftCollider != null) rearLeftCollider.brakeTorque = rearBrake;
            if (rearRightCollider != null) rearRightCollider.brakeTorque = rearBrake;
        }

        private bool IsAnyWheelGrounded()
        {
            return (frontLeftCollider != null && frontLeftCollider.isGrounded)
                || (frontRightCollider != null && frontRightCollider.isGrounded)
                || (rearLeftCollider != null && rearLeftCollider.isGrounded)
                || (rearRightCollider != null && rearRightCollider.isGrounded);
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
