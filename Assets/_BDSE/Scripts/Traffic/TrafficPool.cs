using System.Collections.Generic;
using UnityEngine;

namespace BDSE.Traffic
{
    /// <summary>
    /// Pre-allocated pool for AI traffic vehicles (target 10-15 active on minimum phone).
    /// </summary>
    public sealed class TrafficPool : MonoBehaviour
    {
        [SerializeField] private TrafficVehicle vehiclePrefab;
        [SerializeField] private Material fallbackMaterial;
        [SerializeField, Range(4, 30)] private int poolSize = 15;

        private readonly List<TrafficVehicle> _all = new List<TrafficVehicle>(32);
        private readonly Stack<TrafficVehicle> _available = new Stack<TrafficVehicle>(32);

        public int TotalCapacity => _all.Count;
        public int AvailableCount => _available.Count;
        public int ActiveCount => _all.Count - _available.Count;

        private void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (_all.Count > 0)
            {
                return;
            }

            for (int i = 0; i < poolSize; i++)
            {
                TrafficVehicle vehicle = CreateVehicle(i);
                vehicle.DeactivateToPool();
                _all.Add(vehicle);
                _available.Push(vehicle);
            }
        }

        public TrafficVehicle Rent()
        {
            EnsureInitialized();
            return _available.Count > 0 ? _available.Pop() : null;
        }

        public void Release(TrafficVehicle vehicle)
        {
            if (vehicle == null || !vehicle.IsActive)
            {
                return;
            }

            vehicle.DeactivateToPool();
            _available.Push(vehicle);
        }

        public void ReleaseAll()
        {
            _available.Clear();
            for (int i = 0; i < _all.Count; i++)
            {
                TrafficVehicle v = _all[i];
                if (v != null)
                {
                    v.DeactivateToPool();
                    _available.Push(v);
                }
            }
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly Color[] RealisticCarColors =
        {
            new Color(0.76f, 0.78f, 0.80f), // Metallic Silver
            new Color(0.18f, 0.21f, 0.26f), // Graphite Slate
            new Color(0.88f, 0.88f, 0.86f), // Pearl White
            new Color(0.14f, 0.22f, 0.36f), // Midnight Blue
            new Color(0.46f, 0.14f, 0.16f), // Deep Burgundy
            new Color(0.24f, 0.28f, 0.25f)  // Forest Grey
        };

        private TrafficVehicle CreateVehicle(int index)
        {
            if (vehiclePrefab != null)
            {
                TrafficVehicle inst = Instantiate(vehiclePrefab, transform);
                inst.name = $"TrafficCar_{index:D2}";
                return inst;
            }

            // Sleek multi-part low-poly European sedan (far better than a flat box, still tiny poly count)
            var root = new GameObject($"TrafficCar_{index:D2}");
            root.transform.SetParent(transform, false);

            Material bodyMat = fallbackMaterial;
            if (bodyMat == null)
            {
                Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                bodyMat = new Material(lit);
                bodyMat.SetFloat("_Metallic", 0.45f);
                bodyMat.SetFloat("_Smoothness", 0.72f);
            }

            Color paint = RealisticCarColors[index % RealisticCarColors.Length];
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor(BaseColorId, paint);
            mpb.SetColor(ColorId, paint);

            // Lower chassis
            var chassis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chassis.name = "Chassis";
            chassis.transform.SetParent(root.transform, false);
            chassis.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            chassis.transform.localScale = new Vector3(1.86f, 0.62f, 4.45f);
            var cRend = chassis.GetComponent<MeshRenderer>();
            cRend.sharedMaterial = bodyMat;
            cRend.SetPropertyBlock(mpb);
            RemoveColliderSafe(chassis);

            // Upper cabin
            var cabin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cabin.name = "Cabin";
            cabin.transform.SetParent(root.transform, false);
            cabin.transform.localPosition = new Vector3(0f, 0.72f, -0.22f);
            cabin.transform.localScale = new Vector3(1.62f, 0.56f, 2.35f);
            var cabRend = cabin.GetComponent<MeshRenderer>();
            cabRend.sharedMaterial = bodyMat;
            cabRend.SetPropertyBlock(mpb);
            RemoveColliderSafe(cabin);

            // Dark glass wrap
            var glassMpb = new MaterialPropertyBlock();
            glassMpb.SetColor(BaseColorId, new Color(0.08f, 0.11f, 0.14f));
            glassMpb.SetColor(ColorId, new Color(0.08f, 0.11f, 0.14f));
            var glass = GameObject.CreatePrimitive(PrimitiveType.Cube);
            glass.name = "Windows";
            glass.transform.SetParent(root.transform, false);
            glass.transform.localPosition = new Vector3(0f, 0.70f, -0.22f);
            glass.transform.localScale = new Vector3(1.66f, 0.36f, 2.15f);
            var gRend = glass.GetComponent<MeshRenderer>();
            gRend.sharedMaterial = bodyMat;
            gRend.SetPropertyBlock(glassMpb);
            RemoveColliderSafe(glass);

            // 4 Wheels
            var wheelMpb = new MaterialPropertyBlock();
            wheelMpb.SetColor(BaseColorId, new Color(0.11f, 0.11f, 0.12f));
            wheelMpb.SetColor(ColorId, new Color(0.11f, 0.11f, 0.12f));
            Vector3[] wPos =
            {
                new Vector3(-0.88f, -0.18f,  1.32f),
                new Vector3( 0.88f, -0.18f,  1.32f),
                new Vector3(-0.88f, -0.18f, -1.32f),
                new Vector3( 0.88f, -0.18f, -1.32f)
            };
            for (int w = 0; w < 4; w++)
            {
                var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.name = $"Wheel_{w}";
                wheel.transform.SetParent(root.transform, false);
                wheel.transform.localPosition = wPos[w];
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                wheel.transform.localScale = new Vector3(0.62f, 0.14f, 0.62f);
                var wRend = wheel.GetComponent<MeshRenderer>();
                wRend.sharedMaterial = bodyMat;
                wRend.SetPropertyBlock(wheelMpb);
                RemoveColliderSafe(wheel);
            }

            // Headlights & Taillights
            var hlMpb = new MaterialPropertyBlock();
            hlMpb.SetColor(BaseColorId, new Color(0.98f, 0.95f, 0.82f));
            hlMpb.SetColor(ColorId, new Color(0.98f, 0.95f, 0.82f));
            var tlMpb = new MaterialPropertyBlock();
            tlMpb.SetColor(BaseColorId, new Color(0.86f, 0.10f, 0.08f));
            tlMpb.SetColor(ColorId, new Color(0.86f, 0.10f, 0.08f));

            AddCarLamp(root.transform, "HL_L", new Vector3(-0.62f, 0.22f,  2.24f), bodyMat, hlMpb);
            AddCarLamp(root.transform, "HL_R", new Vector3( 0.62f, 0.22f,  2.24f), bodyMat, hlMpb);
            AddCarLamp(root.transform, "TL_L", new Vector3(-0.62f, 0.26f, -2.24f), bodyMat, tlMpb);
            AddCarLamp(root.transform, "TL_R", new Vector3( 0.62f, 0.26f, -2.24f), bodyMat, tlMpb);

            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.35f, 0f);
            box.size = new Vector3(1.88f, 1.35f, 4.45f);

            return root.AddComponent<TrafficVehicle>();
        }

        private static void AddCarLamp(Transform parent, string name, Vector3 pos, Material mat, MaterialPropertyBlock mpb)
        {
            var lamp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lamp.name = name;
            lamp.transform.SetParent(parent, false);
            lamp.transform.localPosition = pos;
            lamp.transform.localScale = new Vector3(0.32f, 0.14f, 0.06f);
            var r = lamp.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.SetPropertyBlock(mpb);
            RemoveColliderSafe(lamp);
        }

        private static void RemoveColliderSafe(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col == null) return;
            if (Application.isPlaying) Destroy(col);
            else DestroyImmediate(col);
        }
    }
}
