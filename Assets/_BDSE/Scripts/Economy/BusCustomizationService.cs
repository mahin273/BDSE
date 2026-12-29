using BDSE.Economy;
using UnityEngine;

namespace BDSE.Economy
{
    /// <summary>
    /// Handles bus paint color persistence and engine upgrade tiers (0..3) backed by SaveData v3.
    /// </summary>
    public sealed class BusCustomizationService : MonoBehaviour
    {
        private static readonly string[] PresetHexColors = { "#2B6CB0", "#C53030", "#2F855A", "#D69E2E", "#E2E8F0", "#2D3748" };
        private static readonly int[] UpgradeCosts = { 0, 1500, 3200, 6000 };

        [SerializeField] private PlayerProfile playerProfile;

        public static string[] Presets => PresetHexColors;

        public float GetTorqueMultiplier()
        {
            int tier = playerProfile != null ? Mathf.Clamp(playerProfile.Data.engineUpgradeTier, 0, 3) : 0;
            return 1.0f + tier * 0.08f; // up to +24% torque at Tier 3
        }

        public bool SetPaintHex(string hex)
        {
            if (playerProfile == null || string.IsNullOrWhiteSpace(hex))
            {
                return false;
            }

            if (!ColorUtility.TryParseHtmlString(hex, out _))
            {
                return false;
            }

            playerProfile.Data.busPaintHex = hex;
            playerProfile.ApplyTripResult(0, 0);
            return true;
        }

        public int GetNextUpgradeCost()
        {
            if (playerProfile == null) return 0;
            int next = playerProfile.Data.engineUpgradeTier + 1;
            return next < UpgradeCosts.Length ? UpgradeCosts[next] : 0;
        }

        public bool TryBuyNextEngineUpgrade()
        {
            if (playerProfile == null) return false;
            int next = playerProfile.Data.engineUpgradeTier + 1;
            if (next >= UpgradeCosts.Length) return false;
            if (!playerProfile.TrySpend(UpgradeCosts[next])) return false;

            playerProfile.Data.engineUpgradeTier = next;
            playerProfile.ApplyTripResult(0, 0);
            return true;
        }
    }
}
