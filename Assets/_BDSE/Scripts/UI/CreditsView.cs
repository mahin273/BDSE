using TMPro;
using UnityEngine;

namespace BDSE.UI
{
    /// <summary>
    /// Displays OpenStreetMap, engine, and third-party asset licence attributions per docs/BDSE.md §14.
    /// </summary>
    public sealed class CreditsView : MonoBehaviour
    {
        private const string AttributionText =
            "BUS DRIVING SIMULATOR EUROPE (BDSE)\n\n" +
            "Map Data Attribution:\n" +
            "Road network geometry simplified from OpenStreetMap contributors (ODbL).\n\n" +
            "Engine & Packages:\n" +
            "Unity 6, Universal Render Pipeline, Unity Splines, Addressables, TextMeshPro.\n\n" +
            "Vehicles & Audio:\n" +
            "Fictional unbranded buses (C1-C4, I1-I4, T1-T4).\n" +
            "Add creator name & URL here for every CC-BY asset included in release builds.";

        [SerializeField] private TMP_Text creditsText;

        private void OnEnable()
        {
            if (creditsText != null)
            {
                creditsText.text = AttributionText;
            }
        }

        public static string GetAttributionText() => AttributionText;
    }
}
