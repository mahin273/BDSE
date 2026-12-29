using System.Collections.Generic;

namespace BDSE.UI
{
    /// <summary>
    /// Lightweight offline UI localization table (EN / DE / FR). Zero allocations during lookup.
    /// </summary>
    public static class LocalizationService
    {
        private static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            { "menu.continue", "Continue" },
            { "menu.garage", "Garage" },
            { "menu.settings", "Settings" },
            { "menu.packs", "Content Packs" },
            { "hud.pause", "Paused" },
            { "hud.resume", "Resume" }
        };

        private static readonly Dictionary<string, string> De = new Dictionary<string, string>
        {
            { "menu.continue", "Weiter" },
            { "menu.garage", "Werkstatt" },
            { "menu.settings", "Einstellungen" },
            { "menu.packs", "Inhaltspakete" },
            { "hud.pause", "Pause" },
            { "hud.resume", "Fortsetzen" }
        };

        private static readonly Dictionary<string, string> Fr = new Dictionary<string, string>
        {
            { "menu.continue", "Continuer" },
            { "menu.garage", "Garage" },
            { "menu.settings", "Parametres" },
            { "menu.packs", "Packs de contenu" },
            { "hud.pause", "Pause" },
            { "hud.resume", "Reprendre" }
        };

        public static string Get(string key, string langCode)
        {
            Dictionary<string, string> table = langCode switch
            {
                "de" => De,
                "fr" => Fr,
                _ => En
            };

            if (table.TryGetValue(key, out string val)) return val;
            return En.TryGetValue(key, out string fallback) ? fallback : key;
        }
    }
}
