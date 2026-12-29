using UnityEngine;

namespace BDSE.Streaming
{
    /// <summary>
    /// Diagnostic helper simulating a 10 km drive across 500 m floating-origin thresholds
    /// to verify cumulative offset precision and zero NaN/drift.
    /// </summary>
    public static class ChunkStreamingSoakRunner
    {
        public static bool RunFloatingOriginSoak(int steps, float stepMeters, float thresholdMeters, out double finalWorldZ, out int shiftCount)
        {
            double cumZ = 0.0;
            double localZ = 0.0;
            shiftCount = 0;

            for (int i = 0; i < steps; i++)
            {
                localZ += stepMeters;
                if (Mathf.Abs((float)localZ) >= thresholdMeters)
                {
                    cumZ += localZ;
                    localZ = 0.0;
                    shiftCount++;
                }
            }

            finalWorldZ = cumZ + localZ;
            double expected = (double)steps * stepMeters;
            return System.Math.Abs(finalWorldZ - expected) < 0.01 && !double.IsNaN(finalWorldZ);
        }
    }
}
