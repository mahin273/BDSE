using UnityEngine;
using UnityEngine.EventSystems;

namespace BDSE.Input
{
    /// <summary>
    /// On-screen rotary steering wheel touch control returning normalized steering [-1..1].
    /// Self-centers smoothly on release. Zero allocations in Update.
    /// </summary>
    public sealed class SteeringWheelInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform wheelRect;
        [SerializeField, Range(90f, 540f)] private float maxTurnAngleDeg = 270f;
        [SerializeField, Min(60f)] private float returnSpeedDegPerSec = 420f;

        private bool _dragging;
        private float _prevPointerAngle;
        private float _currentAngle;

        public float NormalizedSteer => maxTurnAngleDeg > 0.01f ? Mathf.Clamp(_currentAngle / maxTurnAngleDeg, -1f, 1f) : 0f;
        public float CurrentAngleDeg => _currentAngle;
        public bool IsDragging => _dragging;

        private void Awake()
        {
            if (wheelRect == null) wheelRect = GetComponent<RectTransform>();
        }

        private void Update()
        {
            if (!_dragging && Mathf.Abs(_currentAngle) > 0.01f)
            {
                _currentAngle = Mathf.MoveTowards(_currentAngle, 0f, returnSpeedDegPerSec * Time.deltaTime);
                ApplyVisual();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _dragging = true;
            _prevPointerAngle = ComputePointerAngle(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_dragging) return;
            float angle = ComputePointerAngle(eventData);
            float delta = Mathf.DeltaAngle(_prevPointerAngle, angle);
            _prevPointerAngle = angle;
            _currentAngle = Mathf.Clamp(_currentAngle + delta, -maxTurnAngleDeg, maxTurnAngleDeg);
            ApplyVisual();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _dragging = false;
        }

        public void SetAngleForTests(float degrees)
        {
            _currentAngle = Mathf.Clamp(degrees, -maxTurnAngleDeg, maxTurnAngleDeg);
            ApplyVisual();
        }

        private float ComputePointerAngle(PointerEventData eventData)
        {
            Vector2 center = wheelRect != null ? RectTransformUtility.WorldToScreenPoint(eventData.pressEventCamera, wheelRect.position) : Vector2.zero;
            Vector2 dir = eventData.position - center;
            return Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        }

        private void ApplyVisual()
        {
            if (wheelRect != null)
            {
                wheelRect.localRotation = Quaternion.Euler(0f, 0f, _currentAngle);
            }
        }
    }
}
