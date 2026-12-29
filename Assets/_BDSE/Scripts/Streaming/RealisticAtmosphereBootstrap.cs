using UnityEngine;
using UnityEngine.Rendering;

namespace BDSE.Streaming
{
    /// <summary>
    /// Applies grounded European atmosphere defaults: procedural skybox, trilight ambient,
    /// muted horizon fog matching mobile 500-800m budget, and clean directional shadow tuning.
    /// </summary>
    public sealed class RealisticAtmosphereBootstrap : MonoBehaviour
    {
        [SerializeField] private Material skyboxMaterial;
        [SerializeField] private Light sunLight;
        [SerializeField] private Color skyAmbient = new Color(0.56f, 0.63f, 0.72f);
        [SerializeField] private Color equatorAmbient = new Color(0.46f, 0.48f, 0.47f);
        [SerializeField] private Color groundAmbient = new Color(0.24f, 0.23f, 0.20f);
        [SerializeField] private Color fogColor = new Color(0.68f, 0.74f, 0.80f);
        [SerializeField] private float fogDensity = 0.0014f;

        private void Awake()
        {
            Apply();
        }

        public void Apply()
        {
            if (skyboxMaterial != null)
            {
                RenderSettings.skybox = skyboxMaterial;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = skyAmbient;
            RenderSettings.ambientEquatorColor = equatorAmbient;
            RenderSettings.ambientGroundColor = groundAmbient;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;

            if (sunLight != null)
            {
                sunLight.shadowStrength = 0.78f;
                sunLight.shadowBias = 0.04f;
                sunLight.shadowNormalBias = 0.35f;
            }
        }
    }
}
