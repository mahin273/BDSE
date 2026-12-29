using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using BDSE.World;
using UnityEditor;
using UnityEngine;

namespace BDSE.EditorTools
{
    /// <summary>
    /// Zero-dependency OSM GeoJSONSeq importer (no newtonsoft-json required).
    /// Projects Europe WGS84 coordinates with Lambert Azimuthal Equal-Area centered at (52N, 10E)
    /// at 1:19 scale, splits into 1000 m x 1000 m chunks, and preserves highway type + oneway tags.
    /// </summary>
    public static class OsmRoadChunkImporter
    {
        public const double Scale = 19.0;
        public const double EarthRadius = 6371000.0;
        public const double CentreLat = 52.0;
        public const double CentreLon = 10.0;
        public const float ChunkSizeMeters = 1000f;
        public const float MinStepMeters = 2f;

        // Default origin: Brussels (50.85N, 4.35E)
        public static readonly double DefaultOriginLat = 50.85;
        public static readonly double DefaultOriginLon = 4.35;

        public const string DefaultOutputDir = "Assets/_BDSE/Resources/OsmChunks";

        [MenuItem("BDSE/Import OSM Roads (.geojsonseq)")]
        public static void ImportInteractive()
        {
            string input = EditorUtility.OpenFilePanel("Select roads.geojsonseq", "", "geojsonseq");
            if (string.IsNullOrEmpty(input)) return;
            int chunkCount = ImportFromFile(input, DefaultOriginLat, DefaultOriginLon, DefaultOutputDir, out int roadSegments);
            AssetDatabase.Refresh();
            Debug.Log($"[BDSE] Imported {roadSegments} road segments into {chunkCount} chunks under {DefaultOutputDir}");
        }

        public static int ImportFromFile(string inputPath, double originLat, double originLon, string outputDir, out int totalSegments)
        {
            totalSegments = 0;
            if (string.IsNullOrEmpty(inputPath) || !File.Exists(inputPath))
            {
                Debug.LogError($"[BDSE] OSM file not found: {inputPath}");
                return 0;
            }

            var origin = Project(originLon, originLat);
            var chunks = new Dictionary<Vector2Int, List<OsmRoadData>>();
            var coords = new List<Vector2>(64);
            var points = new List<Vector2>(64);
            var piece = new List<Vector2>(32);

            foreach (string rawLine in File.ReadLines(inputPath))
            {
                string json = rawLine.Trim('\x1e', ' ', '\t', '\r', '\n');
                if (json.Length == 0) continue;

                coords.Clear();
                if (!TryParseFeature(json, out string highwayType, out bool oneway, coords)) continue;
                if (coords.Count < 2) continue;

                points.Clear();
                for (int i = 0; i < coords.Count; i++)
                {
                    var p = Project(coords[i].x, coords[i].y);
                    var v = new Vector2((float)((p.x - origin.x) / Scale), (float)((p.y - origin.y) / Scale));
                    bool isEnd = (i == 0 || i == coords.Count - 1);
                    if (points.Count == 0 || isEnd || Vector2.Distance(points[points.Count - 1], v) >= MinStepMeters)
                    {
                        if (points.Count > 0 && (v - points[points.Count - 1]).sqrMagnitude < 0.01f) continue;
                        points.Add(v);
                    }
                }

                if (points.Count < 2) continue;

                piece.Clear();
                piece.Add(points[0]);
                for (int i = 1; i < points.Count; i++)
                {
                    piece.Add(points[i]);
                    if (ChunkKey(points[i]) != ChunkKey(piece[0]))
                    {
                        AddPiece(chunks, highwayType, oneway, piece);
                        totalSegments++;
                        piece.Clear();
                        piece.Add(points[i]);
                    }
                }

                if (piece.Count > 1)
                {
                    AddPiece(chunks, highwayType, oneway, piece);
                    totalSegments++;
                }
            }

            Directory.CreateDirectory(outputDir);
            foreach (var kv in chunks)
            {
                string outPath = Path.Combine(outputDir, $"{kv.Key.x}_{kv.Key.y}.json");
                File.WriteAllText(outPath, JsonUtility.ToJson(new OsmChunkData { roads = kv.Value }));
            }

            return chunks.Count;
        }

        public static (double x, double y) Project(double lon, double lat)
        {
            const double rad = Math.PI / 180.0;
            double f = lat * rad;
            double f0 = CentreLat * rad;
            double d = (lon - CentreLon) * rad;
            double denom = 1.0 + Math.Sin(f0) * Math.Sin(f) + Math.Cos(f0) * Math.Cos(f) * Math.Cos(d);
            double k = Math.Sqrt(2.0 / Math.Max(denom, 1e-9));
            return (
                EarthRadius * k * Math.Cos(f) * Math.Sin(d),
                EarthRadius * k * (Math.Cos(f0) * Math.Sin(f) - Math.Sin(f0) * Math.Cos(f) * Math.Cos(d))
            );
        }

        private static Vector2Int ChunkKey(Vector2 p)
        {
            return new Vector2Int(
                Mathf.FloorToInt(p.x / ChunkSizeMeters),
                Mathf.FloorToInt(p.y / ChunkSizeMeters)
            );
        }

        private static void AddPiece(Dictionary<Vector2Int, List<OsmRoadData>> chunks, string type, bool oneway, List<Vector2> piece)
        {
            Vector2Int key = ChunkKey(piece[0]);
            if (!chunks.TryGetValue(key, out var list))
            {
                list = new List<OsmRoadData>();
                chunks[key] = list;
            }

            var flat = new float[piece.Count * 2];
            for (int i = 0; i < piece.Count; i++)
            {
                flat[i * 2] = piece[i].x;
                flat[i * 2 + 1] = piece[i].y;
            }

            list.Add(new OsmRoadData { type = type, oneway = oneway, points = flat });
        }

        private static bool TryParseFeature(string json, out string highwayType, out bool oneway, List<Vector2> outLonLat)
        {
            highwayType = ExtractJsonString(json, "\"highway\"");
            if (string.IsNullOrEmpty(highwayType))
            {
                oneway = false;
                return false;
            }

            string ow = ExtractJsonString(json, "\"oneway\"");
            oneway = string.Equals(ow, "yes", StringComparison.OrdinalIgnoreCase) || ow == "1" || string.Equals(ow, "true", StringComparison.OrdinalIgnoreCase);

            int cIdx = json.IndexOf("\"coordinates\"", StringComparison.Ordinal);
            if (cIdx < 0) return false;

            int start = json.IndexOf('[', cIdx);
            if (start < 0) return false;

            int depth = 0;
            int i = start;
            while (i < json.Length)
            {
                char ch = json[i];
                if (ch == '[')
                {
                    depth++;
                    if (depth == 2)
                    {
                        // Parse [lon, lat] pair
                        int close = json.IndexOf(']', i + 1);
                        if (close < 0) break;
                        int comma = json.IndexOf(',', i + 1);
                        if (comma > i && comma < close)
                        {
                            string sLon = json.Substring(i + 1, comma - i - 1).Trim();
                            string sLat = json.Substring(comma + 1, close - comma - 1).Trim();
                            if (double.TryParse(sLon, NumberStyles.Float, CultureInfo.InvariantCulture, out double lon) &&
                                double.TryParse(sLat, NumberStyles.Float, CultureInfo.InvariantCulture, out double lat))
                            {
                                outLonLat.Add(new Vector2((float)lon, (float)lat));
                            }
                        }
                        i = close;
                        depth--;
                    }
                }
                else if (ch == ']')
                {
                    depth--;
                    if (depth <= 0) break;
                }
                i++;
            }

            return outLonLat.Count >= 2;
        }

        private static string ExtractJsonString(string json, string keyToken)
        {
            int idx = json.IndexOf(keyToken, StringComparison.Ordinal);
            if (idx < 0) return null;
            int colon = json.IndexOf(':', idx + keyToken.Length);
            if (colon < 0) return null;
            int q1 = json.IndexOf('"', colon + 1);
            if (q1 < 0) return null;
            int q2 = json.IndexOf('"', q1 + 1);
            if (q2 < 0) return null;
            return json.Substring(q1 + 1, q2 - q1 - 1);
        }
    }
}
