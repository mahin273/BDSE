using UnityEngine;

namespace BDSE.UI
{
    /// <summary>
    /// Applies mobile frame rate cap and screen sleep settings at startup.
    /// </summary>
    public sealed class FrameCapBootstrap : MonoBehaviour
    {
        [SerializeField, Range(15, 60)] private int targetFrameRate = 30;
        [SerializeField] private bool keepScreenAwake = true;
        [SerializeField] private bool persistAcrossScenes = true;

        private void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = targetFrameRate;

            if (keepScreenAwake)
            {
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
            }

            if (persistAcrossScenes)
            {
                DontDestroyOnLoad(gameObject);
            }
        }
    }
}
