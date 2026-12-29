using UnityEngine;

namespace BDSE.EditorTools
{
    /// <summary>
    /// Populates mobile-friendly European roadside props (trees, guardrails, shelters, skyline blocks)
    /// using shared materials and MaterialPropertyBlock tints (zero extra draw-call materials).
    /// </summary>
    public static class EnvironmentPropBuilder
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public static GameObject PopulateTestTrackScenery(Material sharedLitMat, Material guardrailMat, Material curbMat)
        {
            var root = new GameObject("RoadsideEnvironment");
            var rng = new System.Random(2026);
            var mpb = new MaterialPropertyBlock();

            // 1. Galvanized highway guardrails flanking the straight
            if (guardrailMat != null)
            {
                var railLeft = GameObject.CreatePrimitive(PrimitiveType.Cube);
                railLeft.name = "Guardrail_Left";
                railLeft.transform.SetParent(root.transform, false);
                railLeft.transform.position = new Vector3(-6.75f, 0.55f, 92f);
                railLeft.transform.localScale = new Vector3(0.18f, 0.42f, 210f);
                railLeft.GetComponent<MeshRenderer>().sharedMaterial = guardrailMat;
                RemoveCol(railLeft);

                var railRight = GameObject.CreatePrimitive(PrimitiveType.Cube);
                railRight.name = "Guardrail_Right";
                railRight.transform.SetParent(root.transform, false);
                railRight.transform.position = new Vector3(6.75f, 0.55f, 92f);
                railRight.transform.localScale = new Vector3(0.18f, 0.42f, 210f);
                railRight.GetComponent<MeshRenderer>().sharedMaterial = guardrailMat;
                RemoveCol(railRight);
            }

            // 2. European pine & broadleaf tree lines on both sides
            Color trunkCol = new Color(0.27f, 0.19f, 0.12f);
            Color[] foliageCols =
            {
                new Color(0.16f, 0.28f, 0.14f),
                new Color(0.20f, 0.31f, 0.16f),
                new Color(0.13f, 0.23f, 0.12f),
                new Color(0.24f, 0.30f, 0.14f)
            };

            for (int i = 0; i < 42; i++)
            {
                bool right = (i % 2 == 0);
                float side = right ? 1f : -1f;
                float x = side * (11f + (float)rng.NextDouble() * 34f);
                float z = -15f + (float)rng.NextDouble() * 235f;

                // Keep turning pad & slope clear
                if (!right && x < -18f && z > 20f && z < 100f) continue;

                var tree = new GameObject($"Tree_{i:D2}");
                tree.transform.SetParent(root.transform, false);
                tree.transform.position = new Vector3(x, 0f, z);
                float scale = 0.85f + (float)rng.NextDouble() * 0.7f;

                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.transform.SetParent(tree.transform, false);
                trunk.transform.localPosition = new Vector3(0f, 1.8f * scale, 0f);
                trunk.transform.localScale = new Vector3(0.42f * scale, 1.8f * scale, 0.42f * scale);
                ApplyColor(trunk, sharedLitMat, trunkCol, mpb);
                RemoveCol(trunk);

                var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                crown.transform.SetParent(tree.transform, false);
                crown.transform.localPosition = new Vector3(0f, 4.9f * scale, 0f);
                crown.transform.localScale = new Vector3(3.4f * scale, 3.8f * scale, 3.4f * scale);
                ApplyColor(crown, sharedLitMat, foliageCols[i % foliageCols.Length], mpb);
                RemoveCol(crown);
            }

            // 3. Distant European mid-rise apartment & warehouse skyline blocks
            Color[] buildingCols =
            {
                new Color(0.68f, 0.65f, 0.59f),
                new Color(0.58f, 0.59f, 0.60f),
                new Color(0.62f, 0.52f, 0.46f),
                new Color(0.74f, 0.72f, 0.68f)
            };

            for (int b = 0; b < 18; b++)
            {
                bool right = (b % 2 == 0);
                float x = (right ? 1f : -1f) * (58f + (float)rng.NextDouble() * 48f);
                float z = -10f + b * 14f;
                float w = 12f + (float)rng.NextDouble() * 14f;
                float h = 8f + (float)rng.NextDouble() * 18f;
                float d = 14f + (float)rng.NextDouble() * 18f;

                var bldg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bldg.name = $"Building_{b:D2}";
                bldg.transform.SetParent(root.transform, false);
                bldg.transform.position = new Vector3(x, h * 0.5f - 0.5f, z);
                bldg.transform.localScale = new Vector3(w, h, d);
                ApplyColor(bldg, curbMat != null ? curbMat : sharedLitMat, buildingCols[b % buildingCols.Length], mpb);
                RemoveCol(bldg);
            }

            return root;
        }

        private static void ApplyColor(GameObject go, Material mat, Color c, MaterialPropertyBlock mpb)
        {
            var r = go.GetComponent<MeshRenderer>();
            if (mat != null) r.sharedMaterial = mat;
            mpb.SetColor(BaseColorId, c);
            mpb.SetColor(ColorId, c);
            r.SetPropertyBlock(mpb);
        }

        private static void RemoveCol(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col == null) return;
            if (Application.isPlaying) Object.Destroy(col);
            else Object.DestroyImmediate(col);
        }
    }
}
