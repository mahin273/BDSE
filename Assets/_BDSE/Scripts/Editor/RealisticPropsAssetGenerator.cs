using System.IO;
using UnityEditor;
using UnityEngine;
using UMesh = UnityEngine.Mesh;

namespace BDSE.EditorTools
{
    /// <summary>
    /// Generates mobile-friendly procedural PBR textures, dedicated matte URP materials
    /// (zero MaterialPropertyBlock/SRP-batcher color bugs), and real multi-tier pine &
    /// organic broadleaf tree meshes for European highways and cityscapes.
    /// </summary>
    public static class RealisticPropsAssetGenerator
    {
        private const string TexDir = "Assets/_BDSE/Art/Shared/Textures";
        private const string MatDir = "Assets/_BDSE/Art/Shared/Materials";
        private const string MeshDir = "Assets/_BDSE/Art/World";

        [MenuItem("BDSE/Generate Realistic Prop Assets")]
        public static string GenerateAll()
        {
            Directory.CreateDirectory(TexDir);
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(MeshDir);

            // 1. Procedural textures
            var barkTex = WriteBarkTexture($"{TexDir}/Tex_Bark_Albedo.png");
            var pineTex = WriteFoliageTexture($"{TexDir}/Tex_PineFoliage_Albedo.png", new Color(0.11f, 0.21f, 0.11f), new Color(0.20f, 0.34f, 0.17f), 11);
            var leafTex = WriteFoliageTexture($"{TexDir}/Tex_Broadleaf_Albedo.png", new Color(0.16f, 0.28f, 0.12f), new Color(0.32f, 0.44f, 0.19f), 27);
            var facadeTex = WriteFacadeTexture($"{TexDir}/Tex_Facade_Albedo.png", $"{TexDir}/Tex_Facade_Normal.png", out string facadeNormalPath);
            var roofTex = WriteRoofTexture($"{TexDir}/Tex_Roof_Albedo.png");

            AssetDatabase.Refresh();

            ConfigureTexture($"{TexDir}/Tex_Bark_Albedo.png", false);
            ConfigureTexture($"{TexDir}/Tex_PineFoliage_Albedo.png", false);
            ConfigureTexture($"{TexDir}/Tex_Broadleaf_Albedo.png", false);
            ConfigureTexture($"{TexDir}/Tex_Facade_Albedo.png", false);
            ConfigureTexture(facadeNormalPath, true);
            ConfigureTexture($"{TexDir}/Tex_Roof_Albedo.png", false);

            var barkMap = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/Tex_Bark_Albedo.png");
            var pineMap = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/Tex_PineFoliage_Albedo.png");
            var leafMap = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/Tex_Broadleaf_Albedo.png");
            var facadeMap = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/Tex_Facade_Albedo.png");
            var facadeNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(facadeNormalPath);
            var roofMap = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/Tex_Roof_Albedo.png");

            // 2. Dedicated URP Lit materials (matte roughness for natural realism, SRP Batcher safe!)
            var litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            CreateOrUpdateMaterial($"{MatDir}/Mat_TreeBark.mat", litShader, barkMap, null, Color.white, 0.05f, 0f, new Vector2(2f, 2f));
            CreateOrUpdateMaterial($"{MatDir}/Mat_PineFoliage.mat", litShader, pineMap, null, Color.white, 0.06f, 0f, new Vector2(2f, 2f));
            CreateOrUpdateMaterial($"{MatDir}/Mat_BroadleafFoliage.mat", litShader, leafMap, null, Color.white, 0.09f, 0f, new Vector2(2f, 2f));
            CreateOrUpdateMaterial($"{MatDir}/Mat_BuildingFacade.mat", litShader, facadeMap, facadeNormal, new Color(0.92f, 0.89f, 0.83f), 0.24f, 0f, new Vector2(2f, 1.5f));
            CreateOrUpdateMaterial($"{MatDir}/Mat_BuildingFacadeWarm.mat", litShader, facadeMap, facadeNormal, new Color(0.86f, 0.72f, 0.60f), 0.22f, 0f, new Vector2(2f, 1.5f));
            CreateOrUpdateMaterial($"{MatDir}/Mat_BuildingFacadeCool.mat", litShader, facadeMap, facadeNormal, new Color(0.76f, 0.80f, 0.83f), 0.26f, 0.05f, new Vector2(2f, 1.5f));
            CreateOrUpdateMaterial($"{MatDir}/Mat_BuildingRoof.mat", litShader, roofMap, null, new Color(0.32f, 0.31f, 0.33f), 0.12f, 0f, new Vector2(3f, 3f));
            CreateOrUpdateMaterial($"{MatDir}/Mat_BuildingRoofClay.mat", litShader, roofMap, null, new Color(0.58f, 0.31f, 0.22f), 0.12f, 0f, new Vector2(3f, 3f));

            // 3. Real multi-tier pine & organic broadleaf canopy meshes
            BuildPineCanopyMesh($"{MeshDir}/Mesh_Tree_Pine.asset");
            BuildBroadleafCanopyMesh($"{MeshDir}/Mesh_Tree_Broadleaf.asset");
            BuildGableRoofMesh($"{MeshDir}/Mesh_Roof_Gable.asset");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "REALISTIC_PROPS_ASSETS_OK textures=6 materials=8 meshes=3";
        }

        private static void ConfigureTexture(string path, bool isNormal)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;
            imp.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.filterMode = FilterMode.Bilinear;
            imp.mipmapEnabled = true;
            imp.maxTextureSize = 256;
            imp.SaveAndReimport();
        }

        private static void CreateOrUpdateMaterial(string path, Shader shader, Texture2D albedo, Texture2D normal, Color tint, float smoothness, float metallic, Vector2 tiling)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            if (mat.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap", albedo); mat.SetTextureScale("_BaseMap", tiling); }
            if (mat.HasProperty("_MainTex")) { mat.SetTexture("_MainTex", albedo); mat.SetTextureScale("_MainTex", tiling); }
            if (normal != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetTextureScale("_BumpMap", tiling);
                mat.SetFloat("_BumpScale", 0.65f);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
        }

        private static string WriteBarkTexture(string path)
        {
            const int sz = 128;
            var tex = new Texture2D(sz, sz, TextureFormat.RGB24, false);
            var cols = new Color[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float u = x / (float)sz;
                    float v = y / (float)sz;
                    float furrow = Mathf.PerlinNoise(u * 18f, v * 4.5f) * 0.65f + Mathf.PerlinNoise(u * 42f, v * 12f) * 0.35f;
                    Color dark = new Color(0.16f, 0.11f, 0.08f);
                    Color light = new Color(0.32f, 0.23f, 0.16f);
                    cols[y * sz + x] = Color.Lerp(dark, light, furrow);
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return path;
        }

        private static string WriteFoliageTexture(string path, Color dark, Color light, int seed)
        {
            const int sz = 128;
            var tex = new Texture2D(sz, sz, TextureFormat.RGB24, false);
            var cols = new Color[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float u = x / (float)sz;
                    float v = y / (float)sz;
                    float n1 = Mathf.PerlinNoise(u * 9f + seed, v * 9f + seed);
                    float n2 = Mathf.PerlinNoise(u * 26f + seed * 2, v * 26f);
                    float n = Mathf.Clamp01(n1 * 0.6f + n2 * 0.4f);
                    Color c = Color.Lerp(dark, light, n);
                    if (n < 0.26f) c *= 0.68f; // deep inner leaf shadow AO
                    cols[y * sz + x] = c;
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return path;
        }

        private static string WriteFacadeTexture(string albedoPath, string normalPath, out string outNormal)
        {
            const int sz = 256;
            var albedo = new Texture2D(sz, sz, TextureFormat.RGB24, false);
            var normal = new Texture2D(sz, sz, TextureFormat.RGB24, false);
            var aCols = new Color[sz * sz];
            var nCols = new Color[sz * sz];

            Color wall = new Color(0.84f, 0.82f, 0.78f);
            Color ledge = new Color(0.68f, 0.67f, 0.64f);
            Color frame = new Color(0.92f, 0.92f, 0.90f);
            Color glassDark = new Color(0.14f, 0.20f, 0.26f);
            Color glassHi = new Color(0.26f, 0.36f, 0.44f);
            Color shopBg = new Color(0.24f, 0.24f, 0.25f);

            int floors = 4;
            int colsPerFloor = 4;
            int fw = sz / colsPerFloor;
            int fh = sz / floors;

            for (int y = 0; y < sz; y++)
            {
                int floorIdx = y / fh;
                int ly = y % fh;
                for (int x = 0; x < sz; x++)
                {
                    int lx = x % fw;
                    float noise = (Mathf.PerlinNoise(x * 0.12f, y * 0.12f) - 0.5f) * 0.06f;
                    Color c = wall + new Color(noise, noise, noise);
                    Vector3 n = new Vector3(0f, 0f, 1f);

                    // Horizontal concrete floor band
                    if (ly < 4 || ly >= fh - 2)
                    {
                        c = ledge;
                        n = new Vector3(0f, ly < 4 ? -0.35f : 0.35f, 0.93f).normalized;
                    }
                    else
                    {
                        int wx0 = 14, wx1 = fw - 14;
                        int wy0 = floorIdx == 0 ? 6 : 16;
                        int wy1 = fh - 10;

                        if (lx >= wx0 && lx <= wx1 && ly >= wy0 && ly <= wy1)
                        {
                            // Window frame border
                            if (lx <= wx0 + 2 || lx >= wx1 - 2 || ly <= wy0 + 2 || ly >= wy1 - 2 ||
                                Mathf.Abs(lx - (wx0 + wx1) / 2) <= 1)
                            {
                                c = frame;
                                n = new Vector3(0f, 0f, 1f);
                            }
                            else
                            {
                                float skyGrad = (ly - wy0) / (float)(wy1 - wy0);
                                c = floorIdx == 0
                                    ? Color.Lerp(shopBg, glassDark, skyGrad * 0.7f)
                                    : Color.Lerp(glassDark, glassHi, skyGrad * 0.85f);
                                // Recessed glass normal edge
                                if (lx < wx0 + 6) n.x = -0.3f;
                                else if (lx > wx1 - 6) n.x = 0.3f;
                                if (ly < wy0 + 6) n.y = -0.3f;
                                else if (ly > wy1 - 6) n.y = 0.3f;
                                n.Normalize();
                            }
                        }
                    }

                    aCols[y * sz + x] = c;
                    nCols[y * sz + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f);
                }
            }

            albedo.SetPixels(aCols);
            albedo.Apply();
            File.WriteAllBytes(albedoPath, albedo.EncodeToPNG());
            normal.SetPixels(nCols);
            normal.Apply();
            File.WriteAllBytes(normalPath, normal.EncodeToPNG());
            Object.DestroyImmediate(albedo);
            Object.DestroyImmediate(normal);
            outNormal = normalPath;
            return albedoPath;
        }

        private static string WriteRoofTexture(string path)
        {
            const int sz = 128;
            var tex = new Texture2D(sz, sz, TextureFormat.RGB24, false);
            var cols = new Color[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                int row = y / 16;
                int ly = y % 16;
                for (int x = 0; x < sz; x++)
                {
                    int lx = (x + (row % 2) * 8) % 16;
                    float shade = 0.85f + (ly / 16f) * 0.22f;
                    if (ly < 2 || lx < 1) shade *= 0.62f;
                    float n = (Mathf.PerlinNoise(x * 0.2f, y * 0.2f) - 0.5f) * 0.1f;
                    float v = Mathf.Clamp01(0.75f * shade + n);
                    cols[y * sz + x] = new Color(v, v, v);
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return path;
        }

        private static void BuildPineCanopyMesh(string path)
        {
            var verts = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var tris = new System.Collections.Generic.List<int>();

            // 3 stacked tapered irregular pine whorls (European spruce silhouette)
            AddConeTier(verts, uvs, tris, 1.55f, 3.65f, 2.55f, 0.25f, 10, 0f);
            AddConeTier(verts, uvs, tris, 3.05f, 5.25f, 2.05f, 0.18f, 10, 0.31f);
            AddConeTier(verts, uvs, tris, 4.55f, 6.85f, 1.40f, 0.04f, 10, 0.62f);

            SaveMesh(path, "Mesh_Tree_Pine", verts, uvs, tris);
        }

        private static void AddConeTier(System.Collections.Generic.List<Vector3> verts, System.Collections.Generic.List<Vector2> uvs,
            System.Collections.Generic.List<int> tris, float yBottom, float yTop, float rBottom, float rTop, int segs, float phase)
        {
            int start = verts.Count;
            for (int i = 0; i <= segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f + phase;
                float wob = (i % 2 == 0) ? 1.08f : 0.86f; // jagged spruce branch skirt
                float drop = (i % 2 == 0) ? -0.18f : 0.12f;
                verts.Add(new Vector3(Mathf.Cos(a) * rBottom * wob, yBottom + drop, Mathf.Sin(a) * rBottom * wob));
                uvs.Add(new Vector2(i / (float)segs * 2f, 0f));
            }
            int topStart = verts.Count;
            for (int i = 0; i <= segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f + phase;
                verts.Add(new Vector3(Mathf.Cos(a) * rTop, yTop, Mathf.Sin(a) * rTop));
                uvs.Add(new Vector2(i / (float)segs * 2f, 1f));
            }
            int centerBot = verts.Count;
            verts.Add(new Vector3(0f, yBottom + 0.15f, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));

            for (int i = 0; i < segs; i++)
            {
                int b0 = start + i;
                int b1 = b0 + 1;
                int t0 = topStart + i;
                int t1 = t0 + 1;
                tris.Add(b0); tris.Add(t0); tris.Add(b1);
                tris.Add(b1); tris.Add(t0); tris.Add(t1);
                tris.Add(b1); tris.Add(centerBot); tris.Add(b0);
            }
        }

        private static void BuildBroadleafCanopyMesh(string path)
        {
            var verts = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var tris = new System.Collections.Generic.List<int>();

            // 4 overlapping perturbed foliage lobes (natural oak/beech crown, NOT a lollipop!)
            AddLobe(verts, uvs, tris, new Vector3(0f, 4.4f, 0f), new Vector3(2.2f, 1.9f, 2.2f));
            AddLobe(verts, uvs, tris, new Vector3(1.1f, 3.8f, 0.6f), new Vector3(1.55f, 1.35f, 1.55f));
            AddLobe(verts, uvs, tris, new Vector3(-1.0f, 3.9f, -0.5f), new Vector3(1.5f, 1.3f, 1.45f));
            AddLobe(verts, uvs, tris, new Vector3(0.1f, 5.45f, -0.25f), new Vector3(1.45f, 1.25f, 1.4f));

            SaveMesh(path, "Mesh_Tree_Broadleaf", verts, uvs, tris);
        }

        private static void AddLobe(System.Collections.Generic.List<Vector3> verts, System.Collections.Generic.List<Vector2> uvs,
            System.Collections.Generic.List<int> tris, Vector3 center, Vector3 radii)
        {
            const int rings = 5;
            const int segs = 8;
            int baseIdx = verts.Count;

            for (int r = 0; r <= rings; r++)
            {
                float phi = (r / (float)rings) * Mathf.PI;
                for (int s = 0; s <= segs; s++)
                {
                    float theta = (s / (float)segs) * Mathf.PI * 2f;
                    Vector3 dir = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                    float bump = 0.86f + 0.24f * Mathf.PerlinNoise(dir.x * 2.1f + 3.7f, dir.z * 2.1f + dir.y * 1.8f);
                    verts.Add(center + Vector3.Scale(dir * bump, radii));
                    uvs.Add(new Vector2(s / (float)segs, r / (float)rings));
                }
            }

            int stride = segs + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = baseIdx + r * stride + s;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }
        }

        private static void BuildGableRoofMesh(string path)
        {
            // Solid pitched European gable roof prism with auto-verified outward winding
            float x = 0.56f, z = 0.56f;
            var verts = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var tris = new System.Collections.Generic.List<int>();

            AddOutwardQuad(verts, uvs, tris,
                new Vector3(-x, 0f, -z), new Vector3(-x, 0f, z),
                new Vector3(0f, 1f, z), new Vector3(0f, 1f, -z),
                new Vector3(-1f, 0.56f, 0f), 2f, 1f);
            AddOutwardQuad(verts, uvs, tris,
                new Vector3(x, 0f, z), new Vector3(x, 0f, -z),
                new Vector3(0f, 1f, -z), new Vector3(0f, 1f, z),
                new Vector3(1f, 0.56f, 0f), 2f, 1f);
            AddOutwardTri(verts, uvs, tris,
                new Vector3(-x, 0f, z), new Vector3(x, 0f, z), new Vector3(0f, 1f, z),
                Vector3.forward);
            AddOutwardTri(verts, uvs, tris,
                new Vector3(x, 0f, -z), new Vector3(-x, 0f, -z), new Vector3(0f, 1f, -z),
                Vector3.back);

            SaveMesh(path, "Mesh_Roof_Gable", verts, uvs, tris);
        }

        private static void AddOutwardQuad(System.Collections.Generic.List<Vector3> verts, System.Collections.Generic.List<Vector2> uvs,
            System.Collections.Generic.List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, float uScale, float vScale)
        {
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(uScale, 0f));
            uvs.Add(new Vector2(uScale, vScale)); uvs.Add(new Vector2(0f, vScale));
            bool flip = Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f;
            if (!flip) { tris.Add(i); tris.Add(i + 1); tris.Add(i + 2); tris.Add(i); tris.Add(i + 2); tris.Add(i + 3); }
            else       { tris.Add(i); tris.Add(i + 2); tris.Add(i + 1); tris.Add(i); tris.Add(i + 3); tris.Add(i + 2); }
        }

        private static void AddOutwardTri(System.Collections.Generic.List<Vector3> verts, System.Collections.Generic.List<Vector2> uvs,
            System.Collections.Generic.List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f)); uvs.Add(new Vector2(0.5f, 1f));
            bool flip = Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f;
            if (!flip) { tris.Add(i); tris.Add(i + 1); tris.Add(i + 2); }
            else       { tris.Add(i); tris.Add(i + 2); tris.Add(i + 1); }
        }

        private static void SaveMesh(string path, string name, System.Collections.Generic.List<Vector3> verts,
            System.Collections.Generic.List<Vector2> uvs, System.Collections.Generic.List<int> tris)
        {
            var mesh = new UMesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            if (AssetDatabase.LoadAssetAtPath<UMesh>(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }
            AssetDatabase.CreateAsset(mesh, path);
        }
    }
}
