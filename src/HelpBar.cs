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
                    Act("L2", "agua", true, pouring),
                    Act("R1", "moler", mortarFull, Actions.Grinding),
                    Act("2×R1", "vaciar mortero", mortarFull, false),
                    Act("↑", "fuelle", true, Actions.Heating),
                    slow, $"{K("Stick der.")} mover mapa", $"{K("R3")} zoom", $"{K("L3")} centrar", $"{K("Select")} menú");
    }

    private readonly SettingsPanel look;
    public HelpBar(SettingsPanel look) => this.look = look;

    public void OnGUI()
    {
        if (!Plugin.ShowHelpBar.Value || Event.current.type != EventType.Repaint || !Game.LabActive()) return;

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

        string ctx = ContextHint();
        string mod = ModHint();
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
