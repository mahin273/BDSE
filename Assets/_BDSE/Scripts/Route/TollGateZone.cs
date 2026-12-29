using System;
using BDSE.Economy;
using BDSE.Vehicle;
using UnityEngine;

namespace BDSE.Route
{
    /// <summary>
    /// Highway toll booth trigger charging a one-time fee per passage.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class TollGateZone : MonoBehaviour
    {
        [SerializeField, Min(0)] private int tollAmount = 25;
        [SerializeField] private PlayerProfile playerProfile;

        private bool _chargedThisPass;

        public int TollAmount => tollAmount;
        public bool ChargedThisPass => _chargedThisPass;

        public event Action<int> OnTollCharged;

        private void Awake()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_chargedThisPass || other.GetComponentInParent<BusController>() == null)
            {
                return;
            }

            _chargedThisPass = true;
            if (playerProfile != null && tollAmount > 0)
            {
                playerProfile.TrySpend(tollAmount);
            }

            OnTollCharged?.Invoke(tollAmount);
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<BusController>() != null)
            {
                _chargedThisPass = false;
            }
        }
    }
}
