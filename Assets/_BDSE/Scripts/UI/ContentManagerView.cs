using System.IO;
using System.Text;
using BDSE.Content;
using BDSE.Economy;
using TMPro;
using UnityEngine;

namespace BDSE.UI
{
    /// <summary>
    /// Displays European region content packs (p1-p6), installation status, and delete actions.
    /// Reuses a single StringBuilder to avoid repeated temporary allocations on Refresh.
    /// </summary>
    public sealed class ContentManagerView : MonoBehaviour
    {
        private static readonly string[] PackIds = { "p1", "p2", "p3", "p4", "p5", "p6", "p7", "p8", "p9", "p10" };
        private static readonly string[] PackNames =
        {
            "Central (Berlin, Dresden, Prague)",
            "Danube (Vienna, Bratislava, Budapest)",
            "West (Amsterdam, Brussels, Cologne)",
            "France (Paris, Lyon, Marseille)",
            "Alps & Italy (Munich, Innsbruck, Milan)",
            "East (Warsaw, Krakow, Brno)",
            "Iberia (Madrid, Barcelona, Lisbon)",
            "UK & Ireland (London, Manchester, Dublin)",
            "Scandinavia (Copenhagen, Stockholm, Oslo)",
            "Balkans & Greece (Zagreb, Belgrade, Athens)"
        };

        [SerializeField] private PlayerProfile playerProfile;
        [SerializeField] private TMP_Text listText;
        [SerializeField] private TMP_Text statusText;

        private readonly StringBuilder _sb = new StringBuilder(512);
        private ContentPackInstaller _installer;
        private int _selectedIndex;

        public int SelectedIndex => _selectedIndex;

        private void EnsureInstaller()
        {
            if (_installer == null)
            {
                _installer = new ContentPackInstaller(Path.Combine(Application.persistentDataPath, "packs"));
            }
        }

        public void SetInstallerForTests(ContentPackInstaller installer)
        {
            _installer = installer;
        }

        public void Refresh()
        {
            EnsureInstaller();
            if (listText == null)
            {
                return;
            }

            _sb.Clear();
            for (int i = 0; i < PackIds.Length; i++)
            {
                string id = PackIds[i];
                bool installed = (id == "p1") || _installer.IsPackInstalled(id);
                string marker = (i == _selectedIndex) ? "> " : "  ";
                string state = id == "p1"
                    ? "BUILT-IN"
                    : (installed ? "INSTALLED" : "NOT INSTALLED");

                _sb.Append(marker)
                   .Append(id.ToUpperInvariant())
                   .Append("  |  ")
                   .Append(PackNames[i])
                   .Append("  |  ")
                   .Append(state)
                   .Append('\n');
            }

            listText.text = _sb.ToString();
        }

        public void SelectNextPack()
        {
            _selectedIndex = (_selectedIndex + 1) % PackIds.Length;
            Refresh();
        }

        public void OnDeleteSelectedPackClicked()
        {
            EnsureInstaller();
            string id = PackIds[_selectedIndex];
            if (id == "p1")
            {
                SetStatus("p1 (Central) is the starter pack and cannot be deleted.");
                return;
            }

            bool deleted = _installer.DeletePack(id);
            SetStatus(deleted ? $"Deleted pack {id.ToUpperInvariant()}." : $"Pack {id.ToUpperInvariant()} is not installed.");
            Refresh();
        }

        private void SetStatus(string msg)
        {
            if (statusText != null)
            {
                statusText.text = msg;
            }
        }
    }
}
