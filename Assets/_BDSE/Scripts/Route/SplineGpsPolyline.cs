using UnityEngine;

namespace BDSE.Route
{
    /// <summary>
    /// Populates a LineRenderer polyline from a SplineLanePath so GPS lines follow curved roads accurately.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class SplineGpsPolyline : MonoBehaviour
    {
        [SerializeField] private SplineLanePath lanePath;
        [SerializeField, Range(8, 256)] private int sampleCount = 96;
        [SerializeField] private float heightOffset = 0.22f;
        [SerializeField] private float width = 0.55f;

        private LineRenderer _line;
        private Vector3[] _points;

        private void Awake()
        {
            _line = GetComponent<LineRenderer>();
            RebuildPolyline();
        }

        public int RebuildPolyline()
        {
            if (_line == null) _line = GetComponent<LineRenderer>();
            if (lanePath == null)
            {
                _line.positionCount = 0;
                return 0;
            }

            lanePath.RefreshCache();
            float length = lanePath.TotalLengthMeters;
            if (length < 1f)
            {
                _line.positionCount = 0;
                return 0;
            }

            int count = Mathf.Max(2, sampleCount);
            if (_points == null || _points.Length != count)
            {
                _points = new Vector3[count];
            }

            for (int i = 0; i < count; i++)
            {
                float d = (i / (float)(count - 1)) * length;
                lanePath.EvaluateAtDistance(d, out Vector3 p, out _, out _);
                p.y += heightOffset;
                _points[i] = p;
            }

            _line.useWorldSpace = true;
            _line.positionCount = count;
            _line.startWidth = width;
            _line.endWidth = width;
            _line.SetPositions(_points);
            return count;
        }
    }
}
