using HarmonyLib;
using PotionCraft.InputSystem;
using PotionCraft.ObjectBased.UIElements.Books;
using UnityEngine;

namespace PotionCraftGamepadStir;

/// <summary>
/// In any open book (recipes, lore…): hold L1 and tap the right stick left/right to jump to the
/// previous/next filled page; hold the stick to keep going. A plain L1 tap still turns one page,
/// on release, so holding L1 for the jump doesn't also turn a page.
/// </summary>
internal static class BookControls
{
    private const float StickDeadZone = 0.6f;
    private const float FirstRepeat = 0.35f, Repeat = 0.09f;

    private static Book book;          // book that received the L1 press
    private static bool stickUsed, bypass;
    private static int heldDir;
    private static float nextStep;

    /// <summary>L1 is held over an open book (the right stick belongs to us).</summary>
    internal static bool Active => book != null && Pad.L1;

    public static void Update()
    {
        try { Tick(); }
        catch (System.Exception e) { Plugin.Log.LogError(e); book = null; }
    }

    private static void Tick()
    {
        if (book == null) return;
        if (!book.IsActive()) { book = null; return; }
        if (!Pad.L1)
        {
            var b = book;
            book = null;
            if (!stickUsed) { bypass = true; try { b.OnBumperDowned(GamepadButton.ButtonCode.LB); } finally { bypass = false; } }
            return;
        }

        float x = InventoryControls.RightStick.x;
        int dir = x >= StickDeadZone ? 1 : x <= -StickDeadZone ? -1 : 0;
        if (dir == 0) { heldDir = 0; return; }
        float now = Time.unscaledTime;
        if (dir == heldDir && now < nextStep) return;
        nextStep = now + (dir == heldDir ? Repeat : FirstRepeat);
        heldDir = dir;
        stickUsed = true;
        Step(dir);
    }

    private static void Step(int dir)
    {
        int count = book.GetPagesCount();
        if (count <= 1) return;
        int target = book.currentPageIndex;
        for (int i = 1; i < count; i++)
        {
            int idx = ((book.currentPageIndex + dir * i) % count + count) % count;
            if (book.GetPageContent(idx) != null) { target = idx; break; }
        }
        if (target == book.currentPageIndex) return;
        // like the game's own page turn: drop the selection first. A selected recipe step is a pooled
        // object that gets laid out again on the new page, and the cursor would chase it around.
        PotionCraft.Assemblies.GamepadNavigation.SlotSelector.Deselect(PotionCraft.Assemblies.GamepadNavigation.SlotSelector.CurrentlySelected);
        book.OpenPageAt(target);
    }

    /// <summary>Hold back L1's page turn until release, so L1 can also be the modifier.</summary>
    [HarmonyPatch(typeof(Book), nameof(Book.OnBumperDowned))]
    private static class DeferL1Patch
    {
        private static bool Prefix(Book __instance, GamepadButton.ButtonCode bumperCode)
        {
            if (bypass || bumperCode != GamepadButton.ButtonCode.LB) return true;
            // holding a bumper makes the game repeat this call: same press, keep its state
            if (book == __instance && Pad.L1) return false;
            book = __instance;
            stickUsed = false;
            heldDir = 0;
            return false;
        }
    }
}
