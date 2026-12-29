using System;

namespace BDSE.World
{
    /// <summary>
    /// Serializable polyline record for a single OSM highway segment inside a streamed chunk.
    /// </summary>
    [Serializable]
    public sealed class OsmRoadData
    {
        public string type;
        public bool oneway;
        public float[] points;
    }
}
