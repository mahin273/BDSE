using BDSE.Vehicle;
using UnityEngine;

namespace BDSE.Economy
{
    /// <summary>
    /// Catalog metadata for a purchasable/serviceable fictional bus in the Garage.
    /// </summary>
    [CreateAssetMenu(fileName = "Catalog_", menuName = "BDSE/Economy/Bus Catalog Entry")]
    public sealed class BusCatalogEntry : ScriptableObject
    {
        public string id = "C2";
        public string displayName = "City Standard 12m";
        public string busClass = "City";
        [Min(1)] public int seats = 40;
        [Range(1, 5)] public int unlockLevel = 1;
        [Min(0)] public int purchasePrice = 5000;
        [Min(10f)] public float tankCapacityLiters = 260f;
        [Min(0f)] public float fuelPricePerLiter = 1.6f;
        [Min(0f)] public float repairCostPerPercent = 12f;
        public BusConfig busConfig;
    }
}
