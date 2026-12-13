using DarkScreenSystem;
using HarmonyLib;
using PotionCraft.InputSystem;
using PotionCraft.ManagersSystem;
using PotionCraft.ObjectBased;
using PotionCraft.SceneLoader;
using UnityEngine;
using UGamepad = UnityEngine.InputSystem.Gamepad;

namespace PotionCraftGamepadStir;

/// <summary>Raw controller state (read straight from Unity, never masked).</summary>
internal static class Pad
{
    public static bool R2, L2, R1, L1, R3, Select, Start, A, B, Up, Down, Left, Right;
    public static bool R1Down, R1Up, R3Down, SelectDown, ADown, BDown, StartDown, LeftDown, RightDown;
    private static bool pR1, pR3, pSelect, pA, pB, pStart, pLeft, pRight;

    public static void Update()
    {
        var p = UGamepad.current;
        float th = Plugin.TriggerThreshold.Value;
        R2 = p != null && p.rightTrigger.ReadValue() >= th;
        L2 = p != null && p.leftTrigger.ReadValue() >= th;
        R1 = p != null && p.rightShoulder.isPressed;
        L1 = p != null && p.leftShoulder.isPressed;
        R3 = p != null && p.rightStickButton.isPressed;
        Select = p != null && p.selectButton.isPressed;
        Start = p != null && p.startButton.isPressed;
        A = p != null && p.buttonSouth.isPressed;
        B = p != null && p.buttonEast.isPressed;
        Up = p != null && (p.dpad.up.isPressed || p.leftStick.ReadValue().y > 0.6f);
        Down = p != null && (p.dpad.down.isPressed || p.leftStick.ReadValue().y < -0.6f);
        Left = p != null && (p.dpad.left.isPressed || p.leftStick.ReadValue().x < -0.6f);
        Right = p != null && (p.dpad.right.isPressed || p.leftStick.ReadValue().x > 0.6f);

        R1Down = R1 && !pR1; R1Up = !R1 && pR1;
        R3Down = R3 && !pR3;
        SelectDown = Select && !pSelect;
        ADown = A && !pA; BDown = B && !pB; StartDown = Start && !pStart;
        LeftDown = Left && !pLeft; RightDown = Right && !pRight;
        pR1 = R1; pR3 = R3; pSelect = Select; pA = A; pB = B; pStart = Start; pLeft = Left; pRight = Right;
    }

    public static bool DpadUp => UGamepad.current != null && UGamepad.current.dpad.up.isPressed;
    public static bool DpadLeft => UGamepad.current != null && UGamepad.current.dpad.left.isPressed;
    public static bool DpadRight => UGamepad.current != null && UGamepad.current.dpad.right.isPressed;
}

internal static class Game
{
    /// <summary>The game's InventoryItem property is internal: read it by reflection.</summary>
    public static object InventoryItemOf(object o) =>
        o == null ? null : Traverse.Create(o).Property("InventoryItem").GetValue();

    /// <summary>Whose panel an inventory object is in (InventoryObject.ItemsPanel is internal).</summary>
    public static PotionCraft.InventorySystem.Inventory.Owner? InventoryOwnerOf(object o)
    {
        var panel = o == null ? null : Traverse.Create(o).Property("ItemsPanel").GetValue();
        if (panel == null) return null;
        return Traverse.Create(panel).Method("GetOwner").GetValue<PotionCraft.InventorySystem.Inventory.Owner>();
    }

    public static bool Loaded => ObjectsLoader.isLoaded && !GameUnloader.IsUnloadingStarted();

    /// <summary>In the lab, playing (no menu, book, dialog or radial menu on screen).</summary>
    public static bool LabActive() => RoomActive(RoomIndex.Laboratory);

    /// <summary>That room is on screen and playable: no menu, no popup, input not disabled.</summary>
    public static bool RoomActive(RoomIndex room)
    {
        if (!Plugin.Enabled.Value || !Loaded) return false;
        if (Managers.Room.CurrentRoomIndex != room) return false;
        if (Managers.Menu.IsMenuOpened) return false;
        if (Managers.Input.HasInputGotToBeDisabled()) return false;
        if (!DarkScreen.AreActiveObjectsNull()) return false;
        return true;
    }
}

/// <summary>Moves the radial menu from L2 to Select, and leaves only Start for the pause menu.</summary>
internal static class Rebinder
{
    private static bool done;
    private static readonly AccessTools.FieldRef<Command, HotKey[]> HotKeys =
        AccessTools.FieldRefAccess<Command, HotKey[]>("hotKeys");

    public static void TryApply()
    {
        if (done || !Game.Loaded) return;
        done = true;
        try
        {
            HotKeys(Commands.showRadialMenu) = new[] { new HotKey(GamepadButton.Get(GamepadButton.ButtonCode.Back)) };
            HotKeys(Commands.gamepadMenu) = new[] { new HotKey(GamepadButton.Get(GamepadButton.ButtonCode.Start)) };
            Plugin.Log.LogInfo("Radial menu moved to Select; pause menu only on Start");
        }
        catch (System.Exception e) { Plugin.Log.LogError(e); }
    }
}

/// <summary>Hides from the game the buttons the mod owns in the lab.</summary>
internal static class Mask
{
    private static readonly AccessTools.FieldRef<Button, bool> CurrentInput =
        AccessTools.FieldRefAccess<Button, bool>("currentInput");
    private static readonly AccessTools.FieldRef<GamepadButton, GamepadButton.ButtonCode> KeyCode =
        AccessTools.FieldRefAccess<GamepadButton, GamepadButton.ButtonCode>("keyCode");
    private static readonly AccessTools.FieldRef<GamepadTrigger, GamepadTrigger.Side> Side =
        AccessTools.FieldRefAccess<GamepadTrigger, GamepadTrigger.Side>("side");
    private static readonly AccessTools.FieldRef<GamepadDpad, GamepadDpad.DpadCode> Dpad =
        AccessTools.FieldRefAccess<GamepadDpad, GamepadDpad.DpadCode>("dpadCode");

    // Evaluated once per frame (many Button objects ask).
    private static int cachedFrame = -1;
    private static bool cachedLab;
    private static bool Lab()
    {
        if (Time.frameCount != cachedFrame)
        {
            cachedFrame = Time.frameCount;
            cachedLab = Game.LabActive();
        }
        return cachedLab;
    }

    [HarmonyPatch(typeof(GamepadButton), "UpdateGamepadInput")]
    private static class ButtonPatch
    {
        private static void Postfix(GamepadButton __instance)
        {
            var code = KeyCode(__instance);
            if ((code == GamepadButton.ButtonCode.LB || code == GamepadButton.ButtonCode.RB) && Lab())
                CurrentInput(__instance) = false;
        }
    }

    [HarmonyPatch(typeof(GamepadTrigger), "UpdateGamepadInput")]
    private static class TriggerPatch
    {
        private static void Postfix(GamepadTrigger __instance)
        {
            if (!Lab()) return;
            if (Side(__instance) == GamepadTrigger.Side.Left || Plugin.BlockFreeCursorInLab.Value)
                CurrentInput(__instance) = false;
        }
    }

    [HarmonyPatch(typeof(GamepadDpad), "UpdateGamepadInput")]
    private static class DpadPatch
    {
        private static void Postfix(GamepadDpad __instance)
        {
            var c = Dpad(__instance);
            if (c == GamepadDpad.DpadCode.Up)
            {
                // In the lab the mod owns d-pad up (hold = bellows); a short tap is replayed as a 1-frame press.
                if (Lab() || Time.frameCount == Actions.UpPulseFrame)
                    CurrentInput(__instance) = Time.frameCount == Actions.UpPulseFrame;
                return;
            }
            if ((c == GamepadDpad.DpadCode.Left || c == GamepadDpad.DpadCode.Right) && Pad.L1 && Lab())
                CurrentInput(__instance) = false;
        }
    }
}
