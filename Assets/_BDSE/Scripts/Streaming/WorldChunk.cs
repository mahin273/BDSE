using UnityEngine;

namespace BDSE.Streaming
{
    /// <summary>
    /// Represents a single streamable ~500 m world chunk managed by ChunkStreamer.
    /// </summary>
    public sealed class WorldChunk : MonoBehaviour
    {
        [SerializeField] private int coordX;
        [SerializeField] private int coordZ;

        public ChunkCoord Coord => new ChunkCoord(coordX, coordZ);
        public bool IsLoaded { get; private set; }

        public void SetCoord(ChunkCoord coord)
        {
            coordX = coord.X;
            coordZ = coord.Z;
        }

        public void SetLoaded(bool loaded)
        {
            IsLoaded = loaded;
            if (gameObject.activeSelf != loaded)
            {
                gameObject.SetActive(loaded);
            }
        }
    }
}
