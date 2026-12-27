using UnityEngine;

namespace BDSE.Route
{
    /// <summary>
    /// Definition of a playable bus route containing ordered stops and reward data.
    /// </summary>
    [CreateAssetMenu(fileName = "Route_", menuName = "BDSE/Route Config", order = 2)]
    public sealed class RouteConfig : ScriptableObject
    {
        [SerializeField] private string routeId = "p1_test_loop";
        [SerializeField] private string displayName = "Test 3-Stop Run";
        [SerializeField, Min(1)] private int pack = 1;
        [SerializeField, Min(0.05f)] private float lengthKm = 0.22f;
        [SerializeField, Min(1)] private int minLevel = 1;
        [SerializeField, Min(0)] private int basePay = 120;
        [SerializeField, Min(0)] private int fuelCost = 20;
        [SerializeField, Min(0)] private int farePerPassenger = 10;
        [SerializeField] private StopConfig[] stops;

        public string RouteId => routeId;
        public string DisplayName => displayName;
        public int Pack => pack;
        public float LengthKm => lengthKm;
        public int MinLevel => minLevel;
        public int BasePay => basePay;
        public int FuelCost => fuelCost;
        public int FarePerPassenger => farePerPassenger;
        public StopConfig[] Stops => stops;

        public bool TryValidate(out string error)
        {
            if (string.IsNullOrWhiteSpace(routeId))
            {
                error = "Route id is empty.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                error = "Route displayName is empty.";
                return false;
            }

            if (stops == null || stops.Length < 2)
            {
                error = "Route must have at least 2 stops.";
                return false;
            }

            float prevTime = -1f;
            for (int i = 0; i < stops.Length; i++)
            {
                StopConfig stop = stops[i];
                if (stop == null)
                {
                    error = $"Route stop at index {i} is null.";
                    return false;
                }

                if (!stop.TryValidate(out string stopError))
                {
                    error = $"Stop[{i}] ({stop.name}): {stopError}";
                    return false;
                }

                if (stop.ScheduledSecondsFromStart < prevTime)
                {
                    error = $"Stop[{i}] ({stop.StopId}) scheduled time is earlier than previous stop.";
                    return false;
                }

                prevTime = stop.ScheduledSecondsFromStart;
            }

            error = null;
            return true;
        }
    }
}
