using UnityEngine;

namespace BDSE.Route
{
    /// <summary>
    /// Definition of a single bus stop bay and passenger/schedule expectations.
    /// </summary>
    [CreateAssetMenu(fileName = "Stop_", menuName = "BDSE/Stop Config", order = 1)]
    public sealed class StopConfig : ScriptableObject
    {
        [SerializeField] private string stopId = "stop_01";
        [SerializeField] private string displayName = "Test Stop";
        [SerializeField] private Vector3 baySize = new Vector3(4.2f, 4.0f, 16.0f);
        [SerializeField, Min(0f)] private float scheduledSecondsFromStart = 15f;
        [SerializeField, Min(0)] private int waitingPassengers = 5;
        [SerializeField, Min(0)] private int alightingPassengers;
        [SerializeField] private bool isTerminal;

        public string StopId => stopId;
        public string DisplayName => displayName;
        public Vector3 BaySize => baySize;
        public float ScheduledSecondsFromStart => scheduledSecondsFromStart;
        public int WaitingPassengers => waitingPassengers;
        public int AlightingPassengers => alightingPassengers;
        public bool IsTerminal => isTerminal;

        public bool TryValidate(out string error)
        {
            if (string.IsNullOrWhiteSpace(stopId))
            {
                error = "Stop id is empty.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                error = "Stop displayName is empty.";
                return false;
            }

            if (baySize.x <= 1f || baySize.y <= 1f || baySize.z <= 4f)
            {
                error = "Stop baySize is too small for a bus.";
                return false;
            }

            if (scheduledSecondsFromStart < 0f)
            {
                error = "Stop scheduledSecondsFromStart cannot be negative.";
                return false;
            }

            error = null;
            return true;
        }
    }
}
