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
/// animated target and holds their rotation itself (upright, like when dragged), so they
/// collide and look used without tumbling. Their own effects (vanilla stirring from spoon
/// speed, smashing from pestle hits) are blocked meanwhile.
/// </summary>
internal static class ToolAnimations
{
    private const float MaxDriveSpeed = 40f;
    private const float AfterRelease = 0.6f;
    private const float RotateDegPerSecond = 360f;

    // ---------- spoon ----------
    internal static bool SpoonDriven;
    private static float spoonReleasedAt = -10f;
    private static float spoonPhase, spoonCenterX;
    internal static bool SpoonBlocked => SpoonDriven || Time.time - spoonReleasedAt < AfterRelease;

    // ---------- pestle ----------
    internal static bool PestleDriven;
    private static float pestleReleasedAt = -10f;
    private static float pestlePhase, pestleCenterX, pestleFloorY, pestleModeSince;
    private static bool pestlePounding;
    private const float PestleMaxSpeed = 12f;
    internal static bool PestleBlocked => PestleDriven || Time.time - pestleReleasedAt < AfterRelease;

    /// <summary>Rotation the mod wants for a driven rigidbody (null = not driven).</summary>
    internal static float? TargetRotationFor(Rigidbody2D rb)
    {
        if (SpoonDriven && Managers.Ingredient.spoon != null && rb == Rb(Managers.Ingredient.spoon))
        {
            // same formula as the game's SpoonRotationController while dragging
            var spoon = Managers.Ingredient.spoon;
            float f = rb.position.x - Managers.Ingredient.cauldron.transform.position.x;
            float k = Mathf.Clamp01(Mathf.Abs(f) / spoon.settings.maxSpoonXMovementDistance);
            return Mathf.Sign(f) * k * spoon.settings.maxSpoonAngle;
        }
        if (PestleDriven && Managers.Ingredient.pestle != null && rb == Rb(Managers.Ingredient.pestle))
            return 0f; // upright
        return null;
    }

    private static bool loggedSpoon, loggedPestle;
    private static readonly AccessTools.FieldRef<MovableItem, Rigidbody2D> RbF =
        AccessTools.FieldRefAccess<MovableItem, Rigidbody2D>("thisRigidbody");
    internal static Rigidbody2D Rb(MovableItem i) => RbF(i);

    public static void Update()
    {
        try { UpdateSpoon(); } catch (System.Exception e) { Plugin.Log.LogError(e); SpoonDriven = false; }
        try { UpdatePestle(); } catch (System.Exception e) { Plugin.Log.LogError(e); PestleDriven = false; }
    }

    private static float DriveAxis(float from, float to) =>
        Mathf.Clamp((to - from) / Mathf.Max(Time.fixedDeltaTime, 0.005f) * 0.5f, -MaxDriveSpeed, MaxDriveSpeed);

    private static void UpdateSpoon()
    {
        var spoon = Managers.Ingredient.spoon;
        if (spoon == null) return;
        bool stir = Actions.TryGetStir(out float v) && v > 0f &&
                    spoon.SpoonInCauldronPhysics && (SpoonDriven || !spoon.inHand) &&
                    !ReferenceEquals(Managers.Cursor.grabbedInteractiveItem, spoon);
        var rb = Rb(spoon);
        if (stir)
        {
            if (!SpoonDriven)
            {
                SpoonDriven = true;
                spoonCenterX = Managers.Ingredient.cauldron.transform.position.x;
                float d0 = Mathf.Max(spoon.settings.maxSpoonXMovementDistance, 0.01f);
                spoonPhase = Mathf.Asin(Mathf.Clamp((rb.position.x - spoonCenterX) / d0, -1f, 1f));
                if (!loggedSpoon) { loggedSpoon = true; Plugin.Log.LogInfo($"Spoon anim: xDist={d0:F2} rot={rb.rotation:F1}"); }
            }
            spoon.inHand = true; // the spoon sprite follows its x position, like when dragged
            float speed = Mathf.Clamp01(v);
            spoonPhase += Time.deltaTime * (0.3f + 1.2f * speed) * 2f * Mathf.PI;
            float d = Mathf.Max(spoon.GetSpoonXMovementDistance(), 0.01f);
            float x = spoonCenterX + Mathf.Sin(spoonPhase) * d * (0.35f + 0.55f * speed);
            rb.velocity = new Vector2(DriveAxis(rb.position.x, x), rb.velocity.y);
            rb.angularVelocity = 0f;
        }
        else if (SpoonDriven)
        {
            SpoonDriven = false;
            spoonReleasedAt = Time.time;
            spoon.inHand = false;
            rb.velocity = new Vector2(0f, rb.velocity.y);
            rb.angularVelocity = 0f;
        }
    }

    private static void UpdatePestle()
    {
        var pestle = Managers.Ingredient.pestle;
        if (pestle == null) return;
        var mortar = Managers.Ingredient.mortar;
        var stack = mortar != null ? mortar.ContainedStack : null;
        bool grind = Actions.Grinding && stack != null && pestle.PestleInMortar && !pestle.inHand &&
                     !ReferenceEquals(Managers.Cursor.grabbedInteractiveItem, pestle);
        var rb = Rb(pestle);
        if (grind)
        {
            float unit = Mathf.Max(pestle.bottomCollider.radius * Mathf.Abs(pestle.transform.lossyScale.x), 0.05f);
            if (!PestleDriven)
            {
                PestleDriven = true;
                pestleCenterX = mortar.transform.position.x; // centre of the mortar, not wherever it leaned
                pestleFloorY = rb.position.y;
                pestlePhase = 0f;
                pestlePounding = true;
                pestleModeSince = Time.time;
                if (!loggedPestle)
                {
                    loggedPestle = true;
                    Plugin.Log.LogInfo($"Pestle anim: unit={unit:F2} pos={rb.position} mortar={mortar.transform.position} rot={rb.rotation:F1}");
                }
            }
            float speed = Mathf.Clamp01(Actions.Slow ? Plugin.GrindSlow.Value : Plugin.GrindNormal.Value);
            bool pieces = stack.itemsFromThisStack.OfType<PotionCraft.ObjectBased.Stack.StackItem.IngredientFromStack>()
                               .Any(p => p != null && !p.IsDestroyed);
            if (pieces != pestlePounding)
            {
                // pounding <-> rubbing: restart the cycle at the centre and ease the new motion in
                pestlePounding = pieces;
                pestlePhase = 0f;
                pestleModeSince = Time.time;
            }
            float ease = Mathf.SmoothStep(0f, 1f, (Time.time - pestleModeSince) / 0.6f);
            float vx, vy;
            if (pieces)
            {
                // pounding: lift during the first half of the cycle, then let gravity drop it
                pestlePhase += Time.deltaTime * (0.8f + 1.8f * speed);
                float t = pestlePhase - Mathf.Floor(pestlePhase);
                vx = DriveAxis(rb.position.x, pestleCenterX);
                if (t < 0.5f)
                {
                    float lift = unit * (1.5f + 2f * speed);
                    vy = DriveAxis(rb.position.y, pestleFloorY + lift * Mathf.Sin(t * Mathf.PI));
                }
                else vy = Mathf.Min(rb.velocity.y, 0f);
                if (rb.position.y < pestleFloorY) pestleFloorY = rb.position.y; // learn the real bottom
            }
            else
            {
                // powder: rub side to side around the centre, staying on the bottom
                pestlePhase += Time.deltaTime * (0.5f + 1.5f * speed) * 2f * Mathf.PI;
                vx = DriveAxis(rb.position.x, pestleCenterX + Mathf.Sin(pestlePhase) * unit * (1f + 1.2f * speed) * ease);
                vy = rb.velocity.y;
            }
            rb.velocity = Vector2.ClampMagnitude(new Vector2(vx, vy), PestleMaxSpeed);
            rb.angularVelocity = 0f;
        }
        else if (PestleDriven)
        {
            PestleDriven = false;
            pestleReleasedAt = Time.time;
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
    }
}

/// <summary>While the mod drives the spoon/pestle, it also owns their rotation (kept upright).</summary>
[HarmonyPatch(typeof(RotationController), "FixedUpdate")]
internal static class HoldRotationPatch
{
    private static bool Prefix(RotationController __instance)
    {
        var rb = __instance.rigidbodyToRotate;
        if (rb == null) return true;
        float? target = ToolAnimations.TargetRotationFor(rb);
        if (!target.HasValue) return true;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.angularVelocity = 0f;
        rb.MoveRotation(Mathf.MoveTowardsAngle(rb.rotation, target.Value, 360f * Time.fixedDeltaTime));
        return false;
    }
}

/// <summary>Pestle hits from the animation must not smash pieces on their own.</summary>
[HarmonyPatch(typeof(PotionCraft.ObjectBased.Stack.StackItem.IngredientFromStack), nameof(PotionCraft.ObjectBased.Stack.StackItem.IngredientFromStack.Smash))]
internal static class NoSmashWhileAnimatedPatch
{
    private static bool Prefix() => !ToolAnimations.PestleBlocked;
}
