using UnityEngine;

namespace BDSE.Vehicle
{
    /// <summary>
    /// Smoothly swings or slides front and rear bus door transforms from BusDoorController state.
    /// Zero allocations in Update.
    /// </summary>
    public sealed class BusDoorAnimator : MonoBehaviour
    {
        [SerializeField] private BusDoorController doorController;

        [Header("Door Pivots")]
        [SerializeField] private Transform frontDoorPivot;
        [SerializeField] private Transform rearDoorPivot;
        [SerializeField] private bool useSlideOffset;

        [Header("Motion Tuning")]
        [SerializeField] private Vector3 openRotationEuler = new Vector3(0f, -85f, 0f);
        [SerializeField] private Vector3 openSlideOffset = new Vector3(0.18f, 0f, -0.85f);
        [SerializeField, Min(0.5f)] private float animSpeed = 4.5f;

        private Quaternion _frontClosedRot;
        private Quaternion _rearClosedRot;
        private Vector3 _frontClosedPos;
        private Vector3 _rearClosedPos;
        private float _frontT;
        private float _rearT;

        public float FrontOpenAmount => _frontT;
        public float RearOpenAmount => _rearT;

        private void Awake()
        {
            if (doorController == null) doorController = GetComponentInParent<BusDoorController>();
            if (frontDoorPivot != null)
            {
                _frontClosedRot = frontDoorPivot.localRotation;
                _frontClosedPos = frontDoorPivot.localPosition;
            }

            if (rearDoorPivot != null)
            {
                _rearClosedRot = rearDoorPivot.localRotation;
                _rearClosedPos = rearDoorPivot.localPosition;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float fTarget = (doorController != null && doorController.FrontDoorOpen) ? 1f : 0f;
            float rTarget = (doorController != null && doorController.RearDoorOpen) ? 1f : 0f;

            _frontT = Mathf.MoveTowards(_frontT, fTarget, animSpeed * dt);
            _rearT = Mathf.MoveTowards(_rearT, rTarget, animSpeed * dt);

            ApplyTransform(frontDoorPivot, _frontClosedPos, _frontClosedRot, _frontT);
            ApplyTransform(rearDoorPivot, _rearClosedPos, _rearClosedRot, _rearT);
        }

        private void ApplyTransform(Transform t, Vector3 closedPos, Quaternion closedRot, float openAmount)
        {
            if (t == null)
            {
                return;
            }

            if (useSlideOffset)
            {
                t.localPosition = Vector3.Lerp(closedPos, closedPos + openSlideOffset, openAmount);
            }
            else
            {
                t.localRotation = closedRot * Quaternion.Euler(openRotationEuler * openAmount);
            }
        }
    }
}
