using BDSE.Vehicle;
using TMPro;
using UnityEngine;

namespace BDSE.Route
{
    /// <summary>
    /// Draws a lightweight ground GPS guide line from the bus to the current target stop bay
    /// and updates a throttled Next-Stop HUD readout (name + distance). Zero allocations in line updates.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class GpsRouteGuide : MonoBehaviour
    {
        private const float LineHeightY = 0.14f;
        private const float TextRefreshInterval = 0.25f;

        [SerializeField] private RouteManager routeManager;
        [SerializeField] private Transform busTransform;
        [SerializeField] private BusController busController;
        [SerializeField] private TMP_Text nextStopText;

        private LineRenderer _line;
        private float _textTimer;

        private void Awake()
        {
            _line = GetComponent<LineRenderer>();
            _line.positionCount = 2;
            _line.useWorldSpace = true;
            _line.startWidth = 0.45f;
            _line.endWidth = 0.45f;
        }

        private void Update()
        {
            BusStopBay targetBay = routeManager != null ? routeManager.CurrentBay : null;
            if (targetBay == null || busTransform == null)
            {
                if (_line != null) _line.enabled = false;
                UpdateText(null, 0f);
                return;
            }

            Vector3 start = busTransform.position;
            start.y = LineHeightY;
            Vector3 end = targetBay.transform.position;
            end.y = LineHeightY;

            if (_line != null)
            {
                _line.enabled = true;
                _line.SetPosition(0, start);
                _line.SetPosition(1, end);
            }

            _textTimer -= Time.deltaTime;
            if (_textTimer <= 0f)
            {
                _textTimer = TextRefreshInterval;
                float dist = Vector3.Distance(start, end);
                UpdateText(targetBay, dist);
            }
        }

        private void UpdateText(BusStopBay targetBay, float distanceMeters)
        {
            if (nextStopText == null)
            {
                return;
            }

            if (targetBay == null || targetBay.StopConfig == null)
            {
                nextStopText.text = "ROUTE COMPLETE — Check Trip Report";
                return;
            }

            int distInt = Mathf.RoundToInt(distanceMeters);
            float speedMps = busController != null ? Mathf.Max(5f, busController.SpeedKmh / 3.6f) : 10f;
            int etaSec = Mathf.RoundToInt(distanceMeters / speedMps);
            nextStopText.text = $"GPS  ▸  {targetBay.StopConfig.DisplayName}   |   {distInt} m   |   ETA {etaSec}s";
        }
    }
}
