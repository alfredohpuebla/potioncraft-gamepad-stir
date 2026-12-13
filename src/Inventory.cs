using System.Linq;
using DarkScreenSystem;
using HarmonyLib;
using PotionCraft.InputSystem;
using PotionCraft.InventorySystem;
using PotionCraft.ManagersSystem;
using PotionCraft.ManagersSystem.Input;
using PotionCraft.ObjectBased;
using PotionCraft.ObjectBased.InteractiveItem.ElementCompass;
using PotionCraft.ObjectBased.UIElements.Dialogue;
using PotionCraft.ObjectBased.UIElements.Scroll;
using PotionCraft.ObjectBased.UIElements.ZoomPanSystem;
using UnityEngine;
using GamepadProvider = PotionCraft.ManagersSystem.Input.ControlProviders.Gamepad;

namespace PotionCraftGamepadStir;

/// <summary>
/// Outside the lab, L1/R1 switch the inventory tabs even when the focus is elsewhere, and
/// L1 + right stick (anywhere) points the inventory's compass to sort ingredients by map direction.
/// L1 switches the tab on release, so holding it for the compass doesn't also change the tab.
/// </summary>
internal static class InventoryControls
{
    private const float StickDeadZone = 0.6f;

    internal static bool L1Pending;
    private static InventoryPanelCollider pendingPanel;
    private static bool compassUsedDuringL1;
    private static int lastElement = -1;

    internal static bool PlayableNow =>
        Game.Loaded && !Managers.Menu.IsMenuOpened && !Managers.Input.HasInputGotToBeDisabled() &&
        DarkScreen.AreActiveObjectsNull();

    public static void Update()
    {
        try
        {
            UpdateCompass();
            if (L1Pending && !Pad.L1)
            {
                L1Pending = false;
                if (!compassUsedDuringL1 && PlayableNow)
                {
                    if (pendingPanel != null) pendingPanel.OnBumperDowned(GamepadButton.ButtonCode.LB);
                    else Actions.SwitchInventoryTab(GamepadButton.ButtonCode.LB);
                }
                pendingPanel = null;
            }
        }
        catch (System.Exception e) { Plugin.Log.LogError(e); L1Pending = false; }
    }

    internal static Vector2 RightStick =>
        UnityEngine.InputSystem.Gamepad.current != null ? UnityEngine.InputSystem.Gamepad.current.rightStick.ReadValue() : Vector2.zero;

    internal static bool CompassGesture => Pad.L1 && RightStick.magnitude >= StickDeadZone;

    private static readonly AccessTools.FieldRef<ElementCompass, ElementTypeElementButtonDictionary> Buttons =
        AccessTools.FieldRefAccess<ElementCompass, ElementTypeElementButtonDictionary>("elementButtons");

    private static void UpdateCompass()
    {
        if (!Pad.L1 || !PlayableNow) { lastElement = -1; return; }
        Vector2 axis = RightStick;
        if (axis.magnitude < StickDeadZone) { lastElement = -1; return; }
        compassUsedDuringL1 = true;
        // same mapping as the game's own "compass by left stick": 8 sectors, Air at the top, clockwise
        var key = (PotionCraft.ObjectBased.ElementSystem.ElementType)Mathf.Clamp(
            Mathf.FloorToInt(Mathf.Repeat(Vector2.SignedAngle(axis, Vector2.up) + 22.5f, 360f) / 45f), 0, 7);
        if ((int)key == lastElement) return;
        lastElement = (int)key;
        var compass = Managers.Player.ElementCompass;
        if (compass == null) return;
        var buttons = Buttons(compass);
        if (buttons == null || !buttons.ContainsKey(key)) return;
        buttons[key].Activate(changeOnlyVisual: false);
        // With the free cursor on, the game's Activate arms "follow the cursor around the compass",
        // which re-picks the element under the cursor every frame and overrides the stick from then on.
        compass.TryToChangeElementByCursorOnUpdate = false;
    }

    /// <summary>
    /// Mirror of the game's bumper dispatch: if something on screen wants L1/R1 (haggling, books,
    /// build mode, map zoom…), leave it alone; otherwise they switch the player's inventory tabs.
    /// </summary>
    [HarmonyPatch(typeof(InputManager.GamepadBumperButtonsSubManager), nameof(InputManager.GamepadBumperButtonsSubManager.OnBumperDown))]
    private static class BumperPatch
    {
        private static bool Prefix(GamepadButton.ButtonCode bumperCode)
        {
            try
            {
                if (!PlayableNow || Managers.Room.CurrentRoomIndex == RoomIndex.Laboratory) return true;
                IGamepadBumperButtonsControlProvider provider = null;
                var sel = PotionCraft.Assemblies.GamepadNavigation.SlotSelector.CurrentlySelected;
                if (Managers.Cursor.grabbedInteractiveItem is IGamepadBumperButtonsControlProvider p1) provider = p1;
                else if (sel != null && sel.ParentInteractiveItem is IGamepadBumperButtonsControlProvider p2) provider = p2;
                else if (GamepadProvider.freeCursor.IsEnabled && Managers.Cursor.hoveredInteractiveItem is IGamepadBumperButtonsControlProvider p3) provider = p3;
                else
                {
                    var col = Managers.Cursor.collidersAroundCursor.FirstOrDefault(c => c != null && c.GetComponent<IGamepadBumperButtonsControlProvider>() != null);
                    if (col != null) provider = col.GetComponent<IGamepadBumperButtonsControlProvider>();
                }
                bool wanted = provider != null && provider.CanBumperButtonsControlProviderBeInteracted();
                var panel = wanted ? provider as InventoryPanelCollider : null;
                if (wanted && panel == null) return true;                   // haggle, books, build mode…
                if (!wanted && ZoomObject.allZoomObjects.Any(z => z != null && z.CanBeInteractedByGamepadBumperButtons())) return true;
                if (!wanted && Managers.Room.CurrentRoomIndex == RoomIndex.Meeting &&
                    Managers.Dialogue.State == DialogueState.Haggle) return true; // haggle difficulty

                if (bumperCode == GamepadButton.ButtonCode.LB)
                {
                    L1Pending = true;            // on release, unless L1 was used for the compass
                    compassUsedDuringL1 = false;
                    pendingPanel = panel;
                }
                else if (panel != null) panel.OnBumperDowned(bumperCode);
                else Actions.SwitchInventoryTab(bumperCode);
                return false;
            }
            catch (System.Exception e) { Plugin.Log.LogError(e); return true; }
        }
    }

    /// <summary>While L1 is held the right stick is for the compass: no map panning.</summary>
    [HarmonyPatch(typeof(InputManager.GamepadPanSubManager), "TryToPan")]
    private static class NoPanWithL1
    {
        private static bool Prefix() => !(Pad.L1 && (PlayableNow || BookControls.Active));
    }

    /// <summary>…and no list scrolling either.</summary>
    /// Lists only scroll vertically, yet the game scrolls them with any right-stick push, so a sideways
    /// push (L1 + stick in a book) crept the recipe list along with the stick's small vertical drift.
    [HarmonyPatch(typeof(ScrollView), "ScrollByRightStick")]
    private static class NoScrollWithL1
    {
        private static bool Prefix()
        {
            if (Pad.L1 && (PlayableNow || BookControls.Active)) return false;
            Vector2 s = RightStick;
            return Mathf.Abs(s.y) >= Mathf.Abs(s.x);
        }
    }
}
