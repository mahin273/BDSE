using UnityEditor;
using UnityEngine;
using UMesh = UnityEngine.Mesh;

namespace BDSE.EditorTools
{
    /// <summary>
    /// Populates mobile-friendly European roadside props (real pine & broadleaf trees,
    /// guardrails, windowed pitched-roof European buildings) using dedicated matte URP
    /// materials so SRP Batcher never loses colors or turns foliage blue.
    /// </summary>
    public static class EnvironmentPropBuilder
    {
        public static GameObject PopulateTestTrackScenery(Material guardrailMat)
        {
            var root = new GameObject("RoadsideEnvironment");
            var rng = new System.Random(2026);

            var matBark = LoadMat("Mat_TreeBark.mat");
            var matPine = LoadMat("Mat_PineFoliage.mat");
            var matLeaf = LoadMat("Mat_BroadleafFoliage.mat");
            var facadeMats = new[]
            {
                LoadMat("Mat_BuildingFacade.mat"),
                LoadMat("Mat_BuildingFacadeWarm.mat"),
                LoadMat("Mat_BuildingFacadeCool.mat")
            };
            var roofMats = new[]
            {
                LoadMat("Mat_BuildingRoof.mat"),
                LoadMat("Mat_BuildingRoofClay.mat")
            };

            var pineMesh = AssetDatabase.LoadAssetAtPath<UMesh>("Assets/_BDSE/Art/World/Mesh_Tree_Pine.asset");
            var leafMesh = AssetDatabase.LoadAssetAtPath<UMesh>("Assets/_BDSE/Art/World/Mesh_Tree_Broadleaf.asset");
            var roofMesh = AssetDatabase.LoadAssetAtPath<UMesh>("Assets/_BDSE/Art/World/Mesh_Roof_Gable.asset");

            // 1. Galvanized highway guardrails flanking the straight
            if (guardrailMat != null)
            {
                CreateGuardrail("Guardrail_Left", root.transform, new Vector3(-6.75f, 0.52f, 92f), guardrailMat);
                CreateGuardrail("Guardrail_Right", root.transform, new Vector3(6.75f, 0.52f, 92f), guardrailMat);
            }

            // 2. Natural European spruce/pine & broadleaf trees (no blue spheres!)
            for (int i = 0; i < 48; i++)
            {
                bool right = (i % 2 == 0);
                float side = right ? 1f : -1f;
                float x = side * (11f + (float)rng.NextDouble() * 34f);
                float z = -15f + (float)rng.NextDouble() * 235f;

                if (!right && x < -18f && z > 20f && z < 100f) continue;

                bool isPine = (i % 3 != 0);
                float scale = 0.85f + (float)rng.NextDouble() * 0.72f;
                float yaw = (float)rng.NextDouble() * 360f;
                SpawnTree(root.transform, $"Tree_{i:D2}", new Vector3(x, 0f, z), yaw, scale, isPine,
                    matBark, isPine ? matPine : matLeaf, isPine ? pineMesh : leafMesh);
            }

            // 3. European mid-rise buildings with real windowed facades & pitched gable roofs
            for (int b = 0; b < 16; b++)
            {
                bool right = (b % 2 == 0);
                float x = (right ? 1f : -1f) * (58f + (float)rng.NextDouble() * 40f);
                float z = -10f + b * 15f;
                float w = 13f + (float)rng.NextDouble() * 11f;
                float h = 9f + (float)rng.NextDouble() * 11f;
                float d = 14f + (float)rng.NextDouble() * 12f;

                var bldg = new GameObject($"Building_{b:D2}");
                bldg.transform.SetParent(root.transform, false);
                bldg.transform.position = new Vector3(x, 0f, z);
                bldg.transform.rotation = Quaternion.Euler(0f, right ? -90f : 90f, 0f);

                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.name = "Facade";
                wall.transform.SetParent(bldg.transform, false);
                wall.transform.localPosition = new Vector3(0f, h * 0.5f - 0.3f, 0f);
                wall.transform.localScale = new Vector3(w, h, d);
                var wMr = wall.GetComponent<MeshRenderer>();
                wMr.sharedMaterial = facadeMats[b % facadeMats.Length];
                RemoveCol(wall);

                if (roofMesh != null)
                {
                    var roof = new GameObject("Roof", typeof(MeshFilter), typeof(MeshRenderer));
                    roof.transform.SetParent(bldg.transform, false);
                    roof.transform.localPosition = new Vector3(0f, h - 0.32f, 0f);
                    roof.transform.localScale = new Vector3(w, 3.8f + (float)rng.NextDouble() * 1.4f, d);
                    roof.GetComponent<MeshFilter>().sharedMesh = roofMesh;
                    roof.GetComponent<MeshRenderer>().sharedMaterial = roofMats[b % roofMats.Length];
                }
            }

            return root;
        }

        public static void SpawnTree(Transform parent, string name, Vector3 pos, float yaw, float scale,
            bool isPine, Material matBark, Material matFoliage, UMesh canopyMesh)
        {
            var tree = new GameObject(name);
            tree.transform.SetParent(parent, false);
            tree.transform.position = pos;
            tree.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            tree.transform.localScale = Vector3.one * scale;

            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Trunk";
            trunk.transform.SetParent(tree.transform, false);
            trunk.transform.localPosition = new Vector3(0f, isPine ? 1.4f : 1.75f, 0f);
            trunk.transform.localScale = new Vector3(0.36f, isPine ? 1.4f : 1.75f, 0.36f);
            var tMr = trunk.GetComponent<MeshRenderer>();
            if (matBark != null) tMr.sharedMaterial = matBark;
            RemoveCol(trunk);

            var crown = new GameObject("Canopy", typeof(MeshFilter), typeof(MeshRenderer));
            crown.transform.SetParent(tree.transform, false);
            if (canopyMesh != null) crown.GetComponent<MeshFilter>().sharedMesh = canopyMesh;
            var cMr = crown.GetComponent<MeshRenderer>();
            if (matFoliage != null) cMr.sharedMaterial = matFoliage;
            cMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        private static void CreateGuardrail(string name, Transform parent, Vector3 pos, Material mat)
        {
            var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.name = name;
            rail.transform.SetParent(parent, false);
            rail.transform.position = pos;
            rail.transform.localScale = new Vector3(0.18f, 0.42f, 210f);
            rail.GetComponent<MeshRenderer>().sharedMaterial = mat;
            RemoveCol(rail);
        }

        private static Material LoadMat(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Material>($"Assets/_BDSE/Art/Shared/Materials/{fileName}");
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
