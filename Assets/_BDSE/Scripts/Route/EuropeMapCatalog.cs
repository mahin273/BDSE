namespace BDSE.Route
{
    /// <summary>
    /// Complete whole-Europe region catalog (p1-p10, 30 major cities, ~1:19 compressed scale).
    /// Packs p1-p6 match docs/BDSE.md §7; p7-p10 cover the rest of Europe.
    /// </summary>
    public static class EuropeMapCatalog
    {
        public static readonly EuropeRegionInfo[] Regions =
        {
            new EuropeRegionInfo("p1",  "Central",          "Berlin, Dresden, Prague",          "Berlin - Dresden - Prague",      18f, 1,  900),
            new EuropeRegionInfo("p2",  "Danube",           "Vienna, Bratislava, Budapest",     "Vienna - Bratislava - Budapest", 15f, 3, 1200),
            new EuropeRegionInfo("p3",  "West",             "Amsterdam, Brussels, Cologne",     "Amsterdam - Brussels - Cologne", 22f, 3, 1450),
            new EuropeRegionInfo("p4",  "France",           "Paris, Lyon, Marseille",           "Paris - Lyon - Marseille",       41f, 4, 2400),
            new EuropeRegionInfo("p5",  "Alps & Italy",     "Munich, Innsbruck, Milan",         "Munich - Innsbruck - Milan",     30f, 4, 1950),
            new EuropeRegionInfo("p6",  "East",             "Warsaw, Krakow, Brno",             "Warsaw - Krakow - Brno",         34f, 4, 2100),
            new EuropeRegionInfo("p7",  "Iberia",           "Madrid, Barcelona, Lisbon",        "Madrid - Barcelona - Lisbon",    48f, 4, 2800),
            new EuropeRegionInfo("p8",  "UK & Ireland",     "London, Manchester, Dublin",       "London - Manchester - Dublin",   36f, 4, 2200),
            new EuropeRegionInfo("p9",  "Scandinavia",      "Copenhagen, Stockholm, Oslo",      "Copenhagen - Stockholm - Oslo",  52f, 5, 3100),
            new EuropeRegionInfo("p10", "Balkans & Greece", "Zagreb, Belgrade, Athens",         "Zagreb - Belgrade - Athens",     49f, 5, 2950),
        };

        public static float GetTotalInGameKm()
        {
            float sum = 0f;
            for (int i = 0; i < Regions.Length; i++) sum += Regions[i].inGameLengthKm;
            return sum;
        }
    }
}
