using BDSE.Economy;
using TMPro;
using UnityEngine;

namespace BDSE.UI
{
    /// <summary>
    /// Guides new players through the 5-step BDSE tutorial (docs/BDSE.md §6), skippable and saved in SaveData v3.
    /// </summary>
    public sealed class TutorialController : MonoBehaviour
    {
        private static readonly string[] Steps =
        {
            "1/5: Release Parking Brake (PB) and hold GAS to move.",
            "2/5: Pull into the green bus bay and press D1 to open the front door.",
            "3/5: Wait for passengers to board, then close doors (D1).",
            "4/5: Signal before leaving and obey traffic lights & speed limits.",
            "5/5: Finish at the terminal stop to earn fares and reputation!"
        };

        [SerializeField] private PlayerProfile playerProfile;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text stepText;

        private int _stepIndex;

        public int CurrentStepIndex => _stepIndex;
        public bool IsActive => panel != null && panel.activeSelf;

        private void Start()
        {
            bool done = playerProfile != null && playerProfile.Data.tutorialCompleted;
            if (panel != null) panel.SetActive(!done);
            ShowStep(0);
        }

        public void AdvanceStep()
        {
            if (_stepIndex + 1 >= Steps.Length)
            {
                CompleteTutorial();
                return;
            }

            ShowStep(_stepIndex + 1);
        }

        public void CompleteTutorial()
        {
            if (playerProfile != null)
            {
                playerProfile.Data.tutorialCompleted = true;
                playerProfile.ApplyTripResult(0, 0);
            }

            if (panel != null) panel.SetActive(false);
        }

        private void ShowStep(int index)
        {
            _stepIndex = Mathf.Clamp(index, 0, Steps.Length - 1);
            if (stepText != null)
            {
                stepText.text = Steps[_stepIndex];
            }
        }
    }
}
