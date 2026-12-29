using UnityEngine;

namespace BDSE.Vehicle
{
    /// <summary>
    /// Animates cockpit analog gauge needles (speed, RPM, fuel) and warning indicator meshes.
    /// Zero allocations in Update.
    /// </summary>
    public sealed class DashboardGaugeController : MonoBehaviour
    {
        [Header("Sources")]
        [SerializeField] private BusController busController;
        [SerializeField] private BusConditionTracker conditionTracker;
        [SerializeField] private BusDoorController doorController;

        [Header("Needles")]
        [SerializeField] private Transform speedNeedle;
        [SerializeField] private Transform rpmNeedle;
        [SerializeField] private Transform fuelNeedle;
        [SerializeField] private Vector3 needleAxis = Vector3.forward;

        [Header("Angle Ranges")]
        [SerializeField] private float minAngle = 125f;
        [SerializeField] private float maxAngle = -125f;
        [SerializeField] private float maxDisplaySpeedKmh = 120f;
        [SerializeField, Min(1f)] private float smoothSpeed = 10f;

        [Header("Warning Lamps")]
        [SerializeField] private GameObject parkingBrakeLamp;
        [SerializeField] private GameObject doorOpenLamp;
        [SerializeField] private GameObject lowFuelLamp;
        [SerializeField, Range(0.05f, 0.3f)] private float lowFuelThreshold = 0.15f;

        private float _curSpeedT;
        private float _curRpmT;
        private float _curFuelT = 1f;

        private void Awake()
        {
            if (busController == null) busController = GetComponentInParent<BusController>();
            if (conditionTracker == null) conditionTracker = GetComponentInParent<BusConditionTracker>();
            if (doorController == null) doorController = GetComponentInParent<BusDoorController>();
        }

        private void Update()
        {
            float lerpT = 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime);

            float targetSpeedT = busController != null && maxDisplaySpeedKmh > 0.01f
                ? Mathf.Clamp01(busController.SpeedKmh / maxDisplaySpeedKmh)
                : 0f;
            float targetRpmT = busController != null
                ? Mathf.Clamp01(0.18f + (busController.ThrottleInput * 0.52f) + (targetSpeedT * 0.3f))
                : 0.18f;
            float targetFuelT = conditionTracker != null ? Mathf.Clamp01(conditionTracker.FuelRatio) : 1f;

            _curSpeedT = Mathf.Lerp(_curSpeedT, targetSpeedT, lerpT);
            _curRpmT = Mathf.Lerp(_curRpmT, targetRpmT, lerpT);
            _curFuelT = Mathf.Lerp(_curFuelT, targetFuelT, lerpT);

            SetNeedle(speedNeedle, _curSpeedT);
            SetNeedle(rpmNeedle, _curRpmT);
            SetNeedle(fuelNeedle, _curFuelT);

            if (parkingBrakeLamp != null && busController != null)
            {
                parkingBrakeLamp.SetActive(busController.ParkingBrakeEngaged);
            }

            if (doorOpenLamp != null && doorController != null)
            {
                doorOpenLamp.SetActive(doorController.AnyDoorOpen);
            }

            if (lowFuelLamp != null && conditionTracker != null)
            {
                lowFuelLamp.SetActive(conditionTracker.FuelRatio <= lowFuelThreshold);
            }
        }

        private void SetNeedle(Transform t, float normalized)
        {
            if (t == null)
            {
                return;
            }

            float angle = Mathf.Lerp(minAngle, maxAngle, normalized);
            t.localRotation = Quaternion.AngleAxis(angle, needleAxis);
        }
    }
}
