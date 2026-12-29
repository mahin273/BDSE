using UnityEngine;
using UnityEngine.UI;

namespace BDSE.UI
{
    /// <summary>
    /// Mobile-safe top-down orthographic minimap using a throttled low-res RenderTexture.
    /// Zero allocations in LateUpdate; releases RenderTexture cleanly in OnDestroy.
    /// </summary>
    public sealed class MinimapController : MonoBehaviour
    {
        [SerializeField] private Transform targetBus;
        [SerializeField] private Camera minimapCamera;
        [SerializeField] private RawImage minimapImage;
        [SerializeField, Range(64, 512)] private int textureSize = 256;
        [SerializeField, Range(30f, 300f)] private float orthoSize = 110f;
        [SerializeField, Range(1, 6)] private int renderEveryNFrames = 3;
        [SerializeField] private float cameraHeight = 140f;

        private RenderTexture _rt;
        private int _frameCounter;

        public RenderTexture TargetTexture => _rt;

        private void Awake()
        {
            _rt = new RenderTexture(textureSize, textureSize, 16, RenderTextureFormat.Default)
            {
                name = "BDSE_Minimap_RT",
                antiAliasing = 1
            };
            _rt.Create();

            if (minimapCamera != null)
            {
                minimapCamera.orthographic = true;
                minimapCamera.orthographicSize = orthoSize;
                minimapCamera.targetTexture = _rt;
                minimapCamera.enabled = false;
            }

            if (minimapImage != null)
            {
                minimapImage.texture = _rt;
            }
        }

        private void LateUpdate()
        {
            if (targetBus == null || minimapCamera == null)
            {
                return;
            }

            Vector3 p = targetBus.position;
            minimapCamera.transform.position = new Vector3(p.x, p.y + cameraHeight, p.z);
            minimapCamera.transform.rotation = Quaternion.Euler(90f, targetBus.eulerAngles.y, 0f);

            _frameCounter++;
            if (_frameCounter >= renderEveryNFrames)
            {
                _frameCounter = 0;
                minimapCamera.Render();
            }
        }

        private void OnDestroy()
        {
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
