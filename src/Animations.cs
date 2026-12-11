using HarmonyLib;
using PotionCraft.ManagersSystem;
using PotionCraft.ObjectBased.Arm;
using PotionCraft.ObjectBased.Bellows;
using PotionCraft.ObjectBased.InteractiveItem;
using PotionCraft.ObjectBased.Ladle;
using System.Linq;
using UnityEngine;

namespace PotionCraftGamepadStir;

/// <summary>
/// Purely visual: moves the ladle and the bellows while the mod pours / heats.
/// The game's own effects from that movement are blocked, so the mod stays the only source.
/// </summary>
internal static class Animations
{
    private const float ReturnTimeout = 4f;

    // ---------- ladle ----------
    private const float LadleDegPerSecond = 120f;
    internal static bool LadleDriven;      // the mod is tilting the ladle right now
    internal static float LadleReleasedAt = -10f; // swinging back: vanilla pouring blocked until it rests
    internal static bool LadleBlocked =>
        LadleDriven || (LadleReleasedAt > 0f && Time.time - LadleReleasedAt < ReturnTimeout);

    // ---------- bellows ----------
    private const float BellowsDegPerSecond = 400f;
    internal static bool BellowsDriven;
    internal static float BellowsReleasedAt = -10f;
    internal static float BellowsPhase;
    internal static bool BellowsBlocked =>
        BellowsDriven || (BellowsReleasedAt > 0f && Time.time - BellowsReleasedAt < ReturnTimeout);

    internal static float Signed(float a) => Mathf.DeltaAngle(0f, a);

    internal static float LadleTarget(Ladle ladle, float speed)
    {
        // The ladle rests at 0 and pours past pouringStartsAt; tilt towards the end of its range
        // on that side (for the ladle that is upAngle, not downAngle).
        float start = PourStart(ladle);
        float up = Signed(Up(ladle)), down = Signed(Down(ladle));
        float end = Mathf.Sign(up) == Mathf.Sign(start) ? up : down;
        float past = start + Mathf.Sign(start) * 4f;
        // slow → just past the pouring point, normal/fast → most of the way
        return Mathf.Lerp(past, end, Mathf.Lerp(0.15f, 0.75f, Mathf.Clamp01(speed)));
    }

    internal static float Step(float current, float target, float degPerSecond) =>
        Mathf.MoveTowards(current, target, degPerSecond * Time.deltaTime);

    internal const float LadleSpeed = LadleDegPerSecond;
    internal const float BellowsSpeed = BellowsDegPerSecond;

    // RotatableItem / WaterStream fields are internal to the game assembly.
    private static readonly AccessTools.FieldRef<RotatableItem, float> DownF = AccessTools.FieldRefAccess<RotatableItem, float>("downAngle");
    private static readonly AccessTools.FieldRef<RotatableItem, float> UpF = AccessTools.FieldRefAccess<RotatableItem, float>("upAngle");
    private static readonly AccessTools.FieldRef<RotatableItem, bool> CwF = AccessTools.FieldRefAccess<RotatableItem, bool>("clockwiseRotation");
    private static readonly AccessTools.FieldRef<RotatableItem, Transform> PartF = AccessTools.FieldRefAccess<RotatableItem, Transform>("rotatablePart");
    private static readonly AccessTools.FieldRef<WaterStream, float> PourStartF = AccessTools.FieldRefAccess<WaterStream, float>("pouringStartsAt");
    internal static float Down(RotatableItem i) => DownF(i);
    internal static float Up(RotatableItem i) => UpF(i);
    internal static bool Cw(RotatableItem i) => CwF(i);
    internal static float Angle(RotatableItem i) => Signed(PartF(i).localEulerAngles.z);
    internal static float PourStart(Ladle l) => PourStartF(l.waterStream);
}

[HarmonyPatch(typeof(Ladle), "GetNextAngleWhenNotGrabbed")]
internal static class LadleAnimPatch
{
    private static readonly System.Reflection.MethodInfo SetFluctuation =
        AccessTools.Method(typeof(Ladle), "SetFluctuationVariables");
    private static bool logged;

    private static bool Prefix(Ladle __instance, ref float __result)
    {
        bool pour = Actions.TryGetPour(out float v) && v > 0f;
        float current = Animations.Angle(__instance);
        if (pour)
        {
            if (!logged)
            {
                logged = true;
                Plugin.Log.LogInfo($"Ladle angles: up={Animations.Up(__instance)} down={Animations.Down(__instance)} " +
                                   $"pourStart={Animations.PourStart(__instance)} cw={Animations.Cw(__instance)}");
            }
            Animations.LadleDriven = true;
            __result = Animations.Step(current, Animations.LadleTarget(__instance, v), Animations.LadleSpeed);
            return false;
        }
        if (Animations.LadleDriven)
        {
            // released: let it swing back like when you let go of it with the cursor
            Animations.LadleDriven = false;
            Animations.LadleReleasedAt = Time.time;
            SetFluctuation.Invoke(__instance, null);
        }
        return true;
    }

    private static void Postfix(Ladle __instance)
    {
        if (!Animations.LadleDriven && Animations.LadleReleasedAt > 0f &&
            Mathf.Abs(Animations.Angle(__instance)) < Mathf.Abs(Animations.PourStart(__instance)) - 2f &&
            Time.time - Animations.LadleReleasedAt > 0.5f)
            Animations.LadleReleasedAt = -10f; // back above the pouring point: vanilla behaviour again
    }
}

[HarmonyPatch(typeof(Arm), "GetNextAngleWhenNotGrabbed")]
internal static class BellowsAnimPatch
{
    private static bool logged;

    private static bool Prefix(Arm __instance, ref float __result)
    {
        if (!(__instance is Bellows bellows)) return true;
        float current = Animations.Angle(bellows);
        if (Actions.Heating)
        {
            if (!logged)
            {
                logged = true;
                Plugin.Log.LogInfo($"Bellows angles: up={Animations.Up(bellows)} down={Animations.Down(bellows)} cw={Animations.Cw(bellows)}");
            }
            if (!Animations.BellowsDriven) Animations.BellowsPhase = 0f;
            Animations.BellowsDriven = true;
            float speed = Mathf.Clamp01(Actions.Slow ? Plugin.HeatSlow.Value : Plugin.HeatNormal.Value);
            float hz = 0.5f + 1.5f * speed;            // pumps per second
            float depth = 0.45f + 0.5f * speed;        // how far it closes
            Animations.BellowsPhase += Time.deltaTime * hz * 2f * Mathf.PI;
            float frac = (1f - Mathf.Cos(Animations.BellowsPhase)) * 0.5f * depth;
            float up = Animations.Signed(Animations.Up(bellows)), down = Animations.Signed(Animations.Down(bellows));
            __result = Animations.Step(current, Mathf.Lerp(up, down, frac), Animations.BellowsSpeed);
            return false;
        }
        if (Animations.BellowsDriven)
        {
            Animations.BellowsDriven = false;
            Animations.BellowsReleasedAt = Time.time;
        }
        else if (Animations.BellowsReleasedAt > 0f && bellows.IsInStaticPosition())
        {
            Animations.BellowsReleasedAt = -10f;
        }
        return true;
    }
}

/// <summary>While the mod moves the bellows, the movement itself must not heat (the mod already does).</summary>
[HarmonyPatch(typeof(BellowsCoals), "Heat_Update")]
internal static class BellowsNoVanillaHeatPatch
{
    private static readonly AccessTools.FieldRef<BellowsCoals, float> PreviousAngle =
        AccessTools.FieldRefAccess<BellowsCoals, float>("previousAngle");

    [HarmonyPriority(Priority.First)]
    private static void Prefix(BellowsCoals __instance)
    {
        if (Animations.BellowsBlocked) PreviousAngle(__instance) = __instance.top.rotation.eulerAngles.z;
    }
}

/// <summary>
/// Spoon and pestle are physics objects: the mod drives their rigidbody velocity towards an
/// animated target, so they collide and look like they are being used. Their own effects
/// (vanilla stirring from spoon speed, smashing from pestle hits) are blocked meanwhile.
/// </summary>
internal static class ToolAnimations
{
    private const float MaxDriveSpeed = 40f;
    private const float AfterRelease = 0.6f;

    // ---------- spoon ----------
    internal static bool SpoonDriven;
    private static float spoonReleasedAt = -10f;
    private static float spoonPhase, spoonCenterX;
    internal static bool SpoonBlocked => SpoonDriven || Time.time - spoonReleasedAt < AfterRelease;

    // ---------- pestle ----------
    internal static bool PestleDriven;
    private static float pestleReleasedAt = -10f;
    private static float pestlePhase;
    private static Vector2 pestleAnchor;
    internal static bool PestleBlocked => PestleDriven || Time.time - pestleReleasedAt < AfterRelease;

    private static bool loggedSpoon, loggedPestle;
    private static readonly AccessTools.FieldRef<MovableItem, Rigidbody2D> RbF =
        AccessTools.FieldRefAccess<MovableItem, Rigidbody2D>("thisRigidbody");
    private static Rigidbody2D Rb(MovableItem i) => RbF(i);

    public static void Update()
    {
        try { UpdateSpoon(); } catch (System.Exception e) { Plugin.Log.LogError(e); SpoonDriven = false; }
        try { UpdatePestle(); } catch (System.Exception e) { Plugin.Log.LogError(e); PestleDriven = false; }
    }

    private static void Drive(Rigidbody2D rb, Vector2 target, bool keepVerticalPhysics)
    {
        Vector2 v = (target - rb.position) / Mathf.Max(Time.fixedDeltaTime, 0.005f) * 0.5f;
        v = Vector2.ClampMagnitude(v, MaxDriveSpeed);
        if (keepVerticalPhysics) v.y = rb.velocity.y;
        rb.velocity = v;
        rb.angularVelocity = 0f;
    }

    private static void UpdateSpoon()
    {
        var spoon = Managers.Ingredient.spoon;
        if (spoon == null) return;
        bool stir = Actions.TryGetStir(out float v) && v > 0f &&
                    spoon.SpoonInCauldronPhysics && (SpoonDriven || !spoon.inHand) &&
                    !ReferenceEquals(Managers.Cursor.grabbedInteractiveItem, spoon);
        if (stir)
        {
            if (!SpoonDriven)
            {
                SpoonDriven = true;
                spoonCenterX = Managers.Ingredient.cauldron.transform.position.x;
                float d0 = Mathf.Max(spoon.GetSpoonXMovementDistance(), 0.01f);
                // start the swing where the spoon already is
                spoonPhase = Mathf.Asin(Mathf.Clamp((spoon.transform.position.x - spoonCenterX) / d0, -1f, 1f));
                if (!loggedSpoon) { loggedSpoon = true; Plugin.Log.LogInfo($"Spoon anim: xDist={d0:F2}"); }
            }
            spoon.inHand = true; // makes the spoon sprite follow its x position, like when dragged
            float speed = Mathf.Clamp01(v);
            float hz = 0.3f + 1.2f * speed;
            float amp = 0.35f + 0.6f * speed;
            spoonPhase += Time.deltaTime * hz * 2f * Mathf.PI;
            float d = Mathf.Max(spoon.GetSpoonXMovementDistance(), 0.01f);
            float x = spoonCenterX + Mathf.Sin(spoonPhase) * d * amp;
            Drive(Rb(spoon), new Vector2(x, Rb(spoon).position.y), keepVerticalPhysics: true);
        }
        else if (SpoonDriven)
        {
            SpoonDriven = false;
            spoonReleasedAt = Time.time;
            spoon.inHand = false;
            Rb(spoon).velocity = new Vector2(0f, Rb(spoon).velocity.y);
        }
    }

    private static void UpdatePestle()
    {
        var pestle = Managers.Ingredient.pestle;
        if (pestle == null) return;
        var stack = Managers.Ingredient.mortar != null ? Managers.Ingredient.mortar.ContainedStack : null;
        bool grind = Actions.Grinding && stack != null && pestle.PestleInMortar && !pestle.inHand &&
                     !ReferenceEquals(Managers.Cursor.grabbedInteractiveItem, pestle);
        if (grind)
        {
            var rb = Rb(pestle);
            float unit = Mathf.Max(pestle.bottomCollider.radius * Mathf.Abs(pestle.transform.lossyScale.x), 0.05f);
            if (!PestleDriven)
            {
                PestleDriven = true;
                pestleAnchor = rb.position;
                pestlePhase = 0f;
                if (!loggedPestle) { loggedPestle = true; Plugin.Log.LogInfo($"Pestle anim: unit={unit:F2} at {pestleAnchor}"); }
            }
            float speed = Mathf.Clamp01(Actions.Slow ? Plugin.GrindSlow.Value : Plugin.GrindNormal.Value);
            bool pieces = stack.itemsFromThisStack.OfType<PotionCraft.ObjectBased.Stack.StackItem.IngredientFromStack>()
                               .Any(p => p != null && !p.IsDestroyed);
            Vector2 target;
            if (pieces)
            {
                // pounding: lift and drop
                pestlePhase += Time.deltaTime * (0.8f + 2.2f * speed) * 2f * Mathf.PI;
                float lift = (1f - Mathf.Cos(pestlePhase)) * 0.5f * unit * (1.5f + 2f * speed);
                target = pestleAnchor + Vector2.up * lift;
            }
            else
            {
                // powder: rub side to side at the bottom
                pestlePhase += Time.deltaTime * (0.5f + 1.5f * speed) * 2f * Mathf.PI;
                target = new Vector2(pestleAnchor.x + Mathf.Sin(pestlePhase) * unit * (1f + 1.5f * speed), rb.position.y);
            }
            Drive(rb, target, keepVerticalPhysics: !pieces);
        }
        else if (PestleDriven)
        {
            PestleDriven = false;
            pestleReleasedAt = Time.time;
            Rb(pestle).velocity = Vector2.zero;
        }
    }
}

/// <summary>Pestle hits from the animation must not smash pieces on their own.</summary>
[HarmonyPatch(typeof(PotionCraft.ObjectBased.Stack.StackItem.IngredientFromStack), nameof(PotionCraft.ObjectBased.Stack.StackItem.IngredientFromStack.Smash))]
internal static class NoSmashWhileAnimatedPatch
{
    private static bool Prefix() => !ToolAnimations.PestleBlocked;
}
