using PotionCraft.Assemblies.GamepadNavigation;
using PotionCraft.ManagersSystem;
using PotionCraft.ObjectBased.Bellows;
using PotionCraft.ObjectBased.InteractiveItem.InventoryObject;
using PotionCraft.ObjectBased.Ladle;
using PotionCraft.ObjectBased.Pestle;
using PotionCraft.ObjectBased.Spoon;
using UnityEngine;
using IngredientSO = PotionCraft.ScriptableObjects.Ingredient.Ingredient;
using StackObj = PotionCraft.ObjectBased.Stack.Stack;

namespace PotionCraftGamepadStir;

/// <summary>One line at the bottom of the lab: what the buttons do right now.</summary>
internal class HelpBar
{
    private GUIStyle style;
    private int styleForHeight;

    private static string Join(params string[] parts) => string.Join("   ", parts);

    private static string Sort => $"{K(L.T("L1+Stick der.", "L1+R stick"))} {L.T("ordenar por dirección", "sort by direction")}";

    private static string ContextHint()
    {
        var grabbed = Managers.Cursor.grabbedInteractiveItem;
        if (grabbed != null)
        {
            if (grabbed is Spoon || grabbed is Pestle || grabbed is Ladle || grabbed is Bellows)
                return Join($"{K(L.T("Stick izq.", "L stick"))} {L.T("mover", "move")}", $"{K("A")} {L.T("soltar", "drop")}");
            return Join($"{K(L.T("Stick izq.", "L stick"))} {L.T("mover", "move")}", $"{K("A")} {L.T("soltar", "drop")}", $"{K("B")} {L.T("guardar", "put away")}");
        }

        var item = SlotSelector.CurrentlySelected != null ? SlotSelector.CurrentlySelected.ParentInteractiveItem : null;
        switch (item)
        {
            case InventoryObject inv when Game.InventoryItemOf(inv) is IngredientSO:
                return Join($"{K("Y")} {L.T("al caldero", "to cauldron")}", $"{K("X")} {L.T("al mortero", "to mortar")}", $"{K("B")} {L.T("junto al caldero", "next to cauldron")}",
                            $"{K("A")} {L.T("coger", "pick up")}", $"{K("L1+←/→")} {L.T("pestañas", "tabs")}", Sort);
            case InventoryObject _:
                return Join($"{K("B")} {L.T("a la balanza", "to the scales")}", $"{K("A")} {L.T("coger", "pick up")}", $"{K("L1+←/→")} {L.T("pestañas", "tabs")}");
            case StackObj _:
                return Join($"{K("Y")} {L.T("al caldero", "to cauldron")}", $"{K("X")} {L.T("al mortero", "to mortar")}", $"{K("A")} {L.T("coger", "pick up")}");
            case Spoon _:
            case Pestle _:
                return Join($"{K("A")} {L.T("agarrar", "grab")}", $"{K("B")} {L.T("devolver a su sitio", "put back")}");
            case null:
                return Join($"{K(L.T("Stick izq.", "L stick"))} {L.T("elegir", "select")}", $"{K(L.T("Cruceta", "D-pad"))} {L.T("habitación", "room")}");
            default:
                return Join($"{K("A")} {L.T("agarrar", "grab")}");
        }
    }

    // ---- look: same parchment, leaf strip and font as the settings panel ----
    private const string KeyCol = "#7a2e10";
    private const string DimCol = "#a08d73";
    private const string ActiveCol = "#2f6b1f";
    private static string K(string key) => $"<b><color={KeyCol}>{key}</color></b>";

    /// <summary>A mod action: highlighted while in use, faded when it can do nothing right now.</summary>
    private static string Act(string key, string what, bool available, bool active)
    {
        if (active) return $"<b><color={ActiveCol}>{key} {what}</color></b>";
        if (!available) return $"<color={DimCol}><b>{key}</b> {what}</color>";
        return $"{K(key)} {what}";
    }

    private static string ModHint()
    {
        var stack = Managers.Ingredient.mortar != null ? Managers.Ingredient.mortar.ContainedStack : null;
        bool mortarFull = stack != null;
        bool stirring = Actions.TryGetStir(out _), pouring = Actions.TryGetPour(out _);
        string slow = Actions.Slow ? $"<b><color={ActiveCol}>L1 lento</color></b>" : $"{K("L1")} {L.T("lento", "slow")}";
        return Join(Act("R2", L.T("remover", "stir"), true, stirring),
                    Act("↑", L.T("agua", "water"), true, pouring),
                    Act("R1", L.T("moler", "grind"), mortarFull, Actions.Grinding),
                    Act("2×R1", L.T("vaciar mortero", "empty mortar"), mortarFull, false),
                    Act("L2", L.T("fuelle", "bellows"), true, Actions.Heating),
                    slow, $"{K(L.T("Stick der.", "R stick"))} {L.T("mover mapa", "move map")}", $"{K("R3")} {L.T("zoom", "zoom")}", $"{K("L3")} {L.T("centrar", "centre")}", $"{K("Select")} {L.T("menú", "menu")}");
    }

    private readonly SettingsPanel look;
    public HelpBar(SettingsPanel look) => this.look = look;

    // ---------- shop (meeting room) ----------
    private static string MeetingHint()
    {
        var grabbed = Managers.Cursor.grabbedInteractiveItem;
        if (grabbed != null)
            return Join($"{K(L.T("Stick izq.", "L stick"))} {L.T("mover", "move")}", $"{K("A")} {L.T("soltar", "drop")}", $"{K("B")} {L.T("guardar", "put away")}");

        var item = SlotSelector.CurrentlySelected != null ? SlotSelector.CurrentlySelected.ParentInteractiveItem : null;
        if (item != null && item.GetType().Namespace == "PotionCraft.ObjectBased.Haggle")
        {
            if (Managers.Trade.haggle.HaggleState == PotionCraft.ObjectBased.Haggle.HaggleState.HaggleStarted)
                return Join($"{K("A")} {L.T("regatear cuando el puntero pase por una franja", "haggle when the pointer crosses a band")}", $"{K(L.T("Stick izq.", "L stick"))} {L.T("elegir", "select")}");
            return Join($"{K("L1/R1")} {L.T("dificultad del regateo", "haggle difficulty")}", $"{K("A")} {L.T("pulsar", "press")}", $"{K(L.T("Stick izq.", "L stick"))} {L.T("elegir", "select")}");
        }
        bool trading = Managers.Dialogue.State == PotionCraft.ObjectBased.UIElements.Dialogue.DialogueState.Trading;
        switch (item)
        {
            case InventoryObject inv:
            {
                bool traders = Game.InventoryOwnerOf(inv) == PotionCraft.InventorySystem.Inventory.Owner.Trader;
                if (trading && traders)
                    return Join($"{K("A")} {L.T("coger (llévalo a tu inventario: comprar)", "pick up (drop in your inventory: buy)")}", $"{K("L1/R1")} {L.T("pestañas", "tabs")}", Sort);
                if (trading)
                    return Join($"{K("A")} {L.T("coger (llévalo al comerciante: vender)", "pick up (drop on the merchant: sell)")}", $"{K("L1/R1")} {L.T("pestañas", "tabs")}", Sort);
                if (Game.InventoryItemOf(inv) is IngredientSO)
                    return Join($"{K("A")} {L.T("coger", "pick up")}", $"{K("L1/R1")} {L.T("pestañas", "tabs")}", Sort);
                return Join($"{K("B")} {L.T("a la balanza", "to the scales")}", $"{K("A")} {L.T("coger", "pick up")}", $"{K("L1/R1")} {L.T("pestañas", "tabs")}", Sort);
            }
            case PotionCraft.ObjectBased.UIElements.Dialogue.DialogueButton _:
                return Join($"{K("A")} {L.T("responder", "answer")}", $"{K(L.T("Stick izq.", "L stick"))} {L.T("otra respuesta", "other answer")}");
            case null:
                return Join($"{K(L.T("Stick izq.", "L stick"))} {L.T("elegir", "select")}", $"{K(L.T("Cruceta", "D-pad"))} {L.T("habitación", "room")}");
            default:
                return Join($"{K("A")} {L.T("pulsar", "press")}", $"{K(L.T("Stick izq.", "L stick"))} {L.T("elegir", "select")}");
        }
    }

    // ---------- garden ----------
    private static string GardenHint()
    {
        bool build = Managers.BuildMode.IsBuildModeEnabled;
        var grabbed = Managers.Cursor.grabbedInteractiveItem;
        if (grabbed != null)
        {
            if (grabbed is PotionCraft.ObjectBased.WateringPot.WateringPotItem)
                return Join($"{K(L.T("Stick izq.", "L stick"))} {L.T("llevarla sobre las plantas", "carry it over the plants")}", $"{K("A")} {L.T("soltar", "drop")}", $"{K("B")} {L.T("guardar", "put away")}");
            if (grabbed is PotionCraft.ObjectBased.Potion.PotionItem)
                return Join($"{K("A")} {L.T("soltar sobre una planta: aplicar la poción", "drop on a plant: apply the potion")}", $"{K("B")} {L.T("guardar", "put away")}");
            if (build && grabbed is PotionCraft.ObjectBased.BuildableItemFromInventory)
                return Join($"{K(L.T("Stick izq.", "L stick"))} {L.T("mover", "move")}", $"{K("A")} {L.T("colocar", "place")}", $"{K("L1/R1")} {L.T("variante", "variant")}", $"{K("B")} {L.T("guardar", "put away")}");
            return Join($"{K(L.T("Stick izq.", "L stick"))} {L.T("mover", "move")}", $"{K("A")} {L.T("soltar", "drop")}", $"{K("B")} {L.T("guardar", "put away")}");
        }

        var item = SlotSelector.CurrentlySelected != null ? SlotSelector.CurrentlySelected.ParentInteractiveItem : null;
        switch (item)
        {
            case PotionCraft.ObjectBased.BuildableItemFromInventory b when !build &&
                b.GetComponent<PotionCraft.ObjectBased.Garden.GrowingSpotController>() != null:
                return Join($"{K("A")} {L.T("recoger (si está lista)", "harvest (if ready)")}", $"{K(L.T("Stick izq.", "L stick"))} {L.T("elegir", "select")}", $"{K(L.T("Cruceta", "D-pad"))} {L.T("habitación", "room")}");
            case PotionCraft.ObjectBased.BuildableItemFromInventory _ when build:
                return Join($"{K("A")} {L.T("coger para mover", "pick up to move")}", $"{K("B")} {L.T("guardar", "put away")}", $"{K(L.T("Stick izq.", "L stick"))} {L.T("elegir", "select")}");
            case PotionCraft.ObjectBased.WateringPot.WateringPotItem _:
                return Join($"{K("A")} {L.T("coger la regadera", "pick up the watering can")}", $"{K("B")} {L.T("guardar", "put away")}");
            case InventoryObject _:
                return Join($"{K("A")} {L.T("coger", "pick up")}", $"{K("L1/R1")} {L.T("pestañas", "tabs")}", Sort);
            case null:
                return Join($"{K(L.T("Stick izq.", "L stick"))} {L.T("elegir", "select")}", $"{K(L.T("Cruceta", "D-pad"))} {L.T("habitación", "room")}");
            default:
                return Join($"{K("A")} {L.T("usar", "use")}", $"{K("B")} {L.T("guardar", "put away")}", $"{K(L.T("Stick izq.", "L stick"))} {L.T("elegir", "select")}");
        }
    }

    public void OnGUI()
    {
        if (!Plugin.ShowHelpBar.Value || Event.current.type != EventType.Repaint) return;
        bool lab = Game.LabActive();
        bool meeting = !lab && Game.RoomActive(PotionCraft.ObjectBased.RoomIndex.Meeting);
        bool garden = !lab && !meeting && Game.RoomActive(PotionCraft.ObjectBased.RoomIndex.Garden);
        if (!lab && !meeting && !garden) return;

        int h = Screen.height;
        if (style == null || styleForHeight != h)
        {
            look.EnsureStyles();
            styleForHeight = h;
            style = new GUIStyle(GUI.skin.label)
            {
                richText = true,
                fontSize = Mathf.Max(12, Mathf.RoundToInt(h * 0.018f)),
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
            };
            if (look.gameFont != null) style.font = look.gameFont;
            style.normal.textColor = new Color(0.23f, 0.14f, 0.08f);
        }

        string ctx, mod;
        try
        {
            ctx = lab ? ContextHint() : meeting ? MeetingHint() : GardenHint();
            mod = lab ? ModHint() : Join($"{K(L.T("Cruceta", "D-pad"))} {L.T("habitación", "room")}", $"{K("Select")} {L.T("menú", "menu")}");
        }
        catch (System.Exception e) { Plugin.Log.LogError(e); return; }
        float pad = h * 0.005f;
        float lineH = style.fontSize * 1.55f;
        float wCtx = style.CalcSize(new GUIContent(ctx)).x;
        float wMod = style.CalcSize(new GUIContent(mod)).x;
        bool oneLine = wCtx + wMod + h * 0.08f < Screen.width;
        string sep = $"      <color={DimCol}>•</color>      ";
        string text = oneLine ? ctx + sep + mod : ctx + "\n" + mod;
        float barH = (oneLine ? lineH : lineH * 2f) + pad * 2f;
        float edge = Mathf.Max(6f, h * 0.012f);
        var rect = new Rect(0, h - barH, Screen.width, barH);

        look.DrawPaper(rect, h / 1440f);
        // leaf strip along the top edge, like the frame of the pause screen
        if (look.borderH != null)
        {
            float rep = Screen.width / (look.borderH.width * edge / look.borderH.height);
            GUI.DrawTextureWithTexCoords(new Rect(0, rect.y - edge, Screen.width, edge), look.borderH, new Rect(0, 0, rep, 1));
        }
        GUI.Label(rect, text, style);
    }
}
