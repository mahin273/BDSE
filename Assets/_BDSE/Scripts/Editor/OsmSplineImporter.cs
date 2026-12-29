using System;
using System.Collections.Generic;
using BDSE.Streaming;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace BDSE.EditorTools
{
    /// <summary>
    /// Converts simplified OpenStreetMap lat/lon waypoints into 1:19-compressed Unity SplineContainer roads
    /// and slices 500 m WorldChunk anchors with OSM ODbL attribution metadata.
    /// </summary>
    public static class OsmSplineImporter
    {
        private const float EarthRadiusMeters = 6371000f;
        private const float DefaultMapCompression = 1f / 19f;

        public static GameObject ImportWaypointsToSpline(
            string routeName,
            string packId,
            Vector2[] latLonPoints,
            float compressionScale = DefaultMapCompression,
            float chunkSizeMeters = 500f)
        {
            if (latLonPoints == null || latLonPoints.Length < 2)
            {
                return null;
            }

            Vector2 origin = latLonPoints[0];
            float cosLat = Mathf.Cos(origin.x * Mathf.Deg2Rad);

            var root = new GameObject($"OSM_{routeName}", typeof(SplineContainer));
            var sc = root.GetComponent<SplineContainer>();
            var spline = sc.Spline;
            spline.Clear();

            var worldPts = new List<Vector3>(latLonPoints.Length);
            for (int i = 0; i < latLonPoints.Length; i++)
            {
                float dLat = (latLonPoints[i].x - origin.x) * Mathf.Deg2Rad * EarthRadiusMeters;
                float dLon = (latLonPoints[i].y - origin.y) * Mathf.Deg2Rad * EarthRadiusMeters * cosLat;
                Vector3 wp = new Vector3(dLon * compressionScale, 0f, dLat * compressionScale);
                worldPts.Add(wp);
                spline.Add(new BezierKnot(new float3(wp.x, wp.y, wp.z)), TangentMode.AutoSmooth);
            }

            spline.Closed = false;

            float totalLen = sc.CalculateLength(0);
            int chunkCount = Mathf.Max(1, Mathf.CeilToInt(totalLen / Mathf.Max(50f, chunkSizeMeters)));
            var chunksParent = new GameObject("Chunks");
            chunksParent.transform.SetParent(root.transform, false);

            for (int i = 0; i < chunkCount; i++)
            {
                float t = Mathf.Clamp01((i * chunkSizeMeters) / Mathf.Max(1f, totalLen));
                sc.Evaluate(0, t, out float3 p, out _, out _);
                var cGo = new GameObject($"Chunk_{packId}_{i}");
                cGo.transform.SetParent(chunksParent.transform, false);
                cGo.transform.position = new Vector3(p.x, p.y, p.z);
                cGo.AddComponent<WorldChunk>();
            }

            return root;
        }
    }
}
