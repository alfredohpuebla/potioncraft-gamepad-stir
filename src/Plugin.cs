using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using DarkScreenSystem;
using HarmonyLib;
using PotionCraft.InputSystem;
using PotionCraft.ManagersSystem;
using PotionCraft.ManagersSystem.Input;
using PotionCraft.ManagersSystem.RecipeMap;
using PotionCraft.ObjectBased;
using PotionCraft.ObjectBased.Cauldron;
using PotionCraft.ObjectBased.Ladle;
using PotionCraft.SceneLoader;
using PotionCraft.Settings;
using UnityEngine;
using InputKey = UnityEngine.InputSystem.Key;
using UGamepad = UnityEngine.InputSystem.Gamepad;
using UKeyboard = UnityEngine.InputSystem.Keyboard;

namespace PotionCraftGamepadStir;

[BepInPlugin(Guid, "Gamepad Stir", Version)]
public class Plugin : BaseUnityPlugin
{
    public const string Guid = "alfredo.potioncraft.gamepadstir";
    public const string Version = "1.1.0";

    internal static ManualLogSource Log;

    internal static ConfigEntry<bool> Enabled;
    internal static ConfigEntry<float> StirNormal;
    internal static ConfigEntry<float> StirSlow;
    internal static ConfigEntry<float> PourNormal;
    internal static ConfigEntry<float> PourSlow;
    internal static ConfigEntry<bool> StirIgnoresHeat;
    internal static ConfigEntry<float> TriggerThreshold;
    internal static ConfigEntry<InputKey> StirKey;
    internal static ConfigEntry<InputKey> PourKey;
    internal static ConfigEntry<InputKey> SlowKey;
    internal static ConfigEntry<int> LbDelayMs;

    private void Awake()
    {
        Log = Logger;

        Enabled = Config.Bind("General", "Enabled", true, "Enable the mod.");

        StirNormal = Config.Bind("Stir", "NormalSpeed", 0.5f,
            new ConfigDescription("Stirring strength while holding RT (1 = fastest the game allows by hand).",
                new AcceptableValueRange<float>(0f, 1f)));
        StirSlow = Config.Bind("Stir", "SlowSpeed", 0.05f,
            new ConfigDescription("Stirring strength while holding RT + LB.",
                new AcceptableValueRange<float>(0f, 1f)));
        StirIgnoresHeat = Config.Bind("Stir", "IgnoreHeat", false,
            "If false, stirring speed still depends on the coals' heat like in the vanilla game.");

        PourNormal = Config.Bind("Pour", "NormalSpeed", 1.0f,
            new ConfigDescription("Pouring value while holding R3 (click right stick) (1 = full stream).",
                new AcceptableValueRange<float>(0f, 1f)));
        PourSlow = Config.Bind("Pour", "SlowSpeed", 0.1f,
            new ConfigDescription("Pouring value while holding R3 + LB.",
                new AcceptableValueRange<float>(0f, 1f)));

        TriggerThreshold = Config.Bind("Input", "TriggerThreshold", 0.4f,
            new ConfigDescription("How far a trigger must be pressed to count as held.",
                new AcceptableValueRange<float>(0.05f, 0.95f)));
        StirKey = Config.Bind("Input", "KeyboardStirKey", InputKey.None, "Optional keyboard key that acts like RT.");
        PourKey = Config.Bind("Input", "KeyboardPourKey", InputKey.None, "Optional keyboard key that acts like R3 (pour).");
        SlowKey = Config.Bind("Input", "KeyboardSlowKey", InputKey.None, "Optional keyboard key that acts like LB.");
        LbDelayMs = Config.Bind("Input", "LbDelayMs", 250,
            new ConfigDescription("In the lab, LB is held back this long: if you press RT/R3 meanwhile it only acts as the slow modifier, otherwise it is passed to the game (zoom, inventory pages).",
                new AcceptableValueRange<int>(0, 1000)));

        new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
        Log.LogInfo($"Gamepad Stir {Version} loaded");
    }

    // ---------- input ----------

    private static bool KeyHeld(InputKey key)
    {
        if (key == InputKey.None) return false;
        var kb = UKeyboard.current;
        return kb != null && kb[key].isPressed;
    }

    internal static bool StirHeld()
    {
        var pad = UGamepad.current;
        return (pad != null && pad.rightTrigger.ReadValue() >= TriggerThreshold.Value) || KeyHeld(StirKey.Value);
    }

    internal static bool PourHeld()
    {
        var pad = UGamepad.current;
        return (pad != null && pad.rightStickButton.isPressed) || KeyHeld(PourKey.Value);
    }

    internal static bool SlowHeld()
    {
        var pad = UGamepad.current;
        return (pad != null && pad.leftShoulder.isPressed) || KeyHeld(SlowKey.Value);
    }

    private static bool PadLbHeld()
    {
        var pad = UGamepad.current;
        return pad != null && pad.leftShoulder.isPressed;
    }

    // ---------- deferred LB ----------
    // In the lab, LB is held back for LbDelayMs. If RT/R3 is pressed meanwhile, LB was the slow
    // modifier and the game never sees it; otherwise it is replayed to the game.

    internal static bool LbDeferred;
    internal static float LbDownTime;
    internal static bool LbPassThrough;

    private void Update()
    {
        if (!LbDeferred) return;
        if (StirHeld() || PourHeld())
        {
            LbDeferred = false; // used as modifier
        }
        else if (!PadLbHeld())
        {
            LbDeferred = false; // quick tap: replay press + release
            ReplayLbDown();
            InputManager.GamepadBumperButtonsSubManager.OnBumperUp(GamepadButton.ButtonCode.LB);
        }
        else if ((Time.unscaledTime - LbDownTime) * 1000f >= LbDelayMs.Value)
        {
            LbDeferred = false; // long hold without trigger: hand it to the game (it gets the release itself)
            ReplayLbDown();
        }
    }

    private static void ReplayLbDown()
    {
        LbPassThrough = true;
        try { InputManager.GamepadBumperButtonsSubManager.OnBumperDown(GamepadButton.ButtonCode.LB); }
        catch (System.Exception e) { Log.LogError(e); }
        finally { LbPassThrough = false; }
    }

    /// <summary>True when we are in the lab, with no book/menu/dialog on top and input not blocked.</summary>
    internal static bool CanAct()
    {
        if (!Enabled.Value) return false;
        if (!ObjectsLoader.isLoaded || GameUnloader.IsUnloadingStarted()) return false;
        if (Time.timeScale <= 0f) return false;
        if (Managers.Room.CurrentRoomIndex != RoomIndex.Laboratory) return false;
        if (Managers.Input.HasInputGotToBeDisabled()) return false;
        if (!DarkScreen.AreActiveObjectsNull()) return false;
        return true;
    }

    internal static bool TryGetStir(out float value)
    {
        value = 0f;
        if (!StirHeld() || !CanAct()) return false;
        value = SlowHeld() ? StirSlow.Value : StirNormal.Value;
        return true;
    }

    internal static bool TryGetPour(out float value)
    {
        value = 0f;
        if (!PourHeld() || !CanAct()) return false;
        value = SlowHeld() ? PourSlow.Value : PourNormal.Value;
        return true;
    }
}

/// <summary>Stirring: override the value the cauldron computes from the spoon's motion.</summary>
[HarmonyPatch(typeof(Cauldron), "UpdateStirringValue")]
internal static class StirPatch
{
    private static void Postfix(Cauldron __instance)
    {
        if (!Plugin.TryGetStir(out float v)) return;

        if (!Plugin.StirIgnoresHeat.Value)
        {
            float heat = Settings<RecipeMapManagerIndicatorSettings>.Asset
                .indicatorSpeedCoalsHeatDependence.Evaluate(Managers.Ingredient.coals.Heat);
            v *= Mathf.Clamp01(heat);
        }
        __instance.StirringValue = v;
        __instance.StirringValueSound = v;
    }
}

/// <summary>Pouring: move the indicator towards the base as if the ladle were tilted.</summary>
[HarmonyPatch(typeof(WaterStream), nameof(WaterStream.MoveIndicatorByLadle))]
internal static class PourPatch
{
    private static readonly AccessTools.FieldRef<WaterStream, AnimationCurve> HeatCooling =
        AccessTools.FieldRefAccess<WaterStream, AnimationCurve>("heatCoolingDependence");

    private static bool Prefix(WaterStream __instance)
    {
        if (!Plugin.TryGetPour(out float v) || v <= 0f) return true;

        Managers.RecipeMap.MoveIndicatorByLadle(v);
        Managers.Ingredient.coals.CoolOnPouring(HeatCooling(__instance).Evaluate(v));
        return false;
    }
}

/// <summary>In the lab, LB is our "slow" modifier: hold it back from the game (see Plugin.Update).</summary>
[HarmonyPatch(typeof(InputManager.GamepadBumperButtonsSubManager), nameof(InputManager.GamepadBumperButtonsSubManager.OnBumperDown))]
internal static class BumperPatch
{
    private static bool Prefix(GamepadButton.ButtonCode bumperCode)
    {
        if (bumperCode != GamepadButton.ButtonCode.LB || Plugin.LbPassThrough) return true;
        if (!Plugin.CanAct()) return true;
        if (Plugin.StirHeld() || Plugin.PourHeld()) return false; // modifier while already stirring/pouring
        if (Plugin.LbDelayMs.Value <= 0) return true;
        Plugin.LbDeferred = true;
        Plugin.LbDownTime = Time.unscaledTime;
        return false;
    }
}
