using UnityEngine;

namespace BDSE.Passenger
{
    /// <summary>
    /// Lightweight ambient pedestrian patrolling between two endpoints near a bus stop or zebra crossing.
    /// Zero allocations in Update.
    /// </summary>
    public sealed class CrossingPedestrian : MonoBehaviour
    {
        [SerializeField] private float walkSpeedMps = 1.35f;

        private Vector3 _pointA;
        private Vector3 _pointB;
        private bool _toB = true;
        private bool _active;

        public bool IsActive => _active;

        public void Activate(Vector3 start, Vector3 end, float speedMps = 1.35f)
        {
            _pointA = start;
            _pointB = end;
            walkSpeedMps = Mathf.Max(0.4f, speedMps);
            _toB = true;
            _active = true;
            transform.position = start;
            gameObject.SetActive(true);
        }

        public void Deactivate()
        {
            _active = false;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!_active)
            {
                return;
            }

            Vector3 target = _toB ? _pointB : _pointA;
            Vector3 next = Vector3.MoveTowards(transform.position, target, walkSpeedMps * Time.deltaTime);
            Vector3 dir = next - transform.position;
            if (dir.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }

            transform.position = next;
            if ((next - target).sqrMagnitude < 0.04f)
            {
                _toB = !_toB;
            }
        }
    }
}
