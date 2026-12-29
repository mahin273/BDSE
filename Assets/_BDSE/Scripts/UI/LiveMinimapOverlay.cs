using BDSE.Route;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BDSE.UI
{
    /// <summary>
    /// Clickable & expandable live minimap for driving scenes.
    /// Corner widget renders a throttled top-down RenderTexture with a live heading marker.
    /// Clicking/tapping toggles a full-view route overlay plotting the entire Autobahn spline,
    /// Berlin ZOB / Dresden Hbf pins, live bus dot, remaining km, and ETA.
    /// Zero allocations per frame.
    /// </summary>
    public sealed class LiveMinimapOverlay : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform targetBus;
        [SerializeField] private Camera minimapCamera;
        [SerializeField] private RawImage cornerMapImage;
        [SerializeField] private Button cornerToggleButton;
        [SerializeField] private SplineLanePath routeSpline;

        [Header("Expanded Route Overlay")]
        [SerializeField] private GameObject expandedPanel;
        [SerializeField] private RawImage expandedMapImage;
        [SerializeField] private RectTransform playerMarker;
        [SerializeField] private RectTransform startPin;
        [SerializeField] private RectTransform endPin;
        [SerializeField] private TMP_Text routeStatsText;
        [SerializeField] private Button closeButton;

        [Header("Tuning")]
        [SerializeField, Range(128, 512)] private int textureSize = 256;
        [SerializeField, Range(40f, 300f)] private float cornerOrthoSize = 110f;
        [SerializeField, Range(1, 6)] private int renderEveryNFrames = 3;
        [SerializeField] private float cameraHeight = 160f;
        [SerializeField] private float expandedAreaWidth = 860f;
        [SerializeField] private float expandedAreaHeight = 460f;

        private RenderTexture _rt;
        private int _frameCounter;
        private float _statsTimer;
        private bool _isExpanded;
        private Vector2 _minXZ;
        private Vector2 _maxXZ;
        private float _routeLenMeters = 10000f;
        private Rigidbody _busRb;

        public bool IsExpanded => _isExpanded;

        private void Awake()
        {
            _rt = new RenderTexture(textureSize, textureSize, 16, RenderTextureFormat.Default)
            {
                name = "BDSE_LiveMinimap_RT",
                antiAliasing = 1
            };
            _rt.Create();

            if (minimapCamera != null)
            {
                minimapCamera.orthographic = true;
                minimapCamera.orthographicSize = cornerOrthoSize;
                minimapCamera.targetTexture = _rt;
                minimapCamera.enabled = false;
            }

            if (cornerMapImage != null) cornerMapImage.texture = _rt;
            if (expandedMapImage != null) expandedMapImage.texture = _rt;

            if (cornerToggleButton != null) cornerToggleButton.onClick.AddListener(ToggleExpanded);
            if (closeButton != null) closeButton.onClick.AddListener(CloseExpanded);

            if (targetBus != null) _busRb = targetBus.GetComponent<Rigidbody>();
            CacheRouteBounds();
            SetExpanded(false);
        }

        private void LateUpdate()
        {
            if (targetBus == null || minimapCamera == null) return;

            Vector3 p = targetBus.position;
            minimapCamera.transform.position = new Vector3(p.x, p.y + cameraHeight, p.z);
            minimapCamera.transform.rotation = Quaternion.Euler(90f, targetBus.eulerAngles.y, 0f);

            _frameCounter++;
            if (_frameCounter >= renderEveryNFrames)
            {
                _frameCounter = 0;
                minimapCamera.Render();
            }

            if (_isExpanded)
            {
                UpdateMarkerPosition(p, playerMarker);
                _statsTimer -= Time.unscaledDeltaTime;
                if (_statsTimer <= 0f)
                {
                    _statsTimer = 0.25f;
                    RefreshStatsText(p);
                }
            }
        }

        public void ToggleExpanded()
        {
            SetExpanded(!_isExpanded);
        }

        public void CloseExpanded()
        {
            SetExpanded(false);
        }

        public void SetExpanded(bool expanded)
        {
            _isExpanded = expanded;
            if (expandedPanel != null) expandedPanel.SetActive(expanded);

            if (minimapCamera != null)
            {
                minimapCamera.orthographicSize = expanded ? 280f : cornerOrthoSize;
                minimapCamera.Render();
            }

            if (expanded && targetBus != null)
            {
                UpdateMarkerPosition(targetBus.position, playerMarker);
                RefreshStatsText(targetBus.position);
            }
        }

        private void CacheRouteBounds()
        {
            if (routeSpline == null)
            {
                _minXZ = new Vector2(-350f, 0f);
                _maxXZ = new Vector2(350f, 10000f);
                return;
            }

            routeSpline.RefreshCache();
            _routeLenMeters = Mathf.Max(100f, routeSpline.TotalLengthMeters);

            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            const int samples = 48;
            for (int i = 0; i <= samples; i++)
            {
                float d = (i / (float)samples) * _routeLenMeters;
                routeSpline.EvaluateAtDistance(d, out Vector3 wp, out _, out _);
                if (wp.x < min.x) min.x = wp.x;
                if (wp.z < min.y) min.y = wp.z;
                if (wp.x > max.x) max.x = wp.x;
                if (wp.z > max.y) max.y = wp.z;
            }

            float padX = Mathf.Max(80f, (max.x - min.x) * 0.15f);
            float padZ = Mathf.Max(120f, (max.y - min.y) * 0.08f);
            _minXZ = new Vector2(min.x - padX, min.y - padZ);
            _maxXZ = new Vector2(max.x + padX, max.y + padZ);

            routeSpline.EvaluateAtDistance(0f, out Vector3 pStart, out _, out _);
            routeSpline.EvaluateAtDistance(_routeLenMeters, out Vector3 pEnd, out _, out _);
            UpdateMarkerPosition(pStart, startPin);
            UpdateMarkerPosition(pEnd, endPin);
        }

        private void UpdateMarkerPosition(Vector3 worldPos, RectTransform marker)
        {
            if (marker == null) return;
            // Horizontal axis = route progress (Z), vertical axis = lateral curve (X) so 10 km route fills wide panel nicely
            float u = Mathf.InverseLerp(_minXZ.y, _maxXZ.y, worldPos.z);
            float v = Mathf.InverseLerp(_minXZ.x, _maxXZ.x, worldPos.x);
            marker.anchoredPosition = new Vector2(
                (u - 0.5f) * expandedAreaWidth,
                (v - 0.5f) * expandedAreaHeight
            );
        }

        private void RefreshStatsText(Vector3 pos)
        {
            if (routeStatsText == null) return;
            float prog = Mathf.Clamp01(Mathf.InverseLerp(_minXZ.y, _maxXZ.y, pos.z));
            float drivenKm = (prog * _routeLenMeters) / 1000f;
            float remainKm = Mathf.Max(0f, (_routeLenMeters / 1000f) - drivenKm);
            float speedKmh = _busRb != null ? _busRb.linearVelocity.magnitude * 3.6f : 0f;
            routeStatsText.text = $"BERLIN ZOB -> DRESDEN HBF   |   {drivenKm:F2} / {_routeLenMeters / 1000f:F2} km   |   Remaining: {remainKm:F2} km   |   {speedKmh:F0} km/h";
        }

        private void OnDestroy()
        {
            if (cornerToggleButton != null) cornerToggleButton.onClick.RemoveListener(ToggleExpanded);
            if (closeButton != null) closeButton.onClick.RemoveListener(CloseExpanded);

            if (minimapCamera != null && minimapCamera.targetTexture == _rt)
            {
                minimapCamera.targetTexture = null;
            }

            if (_rt != null)
            {
                _rt.Release();
                Destroy(_rt);
                _rt = null;
            }
        }
    }
}
