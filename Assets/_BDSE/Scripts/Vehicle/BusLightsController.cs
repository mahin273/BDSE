using BDSE.Input;
using BDSE.Streaming;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BDSE.Vehicle
{
    /// <summary>
    /// Controls exterior bus lights: headlights (real SpotLights + glowing lenses), brake lights,
    /// and left/right/hazard amber blinkers using MaterialPropertyBlock (zero allocations).
    /// </summary>
    public sealed class BusLightsController : MonoBehaviour
    {
        private const float BlinkIntervalSeconds = 0.45f;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [Header("Sources")]
        [SerializeField] private BusController busController;
        [SerializeField] private BusInputController inputController;
        [SerializeField] private WeatherDayNightController weatherController;
        [SerializeField] private bool readKeyboardToggle = true;

        [Header("Headlights")]
        [SerializeField] private Light[] headlightSpots;
        [SerializeField] private Renderer[] headlightLenses;

        [Header("Brake Lights")]
        [SerializeField] private Renderer[] brakeLenses;

        [Header("Blinkers")]
        [SerializeField] private Renderer[] leftBlinkerLenses;
        [SerializeField] private Renderer[] rightBlinkerLenses;

        private MaterialPropertyBlock _mpb;
        private bool _headlightsOn;
        private bool _lastNightState;
        private bool _blinkPhase;
        private float _blinkTimer;

        public bool HeadlightsOn => _headlightsOn;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            if (busController == null) busController = GetComponent<BusController>();
            if (weatherController != null)
            {
                _lastNightState = weatherController.IsNight;
                _headlightsOn = _lastNightState;
            }

            ApplyHeadlights();
        }

        private void Update()
        {
            if (readKeyboardToggle)
            {
                Keyboard kb = Keyboard.current;
                if (kb != null && kb.lKey.wasPressedThisFrame)
                {
                    ToggleHeadlights();
                }
            }

            // Auto-switch headlights when day/night flips
            if (weatherController != null && weatherController.IsNight != _lastNightState)
            {
                _lastNightState = weatherController.IsNight;
                SetHeadlights(_lastNightState);
            }

            UpdateBrakeLights();
            UpdateBlinkers(Time.deltaTime);
        }

        public void ToggleHeadlights()
        {
            SetHeadlights(!_headlightsOn);
        }

        public void SetHeadlights(bool on)
        {
            _headlightsOn = on;
            ApplyHeadlights();
        }

        private void ApplyHeadlights()
        {
            if (headlightSpots != null)
            {
                for (int i = 0; i < headlightSpots.Length; i++)
                {
                    if (headlightSpots[i] != null)
                    {
                        headlightSpots[i].enabled = _headlightsOn;
                    }
                }
            }

            Color col = _headlightsOn ? new Color(1f, 0.97f, 0.85f) : new Color(0.28f, 0.28f, 0.26f);
            Color em = _headlightsOn ? new Color(2.2f, 2.1f, 1.7f) : Color.black;
            SetLensGroup(headlightLenses, col, em);
        }

        private void UpdateBrakeLights()
        {
            bool braking = busController != null && (busController.BrakeInput > 0.05f || busController.ParkingBrakeEngaged);
            Color col = braking ? new Color(1f, 0.12f, 0.08f) : (_headlightsOn ? new Color(0.55f, 0.08f, 0.06f) : new Color(0.25f, 0.04f, 0.04f));
            Color em = braking ? new Color(2.0f, 0.12f, 0.06f) : (_headlightsOn ? new Color(0.4f, 0.04f, 0.02f) : Color.black);
            SetLensGroup(brakeLenses, col, em);
        }

        private void UpdateBlinkers(float dt)
        {
            IndicatorState state = inputController != null ? inputController.Indicator : IndicatorState.Off;
            if (state == IndicatorState.Off)
            {
                _blinkTimer = 0f;
                _blinkPhase = false;
                SetLensGroup(leftBlinkerLenses, new Color(0.25f, 0.16f, 0.03f), Color.black);
                SetLensGroup(rightBlinkerLenses, new Color(0.25f, 0.16f, 0.03f), Color.black);
                return;
            }

            _blinkTimer -= dt;
            if (_blinkTimer <= 0f)
            {
                _blinkTimer = BlinkIntervalSeconds;
                _blinkPhase = !_blinkPhase;
            }

            bool leftOn = _blinkPhase && (state == IndicatorState.Left || state == IndicatorState.Hazard);
            bool rightOn = _blinkPhase && (state == IndicatorState.Right || state == IndicatorState.Hazard);

            SetLensGroup(leftBlinkerLenses,
                leftOn ? new Color(1f, 0.65f, 0.05f) : new Color(0.25f, 0.16f, 0.03f),
                leftOn ? new Color(2.0f, 1.1f, 0.05f) : Color.black);

            SetLensGroup(rightBlinkerLenses,
                rightOn ? new Color(1f, 0.65f, 0.05f) : new Color(0.25f, 0.16f, 0.03f),
                rightOn ? new Color(2.0f, 1.1f, 0.05f) : Color.black);
        }

        private void SetLensGroup(Renderer[] renderers, Color baseColor, Color emission)
        {
            if (renderers == null)
            {
                return;
            }

            if (_mpb == null)
            {
                _mpb = new MaterialPropertyBlock();
            }

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, baseColor);
                _mpb.SetColor(ColorId, baseColor);
                _mpb.SetColor(EmissionColorId, emission);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
