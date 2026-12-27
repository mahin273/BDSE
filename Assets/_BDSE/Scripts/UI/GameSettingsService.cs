using System;
using BDSE.Save;
using UnityEngine;

namespace BDSE.UI
{
    /// <summary>
    /// Loads, saves (PlayerPrefs), and applies graphics, control, audio, and unit settings.
    /// </summary>
    public sealed class GameSettingsService : MonoBehaviour
    {
        private const string PrefsKey = "bdse_settings_v1";

        private GameSettingsData _data;

        public GameSettingsData Data
        {
            get
            {
                if (_data == null)
                {
                    LoadAndApply();
                }

                return _data;
            }
        }

        public GraphicsPreset Preset => (GraphicsPreset)Mathf.Clamp(Data.graphicsPreset, 0, 2);
        public SteeringMode Steering => (SteeringMode)Mathf.Clamp(Data.steeringMode, 0, 2);
        public SpeedUnit Unit => (SpeedUnit)Mathf.Clamp(Data.speedUnit, 0, 1);

        public event Action<GameSettingsData> OnSettingsChanged;

        private void Awake()
        {
            LoadAndApply();
        }

        public void LoadAndApply()
        {
            string json = PlayerPrefs.GetString(PrefsKey, string.Empty);
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    _data = JsonUtility.FromJson<GameSettingsData>(json);
                }
                catch
                {
                    _data = null;
                }
            }

            if (_data == null)
            {
                _data = GameSettingsData.CreateDefault();
            }

            Sanitize(_data);
            Apply(_data);
            OnSettingsChanged?.Invoke(_data);
        }

        public void SaveAndApply()
        {
            GameSettingsData d = Data;
            Sanitize(d);
            Apply(d);
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(d));
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke(d);
        }

        public void CycleGraphicsPreset()
        {
            int next = ((int)Preset + 1) % 3;
            Data.graphicsPreset = next;
            SaveAndApply();
        }

        public void CycleSteeringMode()
        {
            int next = ((int)Steering + 1) % 3;
            Data.steeringMode = next;
            SaveAndApply();
        }

        public void ToggleSpeedUnit()
        {
            Data.speedUnit = Unit == SpeedUnit.Kmh ? (int)SpeedUnit.Mph : (int)SpeedUnit.Kmh;
            SaveAndApply();
        }

        public void SetMasterVolume(float value)
        {
            Data.masterVolume = Mathf.Clamp01(value);
            SaveAndApply();
        }

        public void ResetToDefaults()
        {
            _data = GameSettingsData.CreateDefault();
            SaveAndApply();
        }

        private static void Sanitize(GameSettingsData d)
        {
            d.graphicsPreset = Mathf.Clamp(d.graphicsPreset, 0, 2);
            d.steeringMode = Mathf.Clamp(d.steeringMode, 0, 2);
            d.speedUnit = Mathf.Clamp(d.speedUnit, 0, 1);
            d.masterVolume = Mathf.Clamp01(d.masterVolume);
            d.sfxVolume = Mathf.Clamp01(d.sfxVolume);
            d.engineVolume = Mathf.Clamp01(d.engineVolume);
            if (string.IsNullOrWhiteSpace(d.languageCode))
            {
                d.languageCode = "en";
            }
        }

        private static void Apply(GameSettingsData d)
        {
            AudioListener.volume = d.masterVolume;
            QualitySettings.vSyncCount = 0;

            int targetFps = d.graphicsPreset == (int)GraphicsPreset.High ? 60 : 30;
            Application.targetFrameRate = targetFps;

            int maxQualityIndex = Mathf.Max(0, QualitySettings.names.Length - 1);
            int targetQuality = d.graphicsPreset == (int)GraphicsPreset.High ? maxQualityIndex : 0;
            if (QualitySettings.GetQualityLevel() != targetQuality)
            {
                QualitySettings.SetQualityLevel(targetQuality, false);
            }
        }
    }
}
