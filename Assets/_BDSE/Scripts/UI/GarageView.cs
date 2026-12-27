using System.Text;
using BDSE.Economy;
using TMPro;
using UnityEngine;

namespace BDSE.UI
{
    /// <summary>
    /// Renders the Garage catalog, active bus maintenance state, and forwards actions to GarageService.
    /// Reuses a single StringBuilder to avoid repeated temporary allocations on Refresh.
    /// </summary>
    public sealed class GarageView : MonoBehaviour
    {
        [Header("Services")]
        [SerializeField] private PlayerProfile playerProfile;
        [SerializeField] private GarageService garageService;

        [Header("Labels")]
        [SerializeField] private TMP_Text activeBusText;
        [SerializeField] private TMP_Text catalogText;
        [SerializeField] private TMP_Text statusMessageText;

        private readonly StringBuilder _sb = new StringBuilder(512);
        private int _selectedIndex;

        public int SelectedIndex => _selectedIndex;

        public void Refresh()
        {
            if (playerProfile == null || garageService == null)
            {
                return;
            }

            BusCatalogEntry activeEntry = FindEntry(playerProfile.ActiveBusId);

            if (activeBusText != null)
            {
                int fuelPct = Mathf.RoundToInt(playerProfile.ActiveBusFuel * 100f);
                int condPct = Mathf.RoundToInt(playerProfile.ActiveBusCondition * 100f);
                int refuelCost = activeEntry != null ? garageService.CalculateRefuelCost(activeEntry, playerProfile.ActiveBusFuel) : 0;
                int repairCost = activeEntry != null ? garageService.CalculateRepairCost(activeEntry, playerProfile.ActiveBusCondition) : 0;
                string activeName = activeEntry != null ? activeEntry.displayName : playerProfile.ActiveBusId;

                activeBusText.text =
                    $"Active: {playerProfile.ActiveBusId} ({activeName})\n" +
                    $"Fuel: {fuelPct}%  (Refuel: {refuelCost})   |   Cond: {condPct}%  (Repair: {repairCost})";
            }

            if (catalogText != null)
            {
                _sb.Clear();
                BusCatalogEntry[] catalog = garageService.Catalog;
                if (catalog != null)
                {
                    for (int i = 0; i < catalog.Length; i++)
                    {
                        BusCatalogEntry entry = catalog[i];
                        if (entry == null) continue;

                        string marker = (i == _selectedIndex) ? "> " : "  ";
                        string status;
                        if (string.Equals(playerProfile.ActiveBusId, entry.id, System.StringComparison.Ordinal))
                        {
                            status = "ACTIVE";
                        }
                        else if (playerProfile.OwnsBus(entry.id))
                        {
                            status = "OWNED";
                        }
                        else if (playerProfile.Level < entry.unlockLevel)
                        {
                            status = $"LOCKED (Lv.{entry.unlockLevel})";
                        }
                        else
                        {
                            status = $"BUY ({entry.purchasePrice})";
                        }

                        _sb.Append(marker)
                           .Append(entry.id)
                           .Append("  |  ")
                           .Append(entry.displayName)
                           .Append("  |  ")
                           .Append(entry.seats)
                           .Append(" seats  |  ")
                           .Append(status)
                           .Append('\n');
                    }
                }

                catalogText.text = _sb.ToString();
            }
        }

        public void SelectNextCatalogEntry()
        {
            if (garageService == null || garageService.Catalog == null || garageService.Catalog.Length == 0)
            {
                return;
            }

            _selectedIndex = (_selectedIndex + 1) % garageService.Catalog.Length;
            Refresh();
        }

        public void OnBuyOrSelectClicked()
        {
            if (garageService == null || playerProfile == null || garageService.Catalog == null || garageService.Catalog.Length == 0)
            {
                return;
            }

            BusCatalogEntry entry = garageService.Catalog[Mathf.Clamp(_selectedIndex, 0, garageService.Catalog.Length - 1)];
            if (entry == null)
            {
                return;
            }

            if (playerProfile.OwnsBus(entry.id))
            {
                bool ok = garageService.TrySelectBus(entry.id);
                SetStatus(ok ? $"Selected {entry.id}." : "Unable to select bus.");
            }
            else if (garageService.TryBuyBus(entry))
            {
                garageService.TrySelectBus(entry.id);
                SetStatus($"Purchased & selected {entry.id}.");
            }
            else if (playerProfile.Level < entry.unlockLevel)
            {
                SetStatus($"Requires Level {entry.unlockLevel}.");
            }
            else
            {
                SetStatus($"Need {entry.purchasePrice} balance.");
            }

            Refresh();
        }

        public void OnRefuelClicked()
        {
            BusCatalogEntry active = playerProfile != null ? FindEntry(playerProfile.ActiveBusId) : null;
            if (active == null || garageService == null)
            {
                return;
            }

            bool ok = garageService.TryRefuelActiveBus(active);
            SetStatus(ok ? "Tank refueled to 100%." : "Insufficient balance to refuel.");
            Refresh();
        }

        public void OnRepairClicked()
        {
            BusCatalogEntry active = playerProfile != null ? FindEntry(playerProfile.ActiveBusId) : null;
            if (active == null || garageService == null)
            {
                return;
            }

            bool ok = garageService.TryRepairActiveBus(active);
            SetStatus(ok ? "Bus repaired to 100%." : "Insufficient balance to repair.");
            Refresh();
        }

        private BusCatalogEntry FindEntry(string busId)
        {
            if (garageService == null || garageService.Catalog == null || string.IsNullOrEmpty(busId))
            {
                return null;
            }

            for (int i = 0; i < garageService.Catalog.Length; i++)
            {
                BusCatalogEntry e = garageService.Catalog[i];
                if (e != null && string.Equals(e.id, busId, System.StringComparison.Ordinal))
                {
                    return e;
                }
            }

            return null;
        }

        private void SetStatus(string msg)
        {
            if (statusMessageText != null)
            {
                statusMessageText.text = msg;
            }
        }
    }
}
