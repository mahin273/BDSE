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

        private TrafficVehicle CreateVehicle(int index)
        {
            if (vehiclePrefab != null)
            {
                TrafficVehicle inst = Instantiate(vehiclePrefab, transform);
                inst.name = $"TrafficCar_{index:D2}";
                return inst;
            }

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = $"TrafficCar_{index:D2}";
            go.transform.SetParent(transform, false);
            go.transform.localScale = new Vector3(1.85f, 1.45f, 4.4f);

            if (fallbackMaterial != null)
            {
                go.GetComponent<MeshRenderer>().sharedMaterial = fallbackMaterial;
            }

            return go.AddComponent<TrafficVehicle>();
        }
    }
}
