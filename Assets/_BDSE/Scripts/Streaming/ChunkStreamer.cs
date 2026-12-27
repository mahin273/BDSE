using System.Collections.Generic;
using UnityEngine;

namespace BDSE.Streaming
{
    /// <summary>
    /// Activates current + neighboring chunks on a 500 m grid using FloatingOrigin world coordinates.
    /// Zero allocations in Update. Designed so Addressables pack loading can plug in later.
    /// </summary>
    public sealed class ChunkStreamer : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform focusTarget;
        [SerializeField] private FloatingOrigin floatingOrigin;
        [SerializeField] private WorldChunk[] registeredChunks;

        [Header("Grid")]
        [SerializeField, Min(50f)] private float chunkSizeMeters = 500f;
        [SerializeField, Range(0, 3)] private int loadRadiusChunks = 1;

        private readonly Dictionary<ChunkCoord, WorldChunk> _chunkMap = new Dictionary<ChunkCoord, WorldChunk>(64);
        private readonly List<WorldChunk> _chunkList = new List<WorldChunk>(64);

        private ChunkCoord _lastCenter = new ChunkCoord(int.MinValue, int.MinValue);
        private int _loadedCount;

        public float ChunkSizeMeters => chunkSizeMeters;
        public int LoadRadiusChunks => loadRadiusChunks;
        public ChunkCoord CurrentCenterCoord => _lastCenter;
        public int LoadedCount => _loadedCount;

        private void Awake()
        {
            RebuildIndex();
        }

        private void Start()
        {
            UpdateStreaming(true);
        }

        private void Update()
        {
            UpdateStreaming(false);
        }

        public void Configure(Transform target, FloatingOrigin origin, WorldChunk[] chunks, float sizeMeters = 500f, int radius = 1)
        {
            focusTarget = target;
            floatingOrigin = origin;
            registeredChunks = chunks;
            chunkSizeMeters = sizeMeters;
            loadRadiusChunks = radius;
            RebuildIndex();
            UpdateStreaming(true);
        }

        public void RebuildIndex()
        {
            _chunkMap.Clear();
            _chunkList.Clear();

            if (registeredChunks == null)
            {
                return;
            }

            for (int i = 0; i < registeredChunks.Length; i++)
            {
                WorldChunk chunk = registeredChunks[i];
                if (chunk == null)
                {
                    continue;
                }

                _chunkMap[chunk.Coord] = chunk;
                _chunkList.Add(chunk);
            }
        }

        public ChunkCoord WorldToChunkCoord(Vector3 worldPos)
        {
            int x = Mathf.FloorToInt(worldPos.x / chunkSizeMeters);
            int z = Mathf.FloorToInt(worldPos.z / chunkSizeMeters);
            return new ChunkCoord(x, z);
        }

        public void UpdateStreaming(bool force)
        {
            if (focusTarget == null)
            {
                return;
            }

            Vector3 worldPos = floatingOrigin != null
                ? floatingOrigin.LocalToWorld(focusTarget.position)
                : focusTarget.position;

            ChunkCoord center = WorldToChunkCoord(worldPos);
            if (!force && center.Equals(_lastCenter))
            {
                return;
            }

            _lastCenter = center;
            int loaded = 0;

            for (int i = 0; i < _chunkList.Count; i++)
            {
                WorldChunk chunk = _chunkList[i];
                ChunkCoord c = chunk.Coord;
                int dx = Mathf.Abs(c.X - center.X);
                int dz = Mathf.Abs(c.Z - center.Z);
                bool shouldLoad = dx <= loadRadiusChunks && dz <= loadRadiusChunks;
                chunk.SetLoaded(shouldLoad);
                if (shouldLoad)
                {
                    loaded++;
                }
            }

            _loadedCount = loaded;
        }
    }
}
