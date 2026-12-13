using PotionCraft.LocalizationSystem;

namespace PotionCraftGamepadStir;

/// <summary>Texts of the mod in Spanish or English (Auto: Spanish when the game is in Spanish).</summary>
internal static class L
{
    public static bool En
    {
        get
        {
            string v = Plugin.Language?.Value ?? "Auto";
            if (v == "English") return true;
            if (v == "Español") return false;
            try { return LocalizationManager.CurrentLocale != LocalizationManager.Locale.es; }
            catch { return true; }
        }
    }

    public static string T(string es, string en) => En ? en : es;
}
