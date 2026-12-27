using System;
using UnityEngine;

namespace BDSE.Traffic
{
    /// <summary>
    /// Cycles a traffic signal through Green -> Yellow -> Red with zero allocations in Update.
    /// </summary>
    public sealed class TrafficLightController : MonoBehaviour
    {
        [SerializeField] private TrafficLightState initialState = TrafficLightState.Green;
        [SerializeField, Min(1f)] private float greenSeconds = 18f;
        [SerializeField, Min(1f)] private float yellowSeconds = 3f;
        [SerializeField, Min(1f)] private float redSeconds = 18f;

        private TrafficLightState _state;
        private float _timer;

        public TrafficLightState State => _state;
        public bool ShouldStop => _state == TrafficLightState.Red || _state == TrafficLightState.Yellow;

        public event Action<TrafficLightState> OnStateChanged;

        private void Awake()
        {
            SetState(initialState);
        }

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f)
            {
                return;
            }

            switch (_state)
            {
                case TrafficLightState.Green:
                    SetState(TrafficLightState.Yellow);
                    break;
                case TrafficLightState.Yellow:
                    SetState(TrafficLightState.Red);
                    break;
                default:
                    SetState(TrafficLightState.Green);
                    break;
            }
        }

        public void SetState(TrafficLightState nextState)
        {
            _state = nextState;
            _timer = nextState switch
            {
                TrafficLightState.Green => greenSeconds,
                TrafficLightState.Yellow => yellowSeconds,
                _ => redSeconds
            };

            OnStateChanged?.Invoke(_state);
        }
    }
}
