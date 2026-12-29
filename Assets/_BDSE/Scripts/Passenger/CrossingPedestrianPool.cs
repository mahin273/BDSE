using System.Collections.Generic;
using UnityEngine;

namespace BDSE.Passenger
{
    /// <summary>
    /// Pre-allocated pool for ambient stop/crossing pedestrians (mobile-budget safe, zero Update allocs).
    /// </summary>
    public sealed class CrossingPedestrianPool : MonoBehaviour
    {
        [SerializeField] private Material pedestrianMaterial;
        [SerializeField, Range(4, 32)] private int capacity = 16;

        private readonly List<CrossingPedestrian> _all = new List<CrossingPedestrian>(32);
        private readonly Stack<CrossingPedestrian> _available = new Stack<CrossingPedestrian>(32);

        public int TotalCapacity => _all.Count;
        public int AvailableCount => _available.Count;

        private void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (_all.Count > 0) return;

            for (int i = 0; i < capacity; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                go.name = $"AmbientPed_{i:D2}";
                go.transform.SetParent(transform, false);
                go.transform.localScale = new Vector3(0.45f, 0.85f, 0.45f);
                var col = go.GetComponent<Collider>();
                if (col != null)
                {
                    if (Application.isPlaying) Destroy(col);
                    else DestroyImmediate(col);
                }
                if (pedestrianMaterial != null)
                {
                    go.GetComponent<Renderer>().sharedMaterial = pedestrianMaterial;
                }

                var ped = go.AddComponent<CrossingPedestrian>();
                ped.Deactivate();
                _all.Add(ped);
                _available.Push(ped);
            }
        }

        public CrossingPedestrian Rent(Vector3 start, Vector3 end, float speedMps = 1.35f)
        {
            EnsureInitialized();
            if (_available.Count == 0) return null;
            var ped = _available.Pop();
            ped.Activate(start, end, speedMps);
            return ped;
        }

        public void Release(CrossingPedestrian ped)
        {
            if (ped == null || !ped.IsActive) return;
            ped.Deactivate();
            _available.Push(ped);
        }
    }
}
