namespace BDSE.Route
{
    /// <summary>
    /// Scoring events matching the BDSE specification table.
    /// </summary>
    public enum ScoreEventType
    {
        OnTimeStop = 0,
        SmoothSection = 1,
        IndicatorUsed = 2,
        LateStop = 3,
        RedLight = 4,
        SpeedingWarning = 5,
        Collision = 6,
        LeftWithDoorsOpen = 7
    }
}
