using System.Collections.Generic;
using BDSE.Streaming;
using UnityEngine;

namespace BDSE.World
{
    /// <summary>
    /// Streams 1 km x 1 km OSM road chunks around focusTarget into ONE merged mesh per chunk
    /// (keeps Android draw calls low: 1 batch/chunk instead of 1 batch/way).
    /// Supports tiling PBR UVs, right-hand dual-carriageway offset for oneway highways,
    /// anti-flicker height layering by road class, and hooks into existing FloatingOrigin.
    /// Zero allocations in Update().
    /// </summary>
    public sealed class OsmRoadStreamer : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform focusTarget;
        [SerializeField] private Transform followGround;
        [SerializeField] private Material roadMaterial;
        [SerializeField] private FloatingOrigin floatingOrigin;

        [Header("Streaming")]
        [SerializeField] private string resourcesFolder = "OsmChunks";
        [SerializeField, Range(1, 3)] private int loadRadiusChunks = 1;
        [SerializeField, Min(100f)] private float chunkSizeMeters = 1000f;
        [SerializeField, Min(2f)] private float uvTileLengthMeters = 12f;

        private readonly Dictionary<Vector2Int, GameObject> _loaded = new Dictionary<Vector2Int, GameObject>(16);
        private readonly List<Vector2Int> _toUnload = new List<Vector2Int>(16);

        // Reused scratch buffers to keep mesh building allocation-light
        private readonly List<Vector3> _verts = new List<Vector3>(2048);
        private readonly List<Vector2> _uvs = new List<Vector2>(2048);
        private readonly List<int> _tris = new List<int>(3072);

        public int LoadedChunkCount => _loaded.Count;

        private void Update()
        {
            if (focusTarget == null) return;

            Vector3 mapPos = floatingOrigin != null
                ? floatingOrigin.LocalToWorld(focusTarget.position)
                : focusTarget.position;

            var centre = new Vector2Int(
                Mathf.FloorToInt(mapPos.x / chunkSizeMeters),
                Mathf.FloorToInt(mapPos.z / chunkSizeMeters)
            );

            // Unload far chunks (zero allocations — reuses _toUnload)
            _toUnload.Clear();
            foreach (var kv in _loaded)
            {
                if (Mathf.Abs(kv.Key.x - centre.x) > loadRadiusChunks ||
                    Mathf.Abs(kv.Key.y - centre.y) > loadRadiusChunks)
                {
                    _toUnload.Add(kv.Key);
                }
            }

            for (int i = 0; i < _toUnload.Count; i++)
            {
                Vector2Int key = _toUnload[i];
                GameObject go = _loaded[key];
                if (go != null)
                {
                    var mf = go.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null) Destroy(mf.sharedMesh);
                    Destroy(go);
                }
                _loaded.Remove(key);
            }

            // Load at most ONE new chunk per frame to avoid frame spikes on mobile
            for (int dx = -loadRadiusChunks; dx <= loadRadiusChunks; dx++)
            {
                for (int dz = -loadRadiusChunks; dz <= loadRadiusChunks; dz++)
                {
                    var key = new Vector2Int(centre.x + dx, centre.y + dz);
                    if (_loaded.ContainsKey(key)) continue;
                    _loaded[key] = BuildChunk(key);
                    return;
                }
            }
        }

        private void LateUpdate()
        {
            if (followGround != null && focusTarget != null)
            {
                followGround.position = new Vector3(focusTarget.position.x, -0.05f, focusTarget.position.z);
            }
        }

        public GameObject BuildChunk(Vector2Int key)
        {
            var root = new GameObject($"OsmChunk_{key.x}_{key.y}");
            root.transform.SetParent(transform, false);
            // Position relative to FloatingOrigin offset (root tracks shifted scene coordinates cleanly)
            root.transform.position = floatingOrigin != null ? -floatingOrigin.WorldOriginOffset : Vector3.zero;

            var asset = Resources.Load<TextAsset>($"{resourcesFolder}/{key.x}_{key.y}");
            if (asset == null) return root;

            var data = JsonUtility.FromJson<OsmChunkData>(asset.text);
            if (data == null || data.roads == null || data.roads.Count == 0) return root;

            Mesh merged = BuildMergedChunkMesh(data.roads, $"Mesh_OsmChunk_{key.x}_{key.y}");
            if (merged.vertexCount == 0)
            {
                Destroy(merged);
                return root;
            }

            root.AddComponent<MeshFilter>().sharedMesh = merged;
            var mr = root.AddComponent<MeshRenderer>();
            if (roadMaterial != null) mr.sharedMaterial = roadMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            root.AddComponent<MeshCollider>().sharedMesh = merged;
            return root;
        }

        public Mesh BuildMergedChunkMesh(List<OsmRoadData> roads, string meshName)
        {
            _verts.Clear();
            _uvs.Clear();
            _tris.Clear();

            for (int r = 0; r < roads.Count; r++)
            {
                var road = roads[r];
                if (road == null || road.points == null || road.points.Length < 4) continue;

                string t = road.type ?? "motorway";
                bool isLink = t.EndsWith("_link");
                float width = isLink ? 5.2f : (t == "trunk" ? 7.4f : 8.5f);
                // Anti-flicker vertical layering by road class
                float heightY = isLink ? 0.03f : (t == "trunk" ? 0.045f : 0.06f);
                // Right-hand dual-carriageway offset so opposite oneway motorway directions don't overlap at 1:19
                float lateralOffset = road.oneway ? (width * 0.52f) : 0f;

                AppendRibbon(road.points, width, heightY, lateralOffset);
            }

            var mesh = new Mesh { name = meshName };
            if (_verts.Count > 65000)
            {
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            }
            mesh.SetVertices(_verts);
            mesh.SetUVs(0, _uvs);
            mesh.SetTriangles(_tris, 0);
            mesh.RecalculateNormals();
            // Ensure flat road vertices (including skipped duplicates) keep clean +Y normals
            var normals = new Vector3[_verts.Count];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            mesh.normals = normals;
            mesh.RecalculateBounds();
            return mesh;
        }

        private void AppendRibbon(float[] pts, float width, float heightY, float lateralOffset)
        {
            int n = pts.Length / 2;
            if (n < 2) return;

            int baseVert = _verts.Count;
            float halfW = width * 0.5f;
            float dist = 0f;
            Vector3 prev = new Vector3(pts[0], heightY, pts[1]);

            for (int i = 0; i < n; i++)
            {
                Vector3 cur = new Vector3(pts[i * 2], heightY, pts[i * 2 + 1]);
                if (i > 0) dist += Vector3.Distance(prev, cur);
                prev = cur;

                Vector3 pPrev = new Vector3(pts[Mathf.Max(i - 1, 0) * 2], heightY, pts[Mathf.Max(i - 1, 0) * 2 + 1]);
                Vector3 pNext = new Vector3(pts[Mathf.Min(i + 1, n - 1) * 2], heightY, pts[Mathf.Min(i + 1, n - 1) * 2 + 1]);
                Vector3 dir = pNext - pPrev;
                if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
                dir.Normalize();

                Vector3 right = Vector3.Cross(Vector3.up, dir);
                if (right.sqrMagnitude < 0.0001f) right = Vector3.right;
                right.Normalize();

                Vector3 center = cur + right * lateralOffset;
                float v = dist / uvTileLengthMeters;

                _verts.Add(center - right * halfW);
                _verts.Add(center + right * halfW);
                _uvs.Add(new Vector2(0f, v));
                _uvs.Add(new Vector2(1f, v));
            }

            for (int i = 0; i < n - 1; i++)
            {
                int v0 = baseVert + i * 2;
                int v1 = v0 + 1;
                int v2 = v0 + 2;
                int v3 = v0 + 3;

                // Skip degenerate zero-length segments (avoids zero normals from duplicate OSM vertices)
                if ((_verts[v2] - _verts[v0]).sqrMagnitude < 0.0025f) continue;

                // Auto-verify upward winding so road surface always faces +Y in Unity LH coords
                if (Vector3.Dot(Vector3.Cross(_verts[v2] - _verts[v0], _verts[v1] - _verts[v0]), Vector3.up) >= 0f)
                {
                    _tris.Add(v0); _tris.Add(v2); _tris.Add(v1);
                    _tris.Add(v1); _tris.Add(v2); _tris.Add(v3);
                }
                else
                {
                    _tris.Add(v0); _tris.Add(v1); _tris.Add(v2);
                    _tris.Add(v1); _tris.Add(v3); _tris.Add(v2);
                }
            }
        }

        private void OnDestroy()
        {
            foreach (var kv in _loaded)
            {
                if (kv.Value == null) continue;
                var mf = kv.Value.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) Destroy(mf.sharedMesh);
            }
            _loaded.Clear();
        }
    }
}
