using BDSE.Streaming;
using UnityEngine;

namespace BDSE.Traffic
{
    /// <summary>
    /// Computes target AI traffic density (1..15) from time of day matching rush hours vs quiet nights.
    /// Zero allocations in Update.
    /// </summary>
    public sealed class TrafficScheduleController : MonoBehaviour
    {
        [SerializeField] private WeatherDayNightController weatherController;
        [SerializeField, Range(0, 15)] private int nightCount = 4;
        [SerializeField, Range(0, 15)] private int daytimeCount = 10;
        [SerializeField, Range(0, 15)] private int rushHourCount = 15;

        public int RecommendedActiveCount => ComputeTargetCount(weatherController != null ? weatherController.TimeOfDayHours : 12f);

        public int ComputeTargetCount(float hourOfDay)
        {
            float h = Mathf.Repeat(hourOfDay, 24f);
            if ((h >= 7f && h <= 9.5f) || (h >= 16.5f && h <= 19.5f))
            {
                return rushHourCount;
            }

            if (h < 6f || h >= 21f)
            {
                return nightCount;
            }

            return daytimeCount;
        }
    }
}
