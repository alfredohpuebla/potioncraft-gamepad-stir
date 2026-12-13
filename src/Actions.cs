using System.Linq;
using HarmonyLib;
using PotionCraft.InputSystem;
using PotionCraft.InventorySystem;
using PotionCraft.ManagersSystem;
using PotionCraft.ManagersSystem.RecipeMap;
using PotionCraft.ManagersSystem.Potion;
using PotionCraft.ObjectBased.Bellows;
using PotionCraft.ObjectBased.Cauldron;
using PotionCraft.ObjectBased.RecipeMap.RecipeMapItem.PathMapItem;
using PotionCraft.ObjectBased.Ladle;
using PotionCraft.ObjectBased.Stack;
using PotionCraft.ObjectBased.Stack.StackItem;
using PotionCraft.ObjectBased.UIElements.ZoomPanSystem;
using PotionCraft.Settings;
using UnityEngine;
using IngredientSO = PotionCraft.ScriptableObjects.Ingredient.Ingredient;
using StackObj = PotionCraft.ObjectBased.Stack.Stack;

namespace PotionCraftGamepadStir;

internal static class Actions
{
    public static bool Slow => Pad.L1;

    // ---------- R1: hold = grind, double tap = empty mortar into cauldron ----------
    private static float r1PressTime = -10f;
    private static float lastTapTime = -10f;
    private static bool r1Consumed;
    public static bool Grinding { get; private set; }

    public static void Update()
    {
        bool lab = Game.LabActive();
        float now = Time.unscaledTime;

        if (Pad.R1Down)
        {
            if (lab && now - lastTapTime <= Plugin.DoubleTapWindowMs.Value / 1000f)
            {
                r1Consumed = true; // second tap: dump, never grind on this press
                lastTapTime = -10f;
                EmptyMortarIntoCauldron();
            }
            else
            {
                r1Consumed = false;
            }
            r1PressTime = now;
        }
        if (Pad.R1Up)
        {
            bool wasTap = !r1Consumed && now - r1PressTime < Plugin.GrindHoldDelayMs.Value / 1000f;
            lastTapTime = wasTap ? now : -10f;
            r1Consumed = false;
        }

        Grinding = lab && Pad.R1 && !r1Consumed && now - r1PressTime >= Plugin.GrindHoldDelayMs.Value / 1000f;
        if (Grinding) Grind(Time.deltaTime, Slow ? Plugin.GrindSlow.Value : Plugin.GrindNormal.Value);
        else smashAcc = 0f;

        UpdateUp(lab, now);

        if (!lab) return;
        if (Pad.R3Down) CycleZoom();
        if (Pad.L1 && UnityEngine.InputSystem.Gamepad.current != null)
        {
            var dpad = UnityEngine.InputSystem.Gamepad.current.dpad;
            if (dpad.left.wasPressedThisFrame) SwitchInventoryTab(GamepadButton.ButtonCode.LB);
            if (dpad.right.wasPressedThisFrame) SwitchInventoryTab(GamepadButton.ButtonCode.RB);
        }
    }

    // ---------- d-pad up: hold = bellows, tap = upper room ----------
    public static int UpPulseFrame = -1;
    private static float upPressTime = -10f;
    private static bool upWasDown;
    /// <summary>D-pad up held past the hold delay: pour water (a short tap still goes to the upper room).</summary>
    public static bool UpHeld { get; private set; }
    /// <summary>L2 held: bellows.</summary>
    public static bool Heating => Pad.L2 && Game.LabActive();

    private static void UpdateUp(bool lab, float now)
    {
        bool up = Pad.DpadUp;
        if (up && !upWasDown) upPressTime = now;
        bool longPress = now - upPressTime >= Plugin.BellowsHoldDelayMs.Value / 1000f;
        if (!up && upWasDown && !longPress && lab) UpPulseFrame = Time.frameCount + 1; // tap: let the game go up
        upWasDown = up;
        UpHeld = lab && up && longPress;
    }

    // ---------- stir / pour values used by the patches ----------
    public static bool TryGetStir(out float v)
    {
        v = 0f;
        if (!Pad.R2 || !Game.LabActive()) return false;
        v = Slow ? Plugin.StirSlow.Value : Plugin.StirNormal.Value;
        return true;
    }

    public static bool TryGetPour(out float v)
    {
        v = 0f;
        if (!UpHeld || !Game.LabActive()) return false;
        v = Slow ? Plugin.PourSlow.Value : Plugin.PourNormal.Value;
        return true;
    }

    // ---------- grinding ----------
    // Constant speed: the overall grind status (what the map path shows) grows by
    // speed * MaxOverallPerSecond each second, whatever the ingredient or phase.
    // overall = Lerp(leaves, pile, p): pieces feed "leaves", the powder feeds "pile".
    private const float MaxOverallPerSecond = 0.5f; // 100 % = full grind in 2 s
    private const int MaxSmashesPerFrame = 4;
    private static float smashAcc; // grind budget (overall status units) not yet spent
    private static readonly AccessTools.FieldRef<SubstanceGrinding, float> TicksPerformed =
        AccessTools.FieldRefAccess<SubstanceGrinding, float>("grindTicksPerformed");

    private static void Grind(float dt, float speed)
    {
        if (speed <= 0f) return;
        StackObj stack = Managers.Ingredient.mortar != null ? Managers.Ingredient.mortar.ContainedStack : null;
        if (stack == null || !(Game.InventoryItemOf(stack) is IngredientSO ingredient)) { smashAcc = 0f; return; }

        var st = ingredient.substanceGrindingSettings;
        float p = Mathf.Clamp01(st.percentOfSubstanceGrinding);
        smashAcc += dt * speed * MaxOverallPerSecond;

        // 1) Pieces: smash one whenever the budget covers what that smash adds to the overall status.
        bool smashed = false;
        for (int n = 0; n < MaxSmashesPerFrame; n++)
        {
            var piece = stack.itemsFromThisStack.OfType<IngredientFromStack>()
                .Where(x => x != null && !x.IsDestroyed)
                .OrderBy(x => x.currentGrindState)
                .FirstOrDefault();
            if (piece == null) break;
            float delta = (1f - p) * ingredient.GetLeavesGrindingChange(piece.currentGrindState);
            if (smashAcc < delta) { smashed = true; break; } // wait, keep the budget
            smashAcc -= delta;
            if (!smashed) piece.soundController.OnGrind(1f);
            piece.TryToGrind();
            piece.SpawnPhysicalParticlesOnPestleInteraction(hitNotRub: true);
            smashed = true;
        }
        if (smashed) { stack.UpdateGrindedSubstance(); return; }

        // 2) Powder: linear in the pile status (the game's curve is skipped on purpose).
        var sg = stack.substanceGrinding;
        float full = st.grindTicksToFullGrind;
        ref float done = ref TicksPerformed(sg);
        if (p <= 0f || sg.CurrentGrindStatus >= 1f || done >= full) { smashAcc = 0f; return; }
        float pile = Mathf.Min(1f, sg.CurrentGrindStatus + smashAcc / p);
        smashAcc = 0f;
        done = pile >= 1f ? full : Mathf.Max(done, pile * full);
        sg.CurrentGrindStatus = pile;
        stack.UpdateGrindedSubstance();
        if (stack.grindedSubstanceInMortar != null) stack.grindedSubstanceInMortar.animator.Animate(speed);
    }

    private static readonly AccessTools.FieldRef<StackObj, bool> ThrownNow =
        AccessTools.FieldRefAccess<StackObj, bool>("isThrownSomewhereRightNow");

    private static void EmptyMortarIntoCauldron()
    {
        StackObj stack = Managers.Ingredient.mortar != null ? Managers.Ingredient.mortar.ContainedStack : null;
        if (stack == null || !(Game.InventoryItemOf(stack) is IngredientSO ingredient)) return;
        try
        {
            // Like the game's "throw to cauldron" (Stack.VacuumItem), but starting from the mortar
            // instead of the cursor position.
            ThrownNow(stack) = true;
            StackThrower.TryThrowToCauldron(stack, stack.transform.position, ingredient);
        }
        catch (System.Exception e) { Plugin.Log.LogError(e); }
    }

    // ---------- R3: map zoom by levels, wrapping to the first ----------
    private static void CycleZoom()
    {
        var zoom = ZoomObject.allZoomObjects.FirstOrDefault(z => z != null && z.CanBeInteractedByGamepadBumperButtons());
        if (zoom == null) return;
        int n = Mathf.Max(2, Plugin.ZoomLevels.Value);
        float now = zoom.ZoomNow;
        float target = 0f;
        for (int i = 1; i < n; i++)
        {
            float level = i / (float)(n - 1);
            if (level > now + 0.02f) { target = level; break; }
        }
        zoom.SetZoom(target, animated: true);
    }

    // ---------- L1 + d-pad left/right: inventory tabs (L1/R1 no longer reach the game in the lab) ----------
    internal static void SwitchInventoryTab(GamepadButton.ButtonCode dir)
    {
        var panel = Object.FindObjectsByType<InventoryPanelCollider>(FindObjectsSortMode.None)
            .FirstOrDefault(c => c.isActiveAndEnabled && c.inventoryPanel != null &&
                                 c.inventoryPanel.GetOwner() == Inventory.Owner.Player);
        panel?.OnBumperDowned(dir);
    }
}

/// <summary>Bellows: add heat like pumping does (and record it in the recipe the same way).</summary>
[HarmonyPatch(typeof(BellowsCoals), "Heat_Update")]
internal static class BellowsPatch
{
    private const float MaxHeatPerSecond = 1.5f;
    private static readonly System.Reflection.MethodInfo SetHeat =
        AccessTools.PropertySetter(typeof(PotionCraft.ObjectBased.Coals.Coals), "Heat");

    private static void Postfix(BellowsCoals __instance)
    {
        if (!Actions.Heating) return;
        float speed = Actions.Slow ? Plugin.HeatSlow.Value : Plugin.HeatNormal.Value;
        float add = speed * MaxHeatPerSecond * Time.deltaTime;
        if (add <= 0f) return;
        if (Managers.RecipeMap.CanEffectBeCollected())
            PotionManager.RecipeMarksSubManager.AddBellowsMark(Managers.Potion.recipeMarks.GetMarksList(), add);
        SetHeat.Invoke(__instance, new object[] { Mathf.Clamp01(__instance.Heat + add) });
    }
}

/// <summary>While R1 is held, show the path of what is in the mortar (as if hovering it with the pestle).</summary>
[HarmonyPatch(typeof(PotionComponentHintPainter), nameof(PotionComponentHintPainter.RepaintPathIfNecessary))]
internal static class MortarPathPatch
{
    private static readonly System.Reflection.MethodInfo InteractWithStack = AccessTools.Method(
        typeof(PotionComponentHintPainter), "InteractWithStack",
        new[] { typeof(StackObj), typeof(float), typeof(bool).MakeByRefType() });

    private static readonly System.Reflection.MethodInfo HideHints =
        AccessTools.Method(typeof(PotionComponentHintPainter), "HideHints");
    private static readonly System.Reflection.MethodInfo IsAnyHintShowing =
        AccessTools.Method(typeof(PotionComponentHintPainter), "IsAnyHintShowing");

    private static bool Prefix(PotionComponentHintPainter __instance)
    {
        // While the mod moves the potion (stir / water), hide the hovered ingredient's path:
        // it looks like the route you are about to follow.
        if (Plugin.HidePathWhileMoving.Value && (Actions.TryGetStir(out _) || Actions.TryGetPour(out _)))
        {
            if ((bool)IsAnyHintShowing.Invoke(__instance, null))
                HideHints.Invoke(__instance, new object[] { 0.15f, PotionComponentHintPainter.HintType.None, Managers.RecipeMap });
            __instance.Reset(); // on release the hint of what is hovered comes back
            return false;
        }
        if (!Plugin.ShowMortarPath.Value || !Pad.R1 || !Game.LabActive()) return true;
        StackObj stack = Managers.Ingredient.mortar != null ? Managers.Ingredient.mortar.ContainedStack : null;
        if (stack == null || !(Game.InventoryItemOf(stack) is IngredientSO)) return true;
        float time = Settings<RecipeMapManagerPathSettings>.Asset.pathHintFadeOutTimeOnHintChanging;
        InteractWithStack.Invoke(__instance, new object[] { stack, time, false });
        return false;
    }
}

/// <summary>Stirring: override the value the cauldron computes from the spoon's motion.</summary>
[HarmonyPatch(typeof(Cauldron), "UpdateStirringValue")]
internal static class StirPatch
{
    private static void Postfix(Cauldron __instance)
    {
        if (!Actions.TryGetStir(out float v))
        {
            // the spoon was being moved by the mod: its own speed must not stir
            if (ToolAnimations.SpoonBlocked) { __instance.StirringValue = 0f; __instance.StirringValueSound = 0f; }
            return;
        }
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
        if (!Actions.TryGetPour(out float v) || v <= 0f)
        {
            if (!Animations.LadleBlocked) return true;
            Managers.RecipeMap.isMovingByLadleStarted = false; // ladle swinging back after the mod tilted it
            return false;
        }
        Managers.RecipeMap.MoveIndicatorByLadle(v);
        Managers.Ingredient.coals.CoolOnPouring(HeatCooling(__instance).Evaluate(v));
        return false;
    }
}

/// <summary>
/// A path hint that is fading out has its ingredient set to null (PathMapItem.FadeOutPathHint),
/// but it stays in the list that is recalculated when the indicator rotates. Pouring can rotate
/// the indicator during that fade, which made the game throw a NullReferenceException.
/// </summary>
[HarmonyPatch]
internal static class NullHintPathGuard
{
    private static System.Collections.Generic.IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(PotionCraft.ObjectBased.RecipeMap.Path.NonTeleportationNonFixedHint), "SetIngredientPath");
        yield return AccessTools.Method(typeof(PotionCraft.ObjectBased.RecipeMap.Path.TeleportationNonFixedHint), "SetIngredientPath");
    }

    private static bool Prefix(IngredientSO ingredient) => ingredient != null;
}
