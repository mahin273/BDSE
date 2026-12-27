using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace BDSE.Route
{
    /// <summary>
    /// Wraps a Unity SplineContainer to sample road/lane positions and tangents by distance.
    /// Shared by GPS guidance and AI traffic lanes. Zero allocations during evaluation.
    /// </summary>
    [RequireComponent(typeof(SplineContainer))]
    public sealed class SplineLanePath : MonoBehaviour
    {
        [SerializeField] private int splineIndex;
        [SerializeField] private bool loop;

        private SplineContainer _container;
        private float _lengthMeters;

        public float TotalLengthMeters => _lengthMeters;
        public bool IsLoop => loop;

        private void Awake()
        {
            RefreshCache();
        }

        public void RefreshCache()
        {
            if (_container == null)
            {
                _container = GetComponent<SplineContainer>();
            }

            if (_container != null && _container.Splines != null && splineIndex >= 0 && splineIndex < _container.Splines.Count)
            {
                _lengthMeters = _container.CalculateLength(splineIndex);
            }
            else
            {
                _lengthMeters = 0f;
            }
        }

        public bool EvaluateAtDistance(float distanceMeters, out Vector3 worldPosition, out Vector3 worldForward, out Vector3 worldUp)
        {
            if (_container == null)
            {
                _container = GetComponent<SplineContainer>();
            }

            if (_container == null || _lengthMeters <= 0.001f || splineIndex < 0 || splineIndex >= _container.Splines.Count)
            {
                worldPosition = transform.position;
                worldForward = transform.forward;
                worldUp = transform.up;
                return false;
            }

            float clampedDist = loop
                ? Mathf.Repeat(distanceMeters, _lengthMeters)
                : Mathf.Clamp(distanceMeters, 0f, _lengthMeters);
            float t = clampedDist / _lengthMeters;

            Spline spline = _container.Splines[splineIndex];
            SplineUtility.Evaluate(spline, t, out float3 localPos, out float3 localTan, out float3 localUp);

            Transform tr = transform;
            worldPosition = tr.TransformPoint(new Vector3(localPos.x, localPos.y, localPos.z));
            Vector3 tanWorld = tr.TransformDirection(new Vector3(localTan.x, localTan.y, localTan.z));
            worldForward = tanWorld.sqrMagnitude > 0.0001f ? tanWorld.normalized : tr.forward;
            Vector3 upWorld = tr.TransformDirection(new Vector3(localUp.x, localUp.y, localUp.z));
            worldUp = upWorld.sqrMagnitude > 0.0001f ? upWorld.normalized : Vector3.up;
            return true;
        }
    }
}
