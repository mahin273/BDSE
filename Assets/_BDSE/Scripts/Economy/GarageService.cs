using UnityEngine;

namespace BDSE.Economy
{
    /// <summary>
    /// Handles Garage operations: buy, select, refuel, and repair buses against PlayerProfile.
    /// </summary>
    public sealed class GarageService : MonoBehaviour
    {
        [SerializeField] private PlayerProfile playerProfile;
        [SerializeField] private BusCatalogEntry[] catalog;

        public BusCatalogEntry[] Catalog => catalog;

        private void Awake()
        {
            if (playerProfile == null)
            {
                playerProfile = GetComponent<PlayerProfile>();
            }
        }

        public bool CanBuy(BusCatalogEntry entry)
        {
            if (playerProfile == null || entry == null || string.IsNullOrWhiteSpace(entry.id))
            {
                return false;
            }

            if (playerProfile.OwnsBus(entry.id))
            {
                return false;
            }

            return playerProfile.Level >= entry.unlockLevel && playerProfile.Money >= entry.purchasePrice;
        }

        public bool TryBuyBus(BusCatalogEntry entry)
        {
            if (!CanBuy(entry))
            {
                return false;
            }

            if (!playerProfile.TrySpend(entry.purchasePrice))
            {
                return false;
            }

            return playerProfile.AddOwnedBus(entry.id);
        }

        public bool TrySelectBus(string busId)
        {
            return playerProfile != null && playerProfile.SetActiveBus(busId);
        }

        public int CalculateRefuelCost(BusCatalogEntry entry, float currentFuelRatio)
        {
            if (entry == null)
            {
                return 0;
            }

            float missingRatio = 1f - Mathf.Clamp01(currentFuelRatio);
            return Mathf.CeilToInt(missingRatio * entry.tankCapacityLiters * entry.fuelPricePerLiter);
        }

        public bool TryRefuelActiveBus(BusCatalogEntry entry)
        {
            if (playerProfile == null || entry == null)
            {
                return false;
            }

            int cost = CalculateRefuelCost(entry, playerProfile.ActiveBusFuel);
            if (cost <= 0)
            {
                return true;
            }

            if (!playerProfile.TrySpend(cost))
            {
                return false;
            }

            playerProfile.UpdateBusMaintenance(1.0f, playerProfile.ActiveBusCondition);
            return true;
        }

        public int CalculateRepairCost(BusCatalogEntry entry, float currentConditionRatio)
        {
            if (entry == null)
            {
                return 0;
            }

            float missingPercent = (1f - Mathf.Clamp01(currentConditionRatio)) * 100f;
            return Mathf.CeilToInt(missingPercent * entry.repairCostPerPercent);
        }

        public bool TryRepairActiveBus(BusCatalogEntry entry)
        {
            if (playerProfile == null || entry == null)
            {
                return false;
            }

            int cost = CalculateRepairCost(entry, playerProfile.ActiveBusCondition);
            if (cost <= 0)
            {
                return true;
            }

            if (!playerProfile.TrySpend(cost))
            {
                return false;
            }

            playerProfile.UpdateBusMaintenance(playerProfile.ActiveBusFuel, 1.0f);
            return true;
        }
    }
}
