using UnityEngine;

namespace BDSE.Route
{
    /// <summary>
    /// World trigger volume representing a single bus stop bay.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class BusStopBay : MonoBehaviour
    {
        [SerializeField] private StopConfig stopConfig;

        private BoxCollider _trigger;

        public StopConfig StopConfig => stopConfig;
        public BoxCollider TriggerCollider => _trigger;

        private void Awake()
        {
            _trigger = GetComponent<BoxCollider>();
            _trigger.isTrigger = true;
            if (stopConfig != null)
            {
                _trigger.size = stopConfig.BaySize;
                _trigger.center = new Vector3(0f, stopConfig.BaySize.y * 0.5f, 0f);
            }
        }
    }
}
