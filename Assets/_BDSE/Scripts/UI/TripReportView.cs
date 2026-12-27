using BDSE.Route;
using TMPro;
using UnityEngine;

namespace BDSE.UI
{
    /// <summary>
    /// End-of-trip summary panel shown once per completed route.
    /// Hidden during driving so it adds zero overdraw or per-frame work.
    /// </summary>
    public sealed class TripReportView : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;

        public bool IsVisible => panelRoot != null && panelRoot.activeSelf;

        public void Show(TripReportData report)
        {
            if (titleText != null)
            {
                titleText.text = $"Trip Complete: {report.RouteName}";
            }

            if (bodyText != null)
            {
                bodyText.text =
                    $"Score: {report.Score}   |   Comfort: {report.Comfort:F0}%\n" +
                    $"Passengers: {report.Boarded} boarded / {report.Alighted} alighted\n" +
                    $"Time: {report.ElapsedSeconds:F1} s\n\n" +
                    $"Base Pay: +{report.BasePay}\n" +
                    $"Fares: +{report.Fares}\n" +
                    $"Tips: +{report.Tips}\n" +
                    $"Fuel: -{report.FuelCost}\n" +
                    $"Net Income: {(report.NetIncome >= 0 ? "+" : "")}{report.NetIncome}\n" +
                    $"Reputation: +{report.ReputationDelta}\n" +
                    $"Balance: {report.TotalMoneyAfter}";
            }

            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
            }
        }

        public void Hide()
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }
    }
}
