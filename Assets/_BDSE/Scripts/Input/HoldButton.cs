using UnityEngine;
using UnityEngine.EventSystems;

namespace BDSE.Input
{
    /// <summary>
    /// Multi-touch friendly hold button for pedals and steering buttons.
    /// Tracks active pointer count so releasing one finger doesn't drop another.
    /// </summary>
    public sealed class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private int _activePointers;

        public bool IsPressed => _activePointers > 0;

        public void OnPointerDown(PointerEventData eventData)
        {
            _activePointers++;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_activePointers > 0)
            {
                _activePointers--;
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_activePointers > 0)
            {
                _activePointers--;
            }
        }

        private void OnDisable()
        {
            _activePointers = 0;
        }
    }
}
