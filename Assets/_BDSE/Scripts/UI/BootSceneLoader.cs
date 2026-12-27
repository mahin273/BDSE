using UnityEngine;
using UnityEngine.SceneManagement;

namespace BDSE.UI
{
    /// <summary>
    /// Transitions from Boot scene into Menu after initial bootstrap Awake calls complete.
    /// </summary>
    public sealed class BootSceneLoader : MonoBehaviour
    {
        [SerializeField] private string nextSceneName = "Menu";
        [SerializeField] private bool autoLoadOnStart = true;

        private bool _triggered;

        public string NextSceneName => nextSceneName;
        public bool HasTriggered => _triggered;

        private void Start()
        {
            if (autoLoadOnStart)
            {
                LoadNextScene();
            }
        }

        public void LoadNextScene()
        {
            if (_triggered || string.IsNullOrEmpty(nextSceneName))
            {
                return;
            }

            _triggered = true;
            SceneManager.LoadScene(nextSceneName);
        }
    }
}
