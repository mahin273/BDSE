using UnityEngine;

namespace BDSE.Passenger
{
    /// <summary>
    /// Pooled visual agent that walks between curb queue points and bus doors with zero allocations.
    /// </summary>
    public sealed class PassengerAgent : MonoBehaviour
    {
        [SerializeField, Min(0.5f)] private float walkSpeedMps = 2.0f;

        private PassengerState _state = PassengerState.Pooled;
        private Vector3 _targetPosition;
        private bool _hasReachedTarget;

        public PassengerState State => _state;
        public bool HasReachedTarget => _hasReachedTarget;

        public void SetWaiting(Vector3 worldPosition, Quaternion rotation)
        {
            transform.SetPositionAndRotation(worldPosition, rotation);
            _targetPosition = worldPosition;
            _hasReachedTarget = true;
            _state = PassengerState.Waiting;
            gameObject.SetActive(true);
        }

        public void MoveTo(Vector3 targetWorldPosition, PassengerState movingState)
        {
            _targetPosition = targetWorldPosition;
            _hasReachedTarget = false;
            _state = movingState;
            gameObject.SetActive(true);
        }

        public void ReturnToPool()
        {
            _state = PassengerState.Pooled;
            _hasReachedTarget = true;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (_state != PassengerState.Boarding && _state != PassengerState.Alighting)
            {
                return;
            }

            Vector3 current = transform.position;
            Vector3 next = Vector3.MoveTowards(current, _targetPosition, walkSpeedMps * Time.deltaTime);
            Vector3 delta = next - current;
            if (delta.sqrMagnitude > 0.0001f)
            {
                transform.forward = new Vector3(delta.x, 0f, delta.z).normalized;
            }

            transform.position = next;

            if ((_targetPosition - next).sqrMagnitude <= 0.04f)
            {
                _hasReachedTarget = true;
            }
        }
    }
}
