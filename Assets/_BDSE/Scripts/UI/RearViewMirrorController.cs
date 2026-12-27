using UnityEngine;
using UnityEngine.UI;

namespace BDSE.UI
{
    /// <summary>
    /// Mobile-budget rearview mirror using a single low-resolution RenderTexture (256x128)
    /// rendered every N frames by a dedicated rear camera. Toggleable on/off.
    /// Zero allocations in Update.
    /// </summary>
    public sealed class RearViewMirrorController : MonoBehaviour
    {
        [SerializeField] private Camera mirrorCamera;
        [SerializeField] private RawImage mirrorImage;
        [SerializeField] private GameObject mirrorWidget;
        [SerializeField, Range(64, 512)] private int textureWidth = 256;
        [SerializeField, Range(64, 256)] private int textureHeight = 128;
        [SerializeField, Range(1, 6)] private int renderEveryNFrames = 2;
        [SerializeField] private bool startEnabled = true;

        private RenderTexture _rt;
        private int _frameCounter;
        private bool _mirrorActive;

        public bool IsMirrorActive => _mirrorActive;
        public RenderTexture TargetTexture => _rt;

        private void Awake()
        {
            _rt = new RenderTexture(textureWidth, textureHeight, 16, RenderTextureFormat.Default)
            {
                name = "BDSE_RearMirror_RT",
                antiAliasing = 1
            };
            _rt.Create();

            if (mirrorCamera != null)
            {
                mirrorCamera.targetTexture = _rt;
                mirrorCamera.enabled = false; // driven manually at throttled interval
            }

            if (mirrorImage != null)
            {
                mirrorImage.texture = _rt;
            }

            SetMirrorActive(startEnabled);
        }

        private void LateUpdate()
        {
            if (!_mirrorActive || mirrorCamera == null)
            {
                return;
            }

            _frameCounter++;
            if (_frameCounter >= renderEveryNFrames)
            {
                _frameCounter = 0;
                mirrorCamera.Render();
            }
        }

        private void OnDestroy()
        {
            if (mirrorCamera != null && mirrorCamera.targetTexture == _rt)
            {
                mirrorCamera.targetTexture = null;
            }

            if (_rt != null)
            {
                _rt.Release();
                Destroy(_rt);
                _rt = null;
            }
        }

        public void ToggleMirror()
        {
            SetMirrorActive(!_mirrorActive);
        }

        public void SetMirrorActive(bool active)
        {
            _mirrorActive = active;
            if (mirrorWidget != null)
            {
                mirrorWidget.SetActive(active);
            }
        }
    }
}
