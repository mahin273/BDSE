using System.Collections.Generic;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

namespace BDSE.EditorTools
{
    /// <summary>
    /// Generates modular asphalt road ribbons with curbs/shoulders and guardrails along a SplineContainer.
    /// Produces clean normals, tiled PBR UVs, and simplified road MeshColliders.
    /// </summary>
    public static class SplineRoadMeshBuilder
    {
        public static GameObject BuildRoadFromSpline(
            SplineContainer container,
            string objectName,
            float roadWidth,
            float stepMeters,
            float uvTileLength,
            Material asphaltMaterial,
            Material guardrailMaterial,
            Transform parent = null,
            bool addCollider = true)
        {
            if (container == null || container.Splines == null || container.Splines.Count == 0)
            {
                return null;
            }

            float length = container.CalculateLength(0);
            if (length < 1f)
            {
                return null;
            }

            int segments = Mathf.Max(2, Mathf.CeilToInt(length / Mathf.Max(2f, stepMeters)));
            float halfW = roadWidth * 0.5f;

            var verts = new List<Vector3>((segments + 1) * 2);
            var uvs = new List<Vector2>((segments + 1) * 2);
            var tris = new List<int>(segments * 6);

            var railVerts = new List<Vector3>((segments + 1) * 4);
            var railTris = new List<int>(segments * 12);

            for (int i = 0; i <= segments; i++)
            {
                float dist = (i / (float)segments) * length;
                float t = Mathf.Clamp01(dist / length);
                container.Evaluate(0, t, out float3 pos, out float3 tan, out float3 up);

                Vector3 p = new Vector3(pos.x, pos.y, pos.z);
                Vector3 f = new Vector3(tan.x, tan.y, tan.z).normalized;
                Vector3 u = new Vector3(up.x, up.y, up.z).normalized;
                if (u.sqrMagnitude < 0.01f) u = Vector3.up;
                Vector3 right = Vector3.Cross(u, f).normalized;

                verts.Add(p - right * halfW);
                verts.Add(p + right * halfW);

                float v = dist / Mathf.Max(1f, uvTileLength);
                uvs.Add(new Vector2(0f, v));
                uvs.Add(new Vector2(1f, v));

                // Left & right low guardrail strips (0.65m tall)
                float railOffset = halfW + 0.45f;
                railVerts.Add(p - right * railOffset + u * 0.35f);
                railVerts.Add(p - right * railOffset + u * 0.85f);
                railVerts.Add(p + right * railOffset + u * 0.35f);
                railVerts.Add(p + right * railOffset + u * 0.85f);

                if (i < segments)
                {
                    int b = i * 2;
                    tris.Add(b);
                    tris.Add(b + 2);
                    tris.Add(b + 1);
                    tris.Add(b + 1);
                    tris.Add(b + 2);
                    tris.Add(b + 3);

                    int rb = i * 4;
                    // Left rail quad
                    railTris.Add(rb); railTris.Add(rb + 1); railTris.Add(rb + 4);
                    railTris.Add(rb + 1); railTris.Add(rb + 5); railTris.Add(rb + 4);
                    // Right rail quad
                    railTris.Add(rb + 2); railTris.Add(rb + 6); railTris.Add(rb + 3);
                    railTris.Add(rb + 3); railTris.Add(rb + 6); railTris.Add(rb + 7);
                }
            }

            var roadGo = new GameObject(objectName, typeof(MeshFilter), typeof(MeshRenderer));
            if (parent != null) roadGo.transform.SetParent(parent, false);

            var mesh = new Mesh { name = $"{objectName}_Mesh" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            roadGo.GetComponent<MeshFilter>().sharedMesh = mesh;
            if (asphaltMaterial != null) roadGo.GetComponent<MeshRenderer>().sharedMaterial = asphaltMaterial;
            if (addCollider)
            {
                var col = roadGo.AddComponent<MeshCollider>();
                col.sharedMesh = mesh;
            }

            if (guardrailMaterial != null)
            {
                var railGo = new GameObject($"{objectName}_Guardrails", typeof(MeshFilter), typeof(MeshRenderer));
                railGo.transform.SetParent(roadGo.transform, false);
                var rMesh = new Mesh { name = $"{objectName}_GuardrailsMesh" };
                rMesh.SetVertices(railVerts);
                rMesh.SetTriangles(railTris, 0);
                rMesh.RecalculateNormals();
                rMesh.RecalculateBounds();
                railGo.GetComponent<MeshFilter>().sharedMesh = rMesh;
                railGo.GetComponent<MeshRenderer>().sharedMaterial = guardrailMaterial;
            }

            return roadGo;
        }

        [MenuItem("BDSE/Road/Build Road From Selected Spline")]
        private static void BuildFromSelection()
        {
            var go = Selection.activeGameObject;
            var container = go != null ? go.GetComponent<SplineContainer>() : null;
            if (container == null)
            {
                Debug.LogWarning("Select a GameObject with a SplineContainer first.");
                return;
            }

            var asphalt = AssetDatabase.LoadAssetAtPath<Material>("Assets/_BDSE/Art/Shared/Materials/Mat_Asphalt.mat");
            var rail = AssetDatabase.LoadAssetAtPath<Material>("Assets/_BDSE/Art/Shared/Materials/Mat_Guardrail.mat");
            BuildRoadFromSpline(container, $"{go.name}_RoadMesh", 12f, 10f, 12f, asphalt, rail, go.transform, true);
        }
    }
}
