using BDSE.Economy;
using BDSE.Passenger;
using BDSE.UI;
using BDSE.Vehicle;
using UnityEngine;

namespace BDSE.Route
{
    /// <summary>
    /// Orchestrates trip start, route completion reward calculation, save persistence, and restart.
    /// </summary>
    public sealed class TripController : MonoBehaviour
    {
        [Header("Systems")]
        [SerializeField] private RouteManager routeManager;
        [SerializeField] private PassengerManager passengerManager;
        [SerializeField] private TripScoreTracker scoreTracker;
        [SerializeField] private PlayerProfile playerProfile;
        [SerializeField] private BusController busController;
        [SerializeField] private BusDoorController doorController;
        [SerializeField] private TripReportView reportView;

        [Header("Spawn")]
        [SerializeField] private Vector3 spawnPosition = new Vector3(0f, 0.05f, -6f);
        [SerializeField] private Vector3 spawnEuler = Vector3.zero;

        private bool _tripCompleted;

        public bool IsTripCompleted => _tripCompleted;
        public TripReportData LastReport { get; private set; }

        private void OnEnable()
        {
            if (routeManager != null)
            {
                routeManager.OnRouteCompleted += HandleRouteCompleted;
            }
        }

        private void OnDisable()
        {
            if (routeManager != null)
            {
                routeManager.OnRouteCompleted -= HandleRouteCompleted;
            }
        }

        private void Start()
        {
            if (reportView != null)
            {
                reportView.Hide();
            }
        }

        public void RestartTrip()
        {
            _tripCompleted = false;

            if (reportView != null)
            {
                reportView.Hide();
            }

            if (busController != null)
            {
                Rigidbody rb = busController.GetComponent<Rigidbody>();
                Quaternion rot = Quaternion.Euler(spawnEuler);
                if (rb != null)
                {
                    rb.position = spawnPosition;
                    rb.rotation = rot;
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                    rb.WakeUp();
                }

                busController.transform.SetPositionAndRotation(spawnPosition, rot);
                Physics.SyncTransforms();
                busController.TrySetGear(GearMode.Drive);
                busController.SetParkingBrake(false);
                busController.SetRetarder(false);
                busController.SetPedals(0f, 0f, 0f);
            }

            if (doorController != null)
            {
                doorController.CloseAllDoors();
            }

            if (routeManager != null)
            {
                routeManager.ResetRoute();
            }

            if (passengerManager != null)
            {
                passengerManager.ResetPassengers();
            }

            if (scoreTracker != null)
            {
                scoreTracker.ResetTrip();
            }
        }

        private void HandleRouteCompleted()
        {
            if (_tripCompleted)
            {
                return;
            }

            _tripCompleted = true;

            if (scoreTracker != null)
            {
                scoreTracker.SetTripActive(false);
            }

            if (doorController != null)
            {
                doorController.CloseAllDoors();
            }

            if (busController != null)
            {
                busController.SetParkingBrake(true);
                busController.SetPedals(0f, 0f, 0f);
            }

            RouteConfig route = routeManager != null ? routeManager.RouteConfig : null;
            string routeName = route != null ? route.DisplayName : "Unknown Route";
            int basePay = route != null ? route.BasePay : 0;
            int fuelCost = route != null ? route.FuelCost : 0;
            int fareEach = route != null ? route.FarePerPassenger : 10;

            int boarded = passengerManager != null ? passengerManager.TotalBoarded : 0;
            int alighted = passengerManager != null ? passengerManager.TotalAlighted : 0;
            int score = scoreTracker != null ? scoreTracker.Score : 0;
            float comfort = scoreTracker != null ? scoreTracker.Comfort : 100f;
            float elapsed = scoreTracker != null ? scoreTracker.TripElapsedSeconds : 0f;

            int fares = boarded * fareEach;
            int tips = comfort >= 80f
                ? Mathf.RoundToInt(fares * 0.25f)
                : (comfort >= 60f ? Mathf.RoundToInt(fares * 0.10f) : 0);
            int netIncome = basePay + fares + tips - fuelCost;
            int repDelta = Mathf.Max(0, Mathf.RoundToInt(score * 0.2f));

            int moneyAfter = playerProfile != null ? playerProfile.Money : 0;
            if (playerProfile != null)
            {
                playerProfile.ApplyTripResult(netIncome, repDelta);
                moneyAfter = playerProfile.Money;
            }

            LastReport = new TripReportData(
                routeName,
                elapsed,
                score,
                comfort,
                boarded,
                alighted,
                basePay,
                fares,
                tips,
                fuelCost,
                netIncome,
                repDelta,
                moneyAfter
            );

            if (reportView != null)
            {
                reportView.Show(LastReport);
            }
        }
    }
}
