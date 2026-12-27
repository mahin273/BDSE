using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BDSE.Streaming
{
    /// <summary>
    /// Shifts scene root objects back toward (0, y, 0) on XZ whenever focusTarget exceeds thresholdMeters.
    /// Prevents floating-point jitter across 10 km+ routes. Zero allocations during checks/shifts.
    /// </summary>
    public sealed class FloatingOrigin : MonoBehaviour
    {
        [SerializeField] private Transform focusTarget;
        [SerializeField, Min(100f)] private float thresholdMeters = 500f;

        private readonly List<GameObject> _rootObjects = new List<GameObject>(32);
        private Vector3 _worldOriginOffset;

        public Transform FocusTarget => focusTarget;
        public float ThresholdMeters => thresholdMeters;
        public Vector3 WorldOriginOffset => _worldOriginOffset;
        public int ShiftCount { get; private set; }

        /// <summary>
        /// Fired after a shift with the delta vector that was added to every root object.
        /// </summary>
        public event Action<Vector3> OnOriginShifted;

        public void SetFocusTarget(Transform target)
        {
            focusTarget = target;
        }

        public Vector3 LocalToWorld(Vector3 localPos)
        {
            return localPos + _worldOriginOffset;
        }

        public Vector3 WorldToLocal(Vector3 worldPos)
        {
            return worldPos - _worldOriginOffset;
        }

        public void ResetOffset()
        {
            _worldOriginOffset = Vector3.zero;
            ShiftCount = 0;
        }

        private void LateUpdate()
        {
            TryShiftIfNeeded();
        }

        /// <summary>
        /// Checks distance from origin on XZ and shifts all root objects if beyond thresholdMeters.
        /// </summary>
        public bool TryShiftIfNeeded()
        {
            if (focusTarget == null)
            {
                return false;
            }

            Vector3 pos = focusTarget.position;
            float sqrDistXZ = (pos.x * pos.x) + (pos.z * pos.z);
            float thresholdSqr = thresholdMeters * thresholdMeters;

            if (sqrDistXZ < thresholdSqr)
            {
                return false;
            }

            Vector3 delta = new Vector3(-pos.x, 0f, -pos.z);
            ApplyShift(delta);
            return true;
        }

        private void ApplyShift(Vector3 delta)
        {
            Scene activeScene = gameObject.scene;
            _rootObjects.Clear();
            activeScene.GetRootGameObjects(_rootObjects);

            for (int i = 0; i < _rootObjects.Count; i++)
            {
                GameObject root = _rootObjects[i];
                if (root == null)
                {
                    continue;
                }

                Rigidbody rb = root.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.position += delta;
                    root.transform.position += delta;
                }
                else
                {
                    root.transform.position += delta;
                }
            }

            Physics.SyncTransforms();

            _worldOriginOffset -= delta;
            ShiftCount++;
            OnOriginShifted?.Invoke(delta);
        }
    }
}
