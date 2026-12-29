using BDSE.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BDSE.UI
{
    /// <summary>
    /// Interactive Europe map view plotting all 30 cities across packs p1-p10 using real lat/lon projection.
    /// Allows inspecting region/route details and launching World_BerlinDresden (or fallback driving scene).
    /// </summary>
    public sealed class EuropeMapView : MonoBehaviour
    {
        public readonly struct CityPin
        {
            public readonly string Name;
            public readonly string PackId;
            public readonly float Lat;
            public readonly float Lon;
            public readonly int MinLevel;
            public readonly string SceneName;

            public CityPin(string name, string packId, float lat, float lon, int minLevel, string sceneName)
            {
                Name = name;
                PackId = packId;
                Lat = lat;
                Lon = lon;
                MinLevel = minLevel;
                SceneName = sceneName;
            }
        }

        // Geographic bounds of plotted Europe (covers Lisbon/Dublin -> Athens/Stockholm)
        private const float MinLat = 36.5f;
        private const float MaxLat = 61.5f;
        private const float MinLon = -10.5f;
        private const float MaxLon = 26.5f;

        public static readonly CityPin[] Cities =
        {
            // p1 Central (playable Autobahn!)
            new CityPin("Berlin",     "p1",  52.52f, 13.40f, 1, "World_BerlinDresden"),
            new CityPin("Dresden",    "p1",  51.05f, 13.74f, 1, "World_BerlinDresden"),
            new CityPin("Prague",     "p1",  50.08f, 14.44f, 3, "World_BerlinDresden"),
            // p2 Danube
            new CityPin("Vienna",     "p2",  48.21f, 16.37f, 3, "TestTrack"),
            new CityPin("Bratislava", "p2",  48.15f, 17.11f, 3, "TestTrack"),
            new CityPin("Budapest",   "p2",  47.50f, 19.04f, 3, "TestTrack"),
            // p3 West
            new CityPin("Amsterdam",  "p3",  52.37f,  4.90f, 3, "TestTrack"),
            new CityPin("Brussels",   "p3",  50.85f,  4.35f, 3, "TestTrack"),
            new CityPin("Cologne",    "p3",  50.94f,  6.96f, 3, "TestTrack"),
            // p4 France
            new CityPin("Paris",      "p4",  48.86f,  2.35f, 4, "TestTrack"),
            new CityPin("Lyon",       "p4",  45.76f,  4.84f, 4, "TestTrack"),
            new CityPin("Marseille",  "p4",  43.30f,  5.37f, 4, "TestTrack"),
            // p5 Alps & Italy
            new CityPin("Munich",     "p5",  48.14f, 11.58f, 4, "TestTrack"),
            new CityPin("Innsbruck",  "p5",  47.26f, 11.39f, 4, "TestTrack"),
            new CityPin("Milan",      "p5",  45.46f,  9.19f, 4, "TestTrack"),
            // p6 East
            new CityPin("Warsaw",     "p6",  52.23f, 21.01f, 4, "TestTrack"),
            new CityPin("Krakow",     "p6",  50.06f, 19.94f, 4, "TestTrack"),
            new CityPin("Brno",       "p6",  49.20f, 16.61f, 4, "TestTrack"),
            // p7 Iberia
            new CityPin("Madrid",     "p7",  40.42f, -3.70f, 4, "TestTrack"),
            new CityPin("Barcelona",  "p7",  41.39f,  2.17f, 4, "TestTrack"),
            new CityPin("Lisbon",     "p7",  38.72f, -9.14f, 4, "TestTrack"),
            // p8 UK & Ireland
            new CityPin("London",     "p8",  51.51f, -0.13f, 4, "TestTrack"),
            new CityPin("Manchester", "p8",  53.48f, -2.24f, 4, "TestTrack"),
            new CityPin("Dublin",     "p8",  53.35f, -6.26f, 4, "TestTrack"),
            // p9 Scandinavia
            new CityPin("Copenhagen", "p9",  55.68f, 12.57f, 5, "TestTrack"),
            new CityPin("Stockholm",  "p9",  59.33f, 18.07f, 5, "TestTrack"),
            new CityPin("Oslo",       "p9",  59.91f, 10.75f, 5, "TestTrack"),
            // p10 Balkans & Greece
            new CityPin("Zagreb",     "p10", 45.81f, 15.98f, 5, "TestTrack"),
            new CityPin("Belgrade",   "p10", 44.79f, 20.45f, 5, "TestTrack"),
            new CityPin("Athens",     "p10", 37.98f, 23.73f, 5, "TestTrack"),
        };

        // City index pairs forming connected European highway network
        public static readonly int[,] Connections =
        {
            {0, 1}, {1, 2},          // p1 Berlin-Dresden-Prague
            {2, 17}, {17, 3},        // Prague-Brno-Vienna
            {3, 4}, {4, 5},          // p2 Vienna-Bratislava-Budapest
            {0, 8}, {8, 6}, {8, 7},  // Berlin-Cologne-Amsterdam-Brussels
            {7, 9}, {9, 10}, {10, 11}, // Brussels-Paris-Lyon-Marseille
            {1, 12}, {12, 13}, {13, 14}, // Dresden-Munich-Innsbruck-Milan
            {0, 15}, {15, 16}, {16, 17}, // Berlin-Warsaw-Krakow-Brno
            {10, 19}, {19, 18}, {18, 20}, // Lyon-Barcelona-Madrid-Lisbon
            {7, 21}, {21, 22}, {22, 23}, // Brussels-London-Manchester-Dublin
            {0, 24}, {24, 25}, {24, 26}, // Berlin-Copenhagen-Stockholm/Oslo
            {3, 27}, {27, 28}, {28, 29}, // Vienna-Zagreb-Belgrade-Athens
        };

        [SerializeField] private PlayerProfile playerProfile;
        [SerializeField] private TMP_Text selectedCityText;
        [SerializeField] private Button launchButton;
        [SerializeField] private TMP_Text launchButtonLabel;

        private int _selectedIndex;

        public int SelectedCityIndex => _selectedIndex;

        public static Vector2 ProjectToNormalized(float lat, float lon)
        {
            float u = Mathf.InverseLerp(MinLon, MaxLon, lon);
            float v = Mathf.InverseLerp(MinLat, MaxLat, lat);
            return new Vector2(u, v);
        }

        private void Start()
        {
            SelectCity(0); // Berlin (playable Autobahn)
        }

        public void SelectCity(int index)
        {
            if (index < 0 || index >= Cities.Length) return;
            _selectedIndex = index;
            CityPin c = Cities[index];
            bool isPlayable3D = c.SceneName == "World_BerlinDresden";
            int playerLv = playerProfile != null ? playerProfile.Level : 1;
            string status = isPlayable3D
                ? "PLAYABLE 10 KM AUTOBAHN"
                : (playerLv >= c.MinLevel ? "PACK DATA READY (preview on TestTrack)" : $"LOCKED PACK ({c.PackId.ToUpperInvariant()}, Lv.{c.MinLevel})");

            if (selectedCityText != null)
            {
                selectedCityText.text = $"{c.Name}  ({c.PackId.ToUpperInvariant()})   |   {c.Lat:F2}N, {c.Lon:F2}E   |   {status}";
            }

            if (launchButtonLabel != null)
            {
                launchButtonLabel.text = isPlayable3D ? "DRIVE BERLIN-DRESDEN (10 KM)" : "OPEN TEST TRACK";
            }
        }

        public void OnLaunchSelectedClicked()
        {
            CityPin c = Cities[Mathf.Clamp(_selectedIndex, 0, Cities.Length - 1)];
            SceneManager.LoadScene(c.SceneName);
        }
    }
}
