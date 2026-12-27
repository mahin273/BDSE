using BDSE.Vehicle;
using UnityEngine;

namespace BDSE.Traffic
{
    /// <summary>
    /// Trigger line paired with a TrafficLightController. Reports red-light crossings to TrafficViolationDetector.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class RedLightSensor : MonoBehaviour
    {
        [SerializeField] private TrafficLightController trafficLight;
        [SerializeField] private TrafficViolationDetector detector;

        private void Awake()
        {
            var col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (trafficLight == null || detector == null)
            {
                return;
            }

            if (trafficLight.State != TrafficLightState.Red)
            {
                return;
            }

            if (other.GetComponentInParent<BusController>() != null)
            {
                detector.ReportRedLightCrossing();
            }
        }
    }
}
