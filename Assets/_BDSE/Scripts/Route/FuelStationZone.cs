using System;
using BDSE.Economy;
using BDSE.Vehicle;
using UnityEngine;

namespace BDSE.Route
{
    /// <summary>
    /// Interactive road fuel station trigger bay. Refuels the bus when stopped or on request
    /// and deducts the fuel cost through PlayerProfile.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class FuelStationZone : MonoBehaviour
    {
        [SerializeField] private float pricePerLiter = 1.6f;
        [SerializeField] private float tankLiters = 260f;
        [SerializeField] private PlayerProfile playerProfile;

        private BusConditionTracker _busInside;
        public bool IsBusInside => _busInside != null;

        public event Action<int> OnRefueled;

        private void Awake()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            var cond = other.GetComponentInParent<BusConditionTracker>();
            if (cond != null)
            {
                _busInside = cond;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            var cond = other.GetComponentInParent<BusConditionTracker>();
            if (cond == _busInside)
            {
                _busInside = null;
            }
        }

        public bool TryRefuelCurrentBus(out int cost)
        {
            cost = 0;
            if (_busInside == null)
            {
                return false;
            }

            float missing = 1f - Mathf.Clamp01(_busInside.FuelRatio);
            cost = Mathf.CeilToInt(missing * tankLiters * pricePerLiter);
            if (cost > 0 && playerProfile != null && !playerProfile.TrySpend(cost))
            {
                return false;
            }

            _busInside.RefuelFull();
            if (playerProfile != null)
            {
                playerProfile.UpdateBusMaintenance(1f, _busInside.ConditionRatio);
            }

            OnRefueled?.Invoke(cost);
            return true;
        }
    }
}
