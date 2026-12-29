using System;

namespace BDSE.Route
{
    /// <summary>
    /// Describes one downloadable European region content pack (p1-p10).
    /// </summary>
    [Serializable]
    public sealed class EuropeRegionInfo
    {
        public string packId;
        public string regionName;
        public string cities;
        public string primaryRoute;
        public float inGameLengthKm;
        public int minLevel;
        public int basePay;

        public EuropeRegionInfo(string packId, string regionName, string cities, string primaryRoute, float inGameLengthKm, int minLevel, int basePay)
        {
            this.packId = packId;
            this.regionName = regionName;
            this.cities = cities;
            this.primaryRoute = primaryRoute;
            this.inGameLengthKm = inGameLengthKm;
            this.minLevel = minLevel;
            this.basePay = basePay;
        }
    }
}
