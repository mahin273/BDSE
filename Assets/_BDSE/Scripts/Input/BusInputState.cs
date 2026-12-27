namespace BDSE.Input
{
    /// <summary>
    /// Value snapshot of driver controls read each frame in Update.
    /// </summary>
    public struct BusInputState
    {
        public float Throttle;
        public float Brake;
        public float Steer;
        public IndicatorState Indicator;
    }
}
