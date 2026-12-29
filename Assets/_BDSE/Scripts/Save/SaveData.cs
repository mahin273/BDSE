using System;

namespace BDSE.Save
{
    /// <summary>
    /// Versioned player save schema matching docs/BDSE.md.
    /// v2 adds active bus selection, fuel ratio, and condition ratio.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 3;

        public int version = CurrentVersion;
        public int money = 5000;
        public int level = 1;
        public int reputation;
        public string[] ownedBuses = new[] { "C2" };
        public string[] unlockedRoutes = new string[0];
        public string[] installedPacks = new[] { "p1" };

        // v2 fields
        public string activeBusId = "C2";
        public float activeBusFuel = 1.0f;
        public float activeBusCondition = 1.0f;

        // v3 fields
        public bool tutorialCompleted;
        public string busPaintHex = "#2B6CB0";
        public int engineUpgradeTier;

        public static SaveData CreateDefault()
        {
            return new SaveData
            {
                version = CurrentVersion,
                money = 5000,
                level = 1,
                reputation = 0,
                ownedBuses = new[] { "C2" },
                unlockedRoutes = new string[0],
                installedPacks = new[] { "p1" },
                activeBusId = "C2",
                activeBusFuel = 1.0f,
                activeBusCondition = 1.0f,
                tutorialCompleted = false,
                busPaintHex = "#2B6CB0",
                engineUpgradeTier = 0
            };
        }
    }
}
