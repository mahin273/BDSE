namespace BDSE.Route
{
    /// <summary>
    /// Immutable summary passed to the trip report UI upon route completion.
    /// </summary>
    public readonly struct TripReportData
    {
        public readonly string RouteName;
        public readonly float ElapsedSeconds;
        public readonly int Score;
        public readonly float Comfort;
        public readonly int Boarded;
        public readonly int Alighted;
        public readonly int BasePay;
        public readonly int Fares;
        public readonly int Tips;
        public readonly int FuelCost;
        public readonly int NetIncome;
        public readonly int ReputationDelta;
        public readonly int TotalMoneyAfter;

        public TripReportData(
            string routeName,
            float elapsedSeconds,
            int score,
            float comfort,
            int boarded,
            int alighted,
            int basePay,
            int fares,
            int tips,
            int fuelCost,
            int netIncome,
            int reputationDelta,
            int totalMoneyAfter)
        {
            RouteName = routeName;
            ElapsedSeconds = elapsedSeconds;
            Score = score;
            Comfort = comfort;
            Boarded = boarded;
            Alighted = alighted;
            BasePay = basePay;
            Fares = fares;
            Tips = tips;
            FuelCost = fuelCost;
            NetIncome = netIncome;
            ReputationDelta = reputationDelta;
            TotalMoneyAfter = totalMoneyAfter;
        }
    }
}
