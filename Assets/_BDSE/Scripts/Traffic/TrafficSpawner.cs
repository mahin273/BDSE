using System.Collections.Generic;
using BDSE.Route;
using UnityEngine;

namespace BDSE.Traffic
{
    /// <summary>
    /// Maintains target density of pooled TrafficVehicles on registered SplineLanePaths.
    /// Spawns outside minSpawnDistance and recycles beyond maxDespawnDistance (zero allocations in Update).
    /// </summary>
    public sealed class TrafficSpawner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TrafficPool pool;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private SplineLanePath[] lanes;

        [Header("Density & Range")]
        [SerializeField, Range(0, 15)] private int targetActiveCount = 12;
        [SerializeField, Min(30f)] private float minSpawnDistanceMeters = 90f;
        [SerializeField, Min(120f)] private float maxDespawnDistanceMeters = 450f;
        [SerializeField, Min(4f)] private float defaultCruiseSpeedMps = 13.8f;
        [SerializeField, Range(0.25f, 3f)] private float updateIntervalSeconds = 0.75f;

        private readonly List<TrafficVehicle> _active = new List<TrafficVehicle>(20);
        private float _timer;
        private int _nextLaneIndex;

        public int ActiveVehicleCount => _active.Count;

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f)
            {
                return;
            }

            _timer = updateIntervalSeconds;
            DespawnFarOrFinished();
            SpawnIfNeeded();
        }

        private void DespawnFarOrFinished()
        {
            if (playerTransform == null || pool == null)
            {
                return;
            }

            Vector3 playerPos = playerTransform.position;
            float maxDistSqr = maxDespawnDistanceMeters * maxDespawnDistanceMeters;

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                TrafficVehicle v = _active[i];
                if (v == null || !v.IsActive)
                {
                    _active.RemoveAt(i);
                    continue;
                }

                float distSqr = (v.transform.position - playerPos).sqrMagnitude;
                bool finished = v.Lane != null && !v.Lane.IsLoop && v.DistanceAlongLane >= v.Lane.TotalLengthMeters - 0.5f;

                if (distSqr > maxDistSqr || finished)
                {
                    _active.RemoveAt(i);
                    pool.Release(v);
                }
            }
        }

        private void SpawnIfNeeded()
        {
            if (pool == null || playerTransform == null || lanes == null || lanes.Length == 0)
            {
                return;
            }

            if (_active.Count >= targetActiveCount)
            {
                return;
            }

            SplineLanePath lane = lanes[_nextLaneIndex % lanes.Length];
            _nextLaneIndex++;
            if (lane == null || lane.TotalLengthMeters < 10f)
            {
                return;
            }

            float candidateDist = Random.Range(0f, lane.TotalLengthMeters);
            if (!lane.EvaluateAtDistance(candidateDist, out Vector3 candidatePos, out _, out _))
            {
                return;
            }

            float sqrDistToPlayer = (candidatePos - playerTransform.position).sqrMagnitude;
            if (sqrDistToPlayer < minSpawnDistanceMeters * minSpawnDistanceMeters ||
                sqrDistToPlayer > maxDespawnDistanceMeters * maxDespawnDistanceMeters)
            {
                return;
            }

            TrafficVehicle vehicle = pool.Rent();
            if (vehicle == null)
            {
                return;
            }

            vehicle.ActivateOnLane(lane, candidateDist, defaultCruiseSpeedMps);
            _active.Add(vehicle);
        }
    }
}
