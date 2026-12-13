using HarmonyLib;
using PotionCraft.ObjectBased;

namespace PotionCraftGamepadStir;

/// <summary>
/// Game bug: after removing a plant/decoration in build mode, the destroyed item can stay selected, and
/// L1/R1 then try to switch its visual variant and throw a NullReferenceException. Skip it if it's gone.
/// </summary>
internal static class BuildModeGuard
{
    internal static bool IsGone(BuildableItemFromInventory item) =>
        item == null || item.visualObjectController == null ||
        item.visualObjectController.buildModeObjectsContainer == null ||
        item.visualObjectController.visualObject == null;

    [HarmonyPatch(typeof(BuildableItemFromInventory), nameof(BuildableItemFromInventory.OnBumperDowned))]
    private static class SkipDestroyed
    {
        private static bool Prefix(BuildableItemFromInventory __instance)
        {
            if (!IsGone(__instance)) return true;
            Plugin.Log.LogInfo("Build mode: L1/R1 on a removed item ignored");
            return false;
        }
    }
}
