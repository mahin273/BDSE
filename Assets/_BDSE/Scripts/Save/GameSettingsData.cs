using System;

namespace BDSE.Save
{
    /// <summary>
    /// Persisted user preferences (separate from career save data).
    /// </summary>
    [Serializable]
    public sealed class GameSettingsData
    {
        public int graphicsPreset = 0; // Low
        public int steeringMode = 0;   // Buttons
        public int speedUnit = 0;      // Kmh
        public float masterVolume = 1.0f;
        public float sfxVolume = 1.0f;
        public float engineVolume = 0.85f;
        public string languageCode = "en";

        public static GameSettingsData CreateDefault()
        {
            return new GameSettingsData();
        }
    }
}
