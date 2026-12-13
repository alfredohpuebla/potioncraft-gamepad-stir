using PotionCraft.Assemblies.GamepadNavigation;
using PotionCraft.Assemblies.GamepadNavigation.Sections;
using PotionCraft.ManagersSystem;
using UnityEngine;
using GamepadProvider = PotionCraft.ManagersSystem.Input.ControlProviders.Gamepad;

namespace PotionCraftGamepadStir;

/// <summary>
/// The game sometimes leaves no slot selected while the gamepad cursor sits on a button
/// (popups whose button was not "available" yet when they opened; shop items after a purchase).
/// A only acts on the selected slot, so it did nothing until the mouse hovered the button.
/// If that happens, select the available slot under the cursor.
/// </summary>
internal static class SlotRescue
{
    private const float GraceSeconds = 0.15f;
    private const float ScanEvery = 0.1f;
    private const float MaxDistance = 0.75f; // world units between cursor and the slot's cursor anchor

    private static float nullSince = -1f, lastScan;

    public static void Update()
    {
        try { Tick(); }
        catch (System.Exception e) { Plugin.Log.LogError(e); nullSince = -1f; }
    }

    private static void Tick()
    {
        if (!(Managers.Input.controlsProvider is GamepadProvider) || GamepadProvider.freeCursor.IsEnabled ||
            SlotSelector.CurrentlySelected != null || SectionSelector.CurrentlySelected == null ||
            // scrolling a list with the right stick deselects on purpose every frame; re-selecting the
            // slot under the cursor would snap the cursor onto it and make the pointer crawl in a loop
            InventoryControls.RightStick.magnitude > 0.2f || BookControls.Active)
        {
            nullSince = -1f;
            return;
        }
        float now = Time.unscaledTime;
        if (nullSince < 0f) nullSince = now;
        if (now - nullSince < GraceSeconds || now - lastScan < ScanEvery) return;
        lastScan = now;

        Vector2 cursor = Managers.Input.controlsProvider.CurrentMouseWorldPosition;
        Slot best = null;
        float bestDist = MaxDistance;
        foreach (var entity in SectionsRegistry.GetSectionEntitiesByCurrentSection())
        {
            if (!(entity is Slot slot) || !slot.Available) continue;
            float d = Vector2.Distance(slot.GetGlobalCursorAnchorPos(), cursor);
            if (d < bestDist) { bestDist = d; best = slot; }
        }
        if (best == null) return;
        best.Selected = true;
        Plugin.Log.LogInfo($"Slot rescue: selected {best.ParentInteractiveItem?.GetType().Name} " +
                           $"(section {SectionSelector.CurrentlySelected.sectionEnum}, {bestDist:F2} from cursor)");
    }
}
