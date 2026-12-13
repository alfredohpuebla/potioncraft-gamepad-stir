using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace PotionCraftGamepadStir;

[BepInPlugin(Guid, "Gamepad Stir", Version)]
public class Plugin : BaseUnityPlugin
{
    public const string Guid = "alfredo.potioncraft.gamepadstir";
    public const string Version = "2.12.1";

    internal static ManualLogSource Log;
    internal static ConfigFile Cfg;

    internal static ConfigEntry<bool> Enabled;
    internal static ConfigEntry<bool> ShowHelpBar;
    internal static ConfigEntry<string> Language;
    internal static ConfigEntry<bool> BlockFreeCursorInLab;

    internal static ConfigEntry<float> StirNormal;
    internal static ConfigEntry<float> StirSlow;
    internal static ConfigEntry<bool> StirIgnoresHeat;
    internal static ConfigEntry<float> PourNormal;
    internal static ConfigEntry<float> PourSlow;
    internal static ConfigEntry<float> GrindNormal;
    internal static ConfigEntry<float> GrindSlow;
    internal static ConfigEntry<float> HeatNormal;
    internal static ConfigEntry<float> HeatSlow;
    internal static ConfigEntry<bool> ShowMortarPath;
    internal static ConfigEntry<bool> HidePathWhileMoving;

    internal static ConfigEntry<float> TriggerThreshold;
    internal static ConfigEntry<int> DoubleTapWindowMs;
    internal static ConfigEntry<int> GrindHoldDelayMs;
    internal static ConfigEntry<int> ZoomLevels;
    internal static ConfigEntry<int> BellowsHoldDelayMs;

    private HelpBar helpBar;
    private SettingsPanel settingsPanel;

    private void Awake()
    {
        Log = Logger;
        Cfg = Config;
        Config.SaveOnConfigSet = false;

        Enabled = Config.Bind("General", "Enabled", true, "Enable the mod.");
        Language = Config.Bind("General", "Language", "Auto", new ConfigDescription(
            "Language of the mod's texts. Auto: Spanish when the game is in Spanish, English otherwise.",
            new AcceptableValueList<string>("Auto", "Español", "English")));
        ShowHelpBar = Config.Bind("General", "ShowHelpBar", true, "Show the button help bar at the bottom of the lab, the shop and the garden.");
        BlockFreeCursorInLab = Config.Bind("General", "BlockFreeCursorInLab", true,
            "In the lab, R2 only stirs (the game's free cursor on R2 is disabled there).");

        StirNormal = Bind("Stir", "NormalSpeed", 0.5f, "Stirring strength with R2 (1 = fastest the game allows by hand).");
        StirSlow = Bind("Stir", "SlowSpeed", 0.05f, "Stirring strength with L1 + R2.");
        StirIgnoresHeat = Config.Bind("Stir", "IgnoreHeat", false,
            "If false, stirring speed still depends on the coals' heat like in the vanilla game.");
        PourNormal = Bind("Pour", "NormalSpeed", 1.0f, "Pouring value with d-pad up held (1 = full stream).");
        PourSlow = Bind("Pour", "SlowSpeed", 0.1f, "Pouring value with L1 + d-pad up held.");
        GrindNormal = Bind("Grind", "NormalSpeed", 0.5f, "Grinding speed with R1 held (1 = a full grind in about 2 s).");
        GrindSlow = Bind("Grind", "SlowSpeed", 0.1f, "Grinding speed with L1 + R1 held.");
        HidePathWhileMoving = Config.Bind("General", "HideIngredientPathWhileStirringOrPouring", true,
            "Hide the path preview of the hovered ingredient while R2 stirs or water is poured.");
        ShowMortarPath = Config.Bind("Grind", "ShowPathWhileHoldingR1", true,
            "While R1 is held, the recipe map shows the path of what is in the mortar.");
        HeatNormal = Bind("Bellows", "NormalSpeed", 0.5f, "Heating speed with L2 (1 = 1.5 heat/s).");
        HeatSlow = Bind("Bellows", "SlowSpeed", 0.1f, "Heating speed with L1 + L2.");

        TriggerThreshold = Config.Bind("Input", "TriggerThreshold", 0.4f,
            new ConfigDescription("How far a trigger must be pressed to count as held.",
                new AcceptableValueRange<float>(0.05f, 0.95f)));
        DoubleTapWindowMs = Config.Bind("Input", "DoubleTapWindowMs", 300,
            new ConfigDescription("Max time between two R1 taps to empty the mortar into the cauldron.",
                new AcceptableValueRange<int>(100, 800)));
        GrindHoldDelayMs = Config.Bind("Input", "GrindHoldDelayMs", 180,
            new ConfigDescription("R1 must be held this long before grinding starts (so taps never grind).",
                new AcceptableValueRange<int>(50, 600)));
        ZoomLevels = Config.Bind("Input", "ZoomLevels", 4,
            new ConfigDescription("Number of map zoom levels cycled with R3.", new AcceptableValueRange<int>(2, 8)));
        BellowsHoldDelayMs = Config.Bind("Input", "BellowsHoldDelayMs", 200,
            new ConfigDescription("In the lab, d-pad up held this long pours water; a shorter tap goes to the upper room.",
                new AcceptableValueRange<int>(80, 600)));

        // Patching is delayed until the game is loaded: patching the input classes here (at startup) makes
        // Mono initialise the game's NewInputWrapper before PlayerInput exists, which breaks all input.
        settingsPanel = new SettingsPanel();
        helpBar = new HelpBar(settingsPanel);
        Log.LogInfo($"Gamepad Stir {Version} loaded");
    }

    private ConfigEntry<float> Bind(string section, string key, float def, string desc) =>
        Config.Bind(section, key, def, new ConfigDescription(desc, new AcceptableValueRange<float>(0f, 1f)));

    private bool patched;

    private void Update()
    {
        GameArt.Poll(); // from the very start: the leaf pattern only exists during the loading screen
        if (!patched)
        {
            if (!Game.Loaded) return;
            patched = true;
            try
            {
                new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
                Log.LogInfo("Patches applied");
            }
            catch (System.Exception e) { Log.LogError(e); }
        }
        Pad.Update();
        Rebinder.TryApply();
        settingsPanel.Update();
        Actions.Update();
        ToolAnimations.Update();
        SlotRescue.Update();
        InventoryControls.Update();
        BookControls.Update();
        if (Pad.ADown) LogAPress();
    }

    /// <summary>Diagnostics for popups whose button does not react to A: what the game thinks is selected.</summary>
    private static void LogAPress()
    {
        try
        {
            if (DarkScreenSystem.DarkScreen.AreActiveObjectsNull()) return;
            var sel = PotionCraft.Assemblies.GamepadNavigation.SlotSelector.CurrentlySelected;
            string item = sel != null && sel.ParentInteractiveItem != null ? sel.ParentInteractiveItem.GetType().Name : "-";
            Log.LogInfo($"A on dark screen: controls={PotionCraft.ManagersSystem.Managers.Input.controlsProvider?.GetType().Name} " +
                        $"slot={(sel != null ? sel.name : "null")} item={item} padEnabled={PotionCraft.InputSystem.GamepadButtonBase.gamepadInputEnabled}");
        }
        catch (System.Exception e) { Log.LogError(e); }
    }

    private void OnGUI()
    {
        if (!patched) return;
        settingsPanel.OnGUI();
        helpBar.OnGUI();
    }
}
