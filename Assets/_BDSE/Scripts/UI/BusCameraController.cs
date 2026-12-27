using UnityEngine;
using UnityEngine.InputSystem;

namespace BDSE.UI
{
    /// <summary>
    /// Single-camera switcher between smoothed Follow chase view and LHD Cockpit view.
    /// Avoids running two active Camera components on mobile.
    /// </summary>
    public sealed class BusCameraController : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform targetBus;
        [SerializeField] private bool startInCockpit;

        [Header("Follow View")]
        [SerializeField] private Vector3 followLocalOffset = new Vector3(0f, 5.2f, -14.5f);
        [SerializeField] private Vector3 followLookOffset = new Vector3(0f, 2.0f, 2.0f);
        [SerializeField, Min(1f)] private float followPosSmooth = 6f;
        [SerializeField, Min(1f)] private float followRotSmooth = 8f;

        [Header("Cockpit View (LHD, clear of placeholder cube)")]
        [SerializeField] private Vector3 cockpitLocalOffset = new Vector3(-0.75f, 2.15f, 6.25f);
        [SerializeField] private Vector3 cockpitLocalEuler = new Vector3(4f, 0f, 0f);

        private bool _isCockpit;

        public bool IsCockpitView => _isCockpit;

        private void Awake()
        {
            _isCockpit = startInCockpit;
            SnapToTarget();
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.vKey.wasPressedThisFrame)
            {
                ToggleCamera();
            }
        }

        private void LateUpdate()
        {
            if (targetBus == null)
            {
                return;
            }

            if (_isCockpit)
            {
                Vector3 pos = targetBus.TransformPoint(cockpitLocalOffset);
                Quaternion rot = targetBus.rotation * Quaternion.Euler(cockpitLocalEuler);
                transform.SetPositionAndRotation(pos, rot);
                return;
            }

            Vector3 desiredPos = targetBus.TransformPoint(followLocalOffset);
            Vector3 lookTarget = targetBus.TransformPoint(followLookOffset);
            Quaternion desiredRot = Quaternion.LookRotation(lookTarget - desiredPos, Vector3.up);

            float posT = 1f - Mathf.Exp(-followPosSmooth * Time.deltaTime);
            float rotT = 1f - Mathf.Exp(-followRotSmooth * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desiredPos, posT);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, rotT);
        }

        public void ToggleCamera()
        {
            _isCockpit = !_isCockpit;
            SnapToTarget();
        }

        public void SetCockpitView(bool cockpit)
        {
            _isCockpit = cockpit;
            SnapToTarget();
        }

        public void SnapToTarget()
        {
            if (targetBus == null)
            {
                return;
            }

            if (_isCockpit)
            {
                transform.SetPositionAndRotation(
                    targetBus.TransformPoint(cockpitLocalOffset),
                    targetBus.rotation * Quaternion.Euler(cockpitLocalEuler)
                );
                return;
            }

            Vector3 desiredPos = targetBus.TransformPoint(followLocalOffset);
            Vector3 lookTarget = targetBus.TransformPoint(followLookOffset);
            transform.SetPositionAndRotation(desiredPos, Quaternion.LookRotation(lookTarget - desiredPos, Vector3.up));
        }
    }
}
