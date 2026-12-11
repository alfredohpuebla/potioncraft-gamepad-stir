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
    private Texture2D bg;
    private int styleForHeight;

    private static string K(string key) => $"<b><color=#ffd27a>{key}</color></b>";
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

    private static string ModHint()
    {
        string slow = Actions.Slow ? " <color=#9fe3a6>(lento)</color>" : "";
        return Join($"{K("R2")} remover", $"{K("L2")} agua", $"{K("R1")} moler", $"{K("2×R1")} vaciar mortero",
                    $"{K("↑")} fuelle", $"{K("L1")} lento{slow}", $"{K("R3")} zoom", $"{K("L3")} centrar", $"{K("Select")} menú");
    }

    public void OnGUI()
    {
        if (!Plugin.ShowHelpBar.Value || Event.current.type != EventType.Repaint || !Game.LabActive()) return;

        int h = Screen.height;
        if (style == null || styleForHeight != h)
        {
            styleForHeight = h;
            bg = new Texture2D(1, 1);
            bg.SetPixel(0, 0, new Color(0.08f, 0.06f, 0.1f, 0.72f));
            bg.Apply();
            style = new GUIStyle(GUI.skin.label)
            {
                richText = true,
                fontSize = Mathf.Max(12, Mathf.RoundToInt(h * 0.017f)),
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
            };
            style.normal.textColor = new Color(0.95f, 0.93f, 0.9f);
        }

        string ctx = ContextHint();
        string mod = ModHint();
        float pad = h * 0.006f;
        float lineH = style.fontSize * 1.6f;
        float wCtx = style.CalcSize(new GUIContent(ctx)).x;
        float wMod = style.CalcSize(new GUIContent(mod)).x;
        bool oneLine = wCtx + wMod + h * 0.06f < Screen.width;
        string text = oneLine ? ctx + "      <color=#7d6f8f>|</color>      " + mod : ctx + "\n" + mod;
        float barH = (oneLine ? lineH : lineH * 2f) + pad * 2f;
        var rect = new Rect(0, h - barH, Screen.width, barH);
        GUI.DrawTexture(rect, bg);
        GUI.Label(rect, text, style);
    }
}
