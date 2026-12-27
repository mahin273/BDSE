using System.Collections.Generic;
using UnityEngine;

namespace BDSE.Passenger
{
    /// <summary>
    /// Fixed-capacity pool of placeholder capsule passengers to avoid runtime Instantiate/Destroy.
    /// </summary>
    public sealed class PassengerPool : MonoBehaviour
    {
        [SerializeField] private PassengerAgent passengerPrefab;
        [SerializeField] private Material fallbackMaterial;
        [SerializeField, Range(4, 64)] private int poolSize = 24;

        private readonly List<PassengerAgent> _all = new List<PassengerAgent>(64);
        private readonly Stack<PassengerAgent> _available = new Stack<PassengerAgent>(64);

        public int TotalCapacity => _all.Count;
        public int AvailableCount => _available.Count;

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
                PassengerAgent agent = CreateAgent(i);
                agent.ReturnToPool();
                _all.Add(agent);
                _available.Push(agent);
            }
        }

        public PassengerAgent Rent()
        {
            EnsureInitialized();
            if (_available.Count == 0)
            {
                return null;
            }

            return _available.Pop();
        }

        public void Release(PassengerAgent agent)
        {
            if (agent == null || agent.State == PassengerState.Pooled)
            {
                return;
            }

            agent.ReturnToPool();
            _available.Push(agent);
        }

        public void ReleaseAll()
        {
            _available.Clear();
            for (int i = 0; i < _all.Count; i++)
            {
                PassengerAgent agent = _all[i];
                if (agent != null)
                {
                    agent.ReturnToPool();
                    _available.Push(agent);
                }
            }
        }

        private PassengerAgent CreateAgent(int index)
        {
            if (passengerPrefab != null)
            {
                PassengerAgent inst = Instantiate(passengerPrefab, transform);
                inst.name = $"Passenger_{index:D2}";
                return inst;
            }

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = $"Passenger_{index:D2}";
            go.transform.SetParent(transform, false);
            go.transform.localScale = new Vector3(0.42f, 0.85f, 0.42f);

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            if (fallbackMaterial != null)
            {
                go.GetComponent<MeshRenderer>().sharedMaterial = fallbackMaterial;
            }

            return go.AddComponent<PassengerAgent>();
        }
    }
}
