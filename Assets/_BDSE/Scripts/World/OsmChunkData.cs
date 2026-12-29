using System;
using System.Collections.Generic;

namespace BDSE.World
{
    /// <summary>
    /// Serializable 1 km x 1 km chunk container written by OsmRoadChunkImporter and consumed by OsmRoadStreamer.
    /// </summary>
    [Serializable]
    public sealed class OsmChunkData
    {
        public List<OsmRoadData> roads = new List<OsmRoadData>();
    }
}
