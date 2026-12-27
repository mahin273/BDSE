namespace BDSE.Passenger
{
    /// <summary>
    /// Lifecycle state for a pooled passenger placeholder.
    /// </summary>
    public enum PassengerState
    {
        Pooled = 0,
        Waiting = 1,
        Boarding = 2,
        Alighting = 3
    }
}
