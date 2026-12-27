using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace BDSE.UI
{
    /// <summary>
    /// Handles game pause, audio pause, Escape/Back key toggle, and Android background/call resume.
    /// Keeps the game paused after returning from a call or screen-off until Resume is called.
    /// Zero allocations in Update.
    /// </summary>
    public sealed class PauseController : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private GameObject pausePanel;

        [Header("Options")]
        [SerializeField] private bool pauseOnAppBackground = true;
        [SerializeField] private bool pauseOnFocusLost = true;
        [SerializeField] private bool toggleWithEscapeKey = true;
        [SerializeField] private string menuSceneName = "Menu";

        private bool _isPaused;

        public bool IsPaused => _isPaused;

        public event Action<bool> OnPauseStateChanged;

        private void Awake()
        {
            SetPausedInternal(false, false);
        }

        private void Update()
        {
            if (!toggleWithEscapeKey)
            {
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                TogglePause();
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseOnAppBackground && pauseStatus)
            {
                Pause();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (pauseOnFocusLost && !hasFocus)
            {
                Pause();
            }
        }

        private void OnDestroy()
        {
            if (_isPaused)
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
            }
        }

        public void Pause()
        {
            if (!_isPaused)
            {
                SetPausedInternal(true, true);
            }
        }

        public void Resume()
        {
            if (_isPaused)
            {
                SetPausedInternal(false, true);
            }
        }

        public void TogglePause()
        {
            SetPausedInternal(!_isPaused, true);
        }

        public void ReturnToMenu()
        {
            SetPausedInternal(false, true);
            if (!string.IsNullOrEmpty(menuSceneName))
            {
                SceneManager.LoadScene(menuSceneName);
            }
        }

        private void SetPausedInternal(bool paused, bool notify)
        {
            _isPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;

            if (pausePanel != null)
            {
                pausePanel.SetActive(paused);
            }

            if (notify)
            {
                OnPauseStateChanged?.Invoke(paused);
            }
        }
    }
}
