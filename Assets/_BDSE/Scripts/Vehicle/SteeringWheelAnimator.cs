using UnityEngine;

namespace BDSE.Vehicle
{
    /// <summary>
    /// Smoothly rotates a cockpit steering wheel transform from BusController.CurrentSteerAngle.
    /// Zero allocations in Update.
    /// </summary>
    public sealed class SteeringWheelAnimator : MonoBehaviour
    {
        [SerializeField] private BusController busController;
        [SerializeField] private Transform wheelTransform;
        [SerializeField] private Vector3 localRotationAxis = Vector3.forward;
        [SerializeField, Range(90f, 540f)] private float maxVisualTurnDegrees = 420f;
        [SerializeField, Min(1f)] private float smoothSpeed = 12f;

        private Quaternion _neutralLocalRotation;
        private float _currentVisualAngle;

        private void Awake()
        {
            if (busController == null) busController = GetComponentInParent<BusController>();
            if (wheelTransform != null)
            {
                _neutralLocalRotation = wheelTransform.localRotation;
            }
        }

        private void Update()
        {
            if (busController == null || wheelTransform == null || busController.Config == null)
            {
                return;
            }

            float maxSteer = Mathf.Max(1f, busController.Config.MaxSteerAngleDeg);
            float normalized = Mathf.Clamp(busController.CurrentSteerAngle / maxSteer, -1f, 1f);
            float targetAngle = -normalized * maxVisualTurnDegrees;

            float t = 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime);
            _currentVisualAngle = Mathf.Lerp(_currentVisualAngle, targetAngle, t);
            wheelTransform.localRotation = _neutralLocalRotation * Quaternion.AngleAxis(_currentVisualAngle, localRotationAxis);
        }
    }
}
