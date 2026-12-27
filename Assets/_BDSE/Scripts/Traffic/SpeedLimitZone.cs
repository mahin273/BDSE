using BDSE.Vehicle;
using UnityEngine;

namespace BDSE.Traffic
{
    /// <summary>
    /// Trigger volume that updates the active speed limit on TrafficViolationDetector when a bus enters.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class SpeedLimitZone : MonoBehaviour
    {
        [SerializeField, Min(10f)] private float speedLimitKmh = 50f;
        [SerializeField] private TrafficViolationDetector detector;

        public float SpeedLimitKmh => speedLimitKmh;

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
            if (detector == null)
            {
                return;
            }

            if (other.GetComponentInParent<BusController>() != null)
            {
                detector.SetSpeedLimit(speedLimitKmh);
            }
        }
    }
}
