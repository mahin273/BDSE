using BDSE.Economy;
using BDSE.Route;
using TMPro;
using UnityEngine;

namespace BDSE.UI
{
    /// <summary>
    /// Renders available routes with distance, base pay, required level, and lock status.
    /// </summary>
    public sealed class RouteListView : MonoBehaviour
    {
        [SerializeField] private RouteConfig[] routes;
        [SerializeField] private PlayerProfile playerProfile;
        [SerializeField] private TMP_Text listText;

        private void OnEnable()
        {
            Refresh();
        }

        public void Refresh()
        {
            if (listText == null)
            {
                return;
            }

            if (routes == null || routes.Length == 0)
            {
                listText.text = "No routes configured.";
                return;
            }

            int level = playerProfile != null ? playerProfile.Level : 1;
            System.Text.StringBuilder sb = new System.Text.StringBuilder(256);

            for (int i = 0; i < routes.Length; i++)
            {
                RouteConfig r = routes[i];
                if (r == null)
                {
                    continue;
                }

                bool unlocked = level >= r.MinLevel;
                string status = unlocked ? "READY" : $"LOCKED (Lv.{r.MinLevel})";
                sb.Append(r.DisplayName)
                  .Append("  |  ")
                  .Append(r.LengthKm.ToString("F2"))
                  .Append(" km  |  Pay: ")
                  .Append(r.BasePay)
                  .Append("  |  ")
                  .Append(status)
                  .Append('\n');
            }

            listText.text = sb.ToString();
        }
    }
}
