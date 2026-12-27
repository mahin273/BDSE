using UnityEngine;

namespace BDSE.Vehicle
{
    /// <summary>
    /// Tuning parameters for a single fictional bus model.
    /// </summary>
    [CreateAssetMenu(fileName = "Bus_", menuName = "BDSE/Bus Config", order = 0)]
    public sealed class BusConfig : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string id = "C2";
        [SerializeField] private string displayName = "City Standard 12m";
        [SerializeField, Min(1)] private int seats = 40;

        [Header("Dimensions & Mass")]
        [SerializeField, Min(1f)] private float lengthMeters = 12.0f;
        [SerializeField, Min(1f)] private float widthMeters = 2.55f;
        [SerializeField, Min(1f)] private float heightMeters = 3.0f;
        [SerializeField, Min(1f)] private float wheelbaseMeters = 5.9f;
        [SerializeField, Min(1f)] private float trackWidthMeters = 2.1f;
        [SerializeField, Min(0.2f)] private float wheelRadiusMeters = 0.52f;
        [SerializeField, Min(1000f)] private float massKg = 12500f;
        [SerializeField] private Vector3 centerOfMassOffset = new Vector3(0f, -0.35f, 0.2f);

        [Header("Drivetrain")]
        [SerializeField, Min(100f)] private float maxMotorTorqueNm = 9500f;
        [SerializeField, Min(10f)] private float maxSpeedKmh = 80f;
        [SerializeField, Min(5f)] private float reverseMaxSpeedKmh = 22f;
        [SerializeField] private AnimationCurve motorTorqueCurve = CreateDefaultMotorCurve();

        [Header("Braking")]
        [SerializeField, Min(500f)] private float serviceBrakeTorqueNm = 14000f;
        [SerializeField, Min(500f)] private float parkingBrakeTorqueNm = 20000f;
        [SerializeField, Min(0f)] private float retarderTorqueNm = 5000f;

        [Header("Steering & Handling")]
        [SerializeField, Range(10f, 60f)] private float maxSteerAngleDeg = 44f;
        [SerializeField] private AnimationCurve steerSensitivityCurve = CreateDefaultSteerCurve();
        [SerializeField, Min(10f)] private float steerRateDegPerSec = 90f;
        [SerializeField, Min(0f)] private float antiRollStiffness = 18000f;

        [Header("Suspension")]
        [SerializeField, Range(0.05f, 0.6f)] private float suspensionDistance = 0.22f;
        [SerializeField, Min(10000f)] private float springStiffness = 110000f;
        [SerializeField, Min(1000f)] private float damperStiffness = 16000f;

        public string Id => id;
        public string DisplayName => displayName;
        public int Seats => seats;

        public float LengthMeters => lengthMeters;
        public float WidthMeters => widthMeters;
        public float HeightMeters => heightMeters;
        public float WheelbaseMeters => wheelbaseMeters;
        public float TrackWidthMeters => trackWidthMeters;
        public float WheelRadiusMeters => wheelRadiusMeters;
        public float MassKg => massKg;
        public Vector3 CenterOfMassOffset => centerOfMassOffset;

        public float MaxMotorTorqueNm => maxMotorTorqueNm;
        public float MaxSpeedKmh => maxSpeedKmh;
        public float ReverseMaxSpeedKmh => reverseMaxSpeedKmh;
        public AnimationCurve MotorTorqueCurve => motorTorqueCurve;

        public float ServiceBrakeTorqueNm => serviceBrakeTorqueNm;
        public float ParkingBrakeTorqueNm => parkingBrakeTorqueNm;
        public float RetarderTorqueNm => retarderTorqueNm;

        public float MaxSteerAngleDeg => maxSteerAngleDeg;
        public AnimationCurve SteerSensitivityCurve => steerSensitivityCurve;
        public float SteerRateDegPerSec => steerRateDegPerSec;
        public float AntiRollStiffness => antiRollStiffness;

        public float SuspensionDistance => suspensionDistance;
        public float SpringStiffness => springStiffness;
        public float DamperStiffness => damperStiffness;

        public float EvaluateMotorTorqueMultiplier(float speedKmh)
        {
            if (motorTorqueCurve == null || motorTorqueCurve.length == 0 || maxSpeedKmh <= 0f)
            {
                return 1f;
            }

            float normalizedSpeed = Mathf.Clamp01(Mathf.Abs(speedKmh) / maxSpeedKmh);
            return Mathf.Max(0f, motorTorqueCurve.Evaluate(normalizedSpeed));
        }

        public float EvaluateSteerMultiplier(float speedKmh)
        {
            if (steerSensitivityCurve == null || steerSensitivityCurve.length == 0 || maxSpeedKmh <= 0f)
            {
                return 1f;
            }

            float normalizedSpeed = Mathf.Clamp01(Mathf.Abs(speedKmh) / maxSpeedKmh);
            return Mathf.Clamp01(steerSensitivityCurve.Evaluate(normalizedSpeed));
        }

        public bool TryValidate(out string error)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                error = "Bus id is empty.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                error = "Bus displayName is empty.";
                return false;
            }

            if (seats <= 0)
            {
                error = "Bus seats must be greater than 0.";
                return false;
            }

            if (wheelbaseMeters >= lengthMeters)
            {
                error = "Wheelbase must be smaller than bus length.";
                return false;
            }

            if (trackWidthMeters >= widthMeters)
            {
                error = "Track width must be smaller than bus width.";
                return false;
            }

            if (massKg < 1000f)
            {
                error = "Bus mass must be at least 1000 kg.";
                return false;
            }

            if (maxMotorTorqueNm <= 0f || maxSpeedKmh <= 0f || reverseMaxSpeedKmh <= 0f)
            {
                error = "Drivetrain torque and speeds must be positive.";
                return false;
            }

            if (serviceBrakeTorqueNm <= 0f || parkingBrakeTorqueNm < serviceBrakeTorqueNm)
            {
                error = "Service brake must be positive and parking brake must be >= service brake.";
                return false;
            }

            if (maxSteerAngleDeg <= 0f || steerRateDegPerSec <= 0f)
            {
                error = "Steering angle and rate must be positive.";
                return false;
            }

            if (motorTorqueCurve == null || motorTorqueCurve.length == 0)
            {
                error = "Motor torque curve must have at least one key.";
                return false;
            }

            if (steerSensitivityCurve == null || steerSensitivityCurve.length == 0)
            {
                error = "Steer sensitivity curve must have at least one key.";
                return false;
            }

            if (suspensionDistance <= 0f || springStiffness <= 0f || damperStiffness <= 0f)
            {
                error = "Suspension parameters must be positive.";
                return false;
            }

            error = null;
            return true;
        }

        private static AnimationCurve CreateDefaultMotorCurve()
        {
            return new AnimationCurve(
                new Keyframe(0f, 1.0f),
                new Keyframe(0.25f, 0.95f),
                new Keyframe(0.6f, 0.7f),
                new Keyframe(0.9f, 0.35f),
                new Keyframe(1.0f, 0.0f)
            );
        }

        private static AnimationCurve CreateDefaultSteerCurve()
        {
            return new AnimationCurve(
                new Keyframe(0f, 1.0f),
                new Keyframe(0.35f, 0.65f),
                new Keyframe(0.65f, 0.4f),
                new Keyframe(1.0f, 0.25f)
            );
        }
    }
}
