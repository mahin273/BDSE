using UnityEngine;

namespace BDSE.Traffic
{
    /// <summary>
    /// Updates 3 lamp renderers (Red, Yellow, Green) from TrafficLightController using MaterialPropertyBlock
    /// (no material instances or runtime allocations).
    /// </summary>
    public sealed class TrafficLightVisual : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField] private TrafficLightController controller;
        [SerializeField] private Renderer redLamp;
        [SerializeField] private Renderer yellowLamp;
        [SerializeField] private Renderer greenLamp;

        private MaterialPropertyBlock _mpb;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            if (controller == null)
            {
                controller = GetComponent<TrafficLightController>();
            }
        }

        private void OnEnable()
        {
            if (controller != null)
            {
                controller.OnStateChanged += ApplyState;
                ApplyState(controller.State);
            }
        }

        private void OnDisable()
        {
            if (controller != null)
            {
                controller.OnStateChanged -= ApplyState;
            }
        }

        private void ApplyState(TrafficLightState state)
        {
            SetLamp(redLamp, state == TrafficLightState.Red ? new Color(1f, 0.15f, 0.1f) : new Color(0.18f, 0.04f, 0.04f));
            SetLamp(yellowLamp, state == TrafficLightState.Yellow ? new Color(1f, 0.85f, 0.1f) : new Color(0.18f, 0.14f, 0.02f));
            SetLamp(greenLamp, state == TrafficLightState.Green ? new Color(0.15f, 0.95f, 0.25f) : new Color(0.04f, 0.18f, 0.05f));
        }

        private void SetLamp(Renderer r, Color color)
        {
            if (r == null)
            {
                return;
            }

            if (_mpb == null)
            {
                _mpb = new MaterialPropertyBlock();
            }

            r.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, color);
            _mpb.SetColor(ColorId, color);
            r.SetPropertyBlock(_mpb);
        }
    }
}
