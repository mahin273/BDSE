using UnityEngine;

namespace BDSE.UI
{
    /// <summary>
    /// Converts speeds cleanly for km/h <-> mph and provides UI slider callbacks for GameSettingsService.
    /// </summary>
    public sealed class SettingsAudioUnitBinder : MonoBehaviour
    {
        private const float KmhToMph = 0.621371f;

        [SerializeField] private GameSettingsService settingsService;

        public float ConvertSpeed(float speedKmh)
        {
            bool mph = settingsService != null && settingsService.Unit == SpeedUnit.Mph;
            return mph ? speedKmh * KmhToMph : speedKmh;
        }

        public string SpeedUnitLabel => (settingsService != null && settingsService.Unit == SpeedUnit.Mph) ? "mph" : "km/h";

        public void OnMasterVolumeChanged(float v)
        {
            if (settingsService != null) settingsService.SetMasterVolume(v);
        }

        public void OnSfxVolumeChanged(float v)
        {
            if (settingsService == null) return;
            settingsService.Data.sfxVolume = Mathf.Clamp01(v);
            settingsService.SaveAndApply();
        }

        public void OnEngineVolumeChanged(float v)
        {
            if (settingsService == null) return;
            settingsService.Data.engineVolume = Mathf.Clamp01(v);
            settingsService.SaveAndApply();
        }
    }
}
