using System;

namespace BDSE.Save
{
    /// <summary>
    /// Versioned player save schema matching docs/BDSE.md.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public int money = 5000;
        public int level = 1;
        public int reputation;
        public string[] ownedBuses = new[] { "C2" };
        public string[] unlockedRoutes = new string[0];
        public string[] installedPacks = new[] { "p1" };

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
                installedPacks = new[] { "p1" }
            };
        }
    }
}
