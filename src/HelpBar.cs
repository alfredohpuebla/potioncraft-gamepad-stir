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

    private static string ContextHint()
    {
        var grabbed = Managers.Cursor.grabbedInteractiveItem;
        if (grabbed != null)
        {
            if (grabbed is Spoon || grabbed is Pestle || grabbed is Ladle || grabbed is Bellows)
                return Join($"{K("Stick izq.")} mover", $"{K("A")} soltar");
            return Join($"{K("Stick izq.")} mover", $"{K("A")} soltar", $"{K("B")} guardar");
        }

        var item = SlotSelector.CurrentlySelected != null ? SlotSelector.CurrentlySelected.ParentInteractiveItem : null;
        switch (item)
        {
            case InventoryObject inv when Game.InventoryItemOf(inv) is IngredientSO:
                return Join($"{K("Y")} al caldero", $"{K("X")} al mortero", $"{K("B")} junto al caldero",
                            $"{K("A")} coger", $"{K("L1+←/→")} pestañas");
            case InventoryObject _:
                return Join($"{K("B")} a la balanza", $"{K("A")} coger", $"{K("L1+←/→")} pestañas");
            case StackObj _:
                return Join($"{K("Y")} al caldero", $"{K("X")} al mortero", $"{K("A")} coger");
            case Spoon _:
            case Pestle _:
                return Join($"{K("A")} agarrar", $"{K("B")} devolver a su sitio");
            case null:
                return Join($"{K("Stick izq.")} elegir", $"{K("Cruceta")} habitación");
            default:
                return Join($"{K("A")} agarrar");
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
        string slow = Actions.Slow ? $"<b><color={ActiveCol}>L1 lento</color></b>" : $"{K("L1")} lento";
        return Join(Act("R2", "remover", true, stirring),
                    Act("↑", "agua", true, pouring),
                    Act("R1", "moler", mortarFull, Actions.Grinding),
                    Act("2×R1", "vaciar mortero", mortarFull, false),
                    Act("L2", "fuelle", true, Actions.Heating),
                    slow, $"{K("Stick der.")} mover mapa", $"{K("R3")} zoom", $"{K("L3")} centrar", $"{K("Select")} menú");
    }

    private readonly SettingsPanel look;
    public HelpBar(SettingsPanel look) => this.look = look;

    // ---------- shop (meeting room) ----------
    private static string MeetingHint()
    {
        var grabbed = Managers.Cursor.grabbedInteractiveItem;
        if (grabbed != null)
            return Join($"{K("Stick izq.")} mover", $"{K("A")} soltar", $"{K("B")} guardar");

        var item = SlotSelector.CurrentlySelected != null ? SlotSelector.CurrentlySelected.ParentInteractiveItem : null;
        if (item != null && item.GetType().Namespace == "PotionCraft.ObjectBased.Haggle")
        {
            if (Managers.Trade.haggle.HaggleState == PotionCraft.ObjectBased.Haggle.HaggleState.HaggleStarted)
                return Join($"{K("A")} regatear cuando el puntero pase por una franja", $"{K("Stick izq.")} elegir");
            return Join($"{K("L1/R1")} dificultad del regateo", $"{K("A")} pulsar", $"{K("Stick izq.")} elegir");
        }
        bool trading = Managers.Dialogue.State == PotionCraft.ObjectBased.UIElements.Dialogue.DialogueState.Trading;
        switch (item)
        {
            case InventoryObject inv:
            {
                bool traders = Game.InventoryOwnerOf(inv) == PotionCraft.InventorySystem.Inventory.Owner.Trader;
                if (trading && traders)
                    return Join($"{K("A")} coger (llévalo a tu inventario: comprar)", $"{K("L1+←/→")} pestañas");
                if (trading)
                    return Join($"{K("A")} coger (llévalo al comerciante: vender)", $"{K("L1+←/→")} pestañas");
                if (Game.InventoryItemOf(inv) is IngredientSO)
                    return Join($"{K("A")} coger", $"{K("L1+←/→")} pestañas");
                return Join($"{K("B")} a la balanza", $"{K("A")} coger", $"{K("L1+←/→")} pestañas");
            }
            case PotionCraft.ObjectBased.UIElements.Dialogue.DialogueButton _:
                return Join($"{K("A")} responder", $"{K("Stick izq.")} otra respuesta");
            case null:
                return Join($"{K("Stick izq.")} elegir", $"{K("Cruceta")} habitación");
            default:
                return Join($"{K("A")} pulsar", $"{K("Stick izq.")} elegir");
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
                return Join($"{K("Stick izq.")} llevarla sobre las plantas", $"{K("A")} soltar", $"{K("B")} guardar");
            if (grabbed is PotionCraft.ObjectBased.Potion.PotionItem)
                return Join($"{K("A")} soltar sobre una planta: aplicar la poción", $"{K("B")} guardar");
            if (build && grabbed is PotionCraft.ObjectBased.BuildableItemFromInventory)
                return Join($"{K("Stick izq.")} mover", $"{K("A")} colocar", $"{K("L1/R1")} variante", $"{K("B")} guardar");
            return Join($"{K("Stick izq.")} mover", $"{K("A")} soltar", $"{K("B")} guardar");
        }

        var item = SlotSelector.CurrentlySelected != null ? SlotSelector.CurrentlySelected.ParentInteractiveItem : null;
        switch (item)
        {
            case PotionCraft.ObjectBased.BuildableItemFromInventory b when !build &&
                b.GetComponent<PotionCraft.ObjectBased.Garden.GrowingSpotController>() != null:
                return Join($"{K("A")} recoger (si está lista)", $"{K("Stick izq.")} elegir", $"{K("Cruceta")} habitación");
            case PotionCraft.ObjectBased.BuildableItemFromInventory _ when build:
                return Join($"{K("A")} coger para mover", $"{K("B")} guardar", $"{K("Stick izq.")} elegir");
            case PotionCraft.ObjectBased.WateringPot.WateringPotItem _:
                return Join($"{K("A")} coger la regadera", $"{K("B")} guardar");
            case InventoryObject _:
                return Join($"{K("A")} coger", $"{K("L1+←/→")} pestañas");
            case null:
                return Join($"{K("Stick izq.")} elegir", $"{K("Cruceta")} habitación");
            default:
                return Join($"{K("A")} usar", $"{K("B")} guardar", $"{K("Stick izq.")} elegir");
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
            mod = lab ? ModHint() : Join($"{K("Cruceta")} habitación", $"{K("Select")} menú");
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
