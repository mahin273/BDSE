using UnityEngine;

namespace BDSE.UI
{
    /// <summary>
    /// Coordinates optional left/right/rear mobile mirrors so players can toggle side mirrors
    /// independently for performance on lower-end Android devices.
    /// </summary>
    public sealed class SideMirrorsController : MonoBehaviour
    {
        [SerializeField] private RearViewMirrorController leftMirror;
        [SerializeField] private RearViewMirrorController rightMirror;
        [SerializeField] private RearViewMirrorController rearMirror;
        [SerializeField] private bool startSideMirrorsOn;

        public bool SideMirrorsEnabled { get; private set; }

        private void Start()
        {
            SetSideMirrorsEnabled(startSideMirrorsOn);
        }

        public void ToggleSideMirrors()
        {
            SetSideMirrorsEnabled(!SideMirrorsEnabled);
        }

        public void SetSideMirrorsEnabled(bool enabled)
        {
            SideMirrorsEnabled = enabled;
            if (leftMirror != null) leftMirror.SetMirrorActive(enabled);
            if (rightMirror != null) rightMirror.SetMirrorActive(enabled);
        }

        public void ToggleAllMirrors()
        {
            bool next = !SideMirrorsEnabled;
            SetSideMirrorsEnabled(next);
            if (rearMirror != null) rearMirror.SetMirrorActive(next);
        }
    }
}
