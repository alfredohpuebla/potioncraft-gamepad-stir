using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using PotionCraft.InputSystem;
using PotionCraft.ManagersSystem;
using PotionCraft.ManagersSystem.Menu;
using UnityEngine;

namespace PotionCraftGamepadStir;

/// <summary>
/// Mod settings, opened with Select from the game's pause menu. While open, the game gets no gamepad input.
/// Navigate with d-pad / left stick, change values with left/right, A toggles, B / Select / Start close.
/// </summary>
internal class SettingsPanel
{
    private class Row
    {
        public string Label;
        public Func<string> Value;
        public Action<int> Change;   // -1 / +1 (with acceleration applied by caller)
        public Func<float> Fraction; // for the bar; null = toggle
        public Action<float> SetFraction;
    }

    private readonly List<Row> rows = new();
    private bool open;
    private int sel;
    private bool savedGamepadEnabled = true;
    private bool restorePending;
    private float repeatAt;
    private int repeatDir;
    private float heldSince;

    private GUIStyle title, label, value, hint;
    private Texture2D paperTex, inkTex, selTex;
    private Font gameFont;
    private Sprite sprPaper, sprLine, sprKnob, sprCheckOn, sprCheckOff, sprFrame, sprDivider;

    public SettingsPanel()
    {
        AddSlider("Remover", Plugin.StirNormal, 0.01f);
        AddSlider("Remover lento (L1)", Plugin.StirSlow, 0.005f);
        AddSlider("Agua", Plugin.PourNormal, 0.01f);
        AddSlider("Agua lenta (L1)", Plugin.PourSlow, 0.005f);
        AddSlider("Moler", Plugin.GrindNormal, 0.01f);
        AddSlider("Moler lento (L1)", Plugin.GrindSlow, 0.005f);
        AddSlider("Fuelle (↑ mantenido)", Plugin.HeatNormal, 0.01f);
        AddSlider("Fuelle lento (L1)", Plugin.HeatSlow, 0.005f);
        AddToggle("Ver el camino del mortero con R1", () => Plugin.ShowMortarPath.Value,
                  v => Plugin.ShowMortarPath.Value = v);
        AddToggle("Remover depende del calor", () => !Plugin.StirIgnoresHeat.Value,
                  v => Plugin.StirIgnoresHeat.Value = !v);
        AddToggle("Barra de ayuda", () => Plugin.ShowHelpBar.Value, v => Plugin.ShowHelpBar.Value = v);
        AddToggle("R2 sin cursor libre en el laboratorio", () => Plugin.BlockFreeCursorInLab.Value,
                  v => Plugin.BlockFreeCursorInLab.Value = v);
        rows.Add(new Row
        {
            Label = "Niveles de zoom (R3)",
            Value = () => Plugin.ZoomLevels.Value.ToString(),
            Change = d => Plugin.ZoomLevels.Value = Mathf.Clamp(Plugin.ZoomLevels.Value + Math.Sign(d), 2, 8),
            Fraction = () => (Plugin.ZoomLevels.Value - 2) / 6f,
            SetFraction = f => Plugin.ZoomLevels.Value = Mathf.Clamp(Mathf.RoundToInt(2 + f * 6), 2, 8),
        });
    }

    private void AddSlider(string name, ConfigEntry<float> e, float step)
    {
        rows.Add(new Row
        {
            Label = name,
            Value = () => e.Value < 0.1f ? e.Value.ToString("0.000") : e.Value.ToString("0.00"),
            Change = d => e.Value = Mathf.Clamp01((float)Math.Round(e.Value + d * step, 3)),
            Fraction = () => e.Value,
            SetFraction = f => e.Value = Mathf.Clamp01((float)Math.Round(f, 3)),
        });
    }

    private void AddToggle(string name, Func<bool> get, Action<bool> set)
    {
        rows.Add(new Row { Label = name, Value = () => get() ? "Sí" : "No", Change = _ => set(!get()) });
    }

    private static bool PauseMenuOpen =>
        Game.Loaded && Managers.Menu.CurrentMenu == MenuManager.MenuScreen.Pause;

    public void Update()
    {
        // Give the gamepad back to the game only once the closing button is released,
        // otherwise that same press would also close the pause menu.
        if (restorePending && !Pad.A && !Pad.B && !Pad.Start && !Pad.Select)
        {
            restorePending = false;
            GamepadButtonBase.gamepadInputEnabled = savedGamepadEnabled;
        }
        if (!open)
        {
            if (PauseMenuOpen && Pad.SelectDown) Open();
            return;
        }
        if (!PauseMenuOpen || Pad.BDown || Pad.SelectDown || Pad.StartDown) { Close(); return; }

        if (Pad.ADown && rows[sel].Fraction == null) rows[sel].Change(1);

        int vdir = Pad.Up ? -1 : Pad.Down ? 1 : 0;
        int hdir = Pad.Left ? -1 : Pad.Right ? 1 : 0;
        int dir = vdir != 0 ? vdir * 10 : hdir; // encode: vertical = ±10
        float now = Time.unscaledTime;
        if (dir == 0) { repeatDir = 0; return; }
        bool fire = false, first = false;
        if (dir != repeatDir) { repeatDir = dir; heldSince = now; repeatAt = now + 0.35f; fire = first = true; }
        else if (now >= repeatAt) { repeatAt = now + 0.06f; fire = true; }
        if (!fire) return;

        if (vdir != 0) sel = (sel + vdir + rows.Count) % rows.Count;
        else if (rows[sel].Fraction != null)
        {
            int mult = now - heldSince > 1.5f ? 5 : 1; // hold longer = faster
            rows[sel].Change(hdir * mult);
        }
        else if (first) rows[sel].Change(hdir); // toggles: only on the first press
    }

    private void Open()
    {
        open = true;
        if (!restorePending) savedGamepadEnabled = GamepadButtonBase.gamepadInputEnabled;
        restorePending = false;
        GamepadButtonBase.gamepadInputEnabled = false;
        repeatDir = 0;
    }

    private void Close()
    {
        open = false;
        restorePending = true;
        Plugin.Cfg.Save();
    }

    private static Texture2D Tex(Color c)
    {
        var t = new Texture2D(1, 1);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    // Game look: parchment, brown ink, the game's serif font and a few of its UI sprites.
    private static readonly Color Ink = new(0.23f, 0.14f, 0.08f);
    private static readonly Color InkSoft = new(0.42f, 0.27f, 0.15f);
    private static readonly Color ValueInk = new(0.5f, 0.2f, 0.08f);

    private static Sprite FindSprite(Sprite[] all, string name) => all.FirstOrDefault(s => s != null && s.name == name);

    /// <summary>Draws a sprite from its atlas (works with tight packing: uses the sprite's UV bounds).</summary>
    private static void DrawSprite(Rect r, Sprite s, Color? tint = null)
    {
        if (s == null || s.texture == null) return;
        var uv = s.uv;
        float x0 = uv.Min(u => u.x), x1 = uv.Max(u => u.x), y0 = uv.Min(u => u.y), y1 = uv.Max(u => u.y);
        var old = GUI.color;
        if (tint.HasValue) GUI.color = tint.Value;
        GUI.DrawTextureWithTexCoords(r, s.texture, new Rect(x0, y0, x1 - x0, y1 - y0));
        GUI.color = old;
    }

    private void EnsureStyles()
    {
        if (title != null) return;
        paperTex = Tex(new Color(0.89f, 0.78f, 0.58f, 0.98f));
        inkTex = Tex(Ink);
        selTex = Tex(new Color(0.55f, 0.36f, 0.18f, 0.16f));

        try
        {
            var sprites = Resources.FindObjectsOfTypeAll<Sprite>();
            sprPaper = FindSprite(sprites, "RecipeBooks Maximized, Minimized Idle Background");
            sprLine = FindSprite(sprites, "Zoom Scroller");
            sprKnob = FindSprite(sprites, "Zoom Scroller Pointer");
            sprCheckOn = FindSprite(sprites, "FollowButton Checkbox Ticked");
            sprCheckOff = FindSprite(sprites, "FollowButton Checkbox Idle");
            sprFrame = FindSprite(sprites, "RecipeBooks SelectionFrame");
            sprDivider = FindSprite(sprites, "RecipeBooks List Divider") ?? FindSprite(sprites, "MainMenu Divider");
            gameFont = Resources.FindObjectsOfTypeAll<Font>().FirstOrDefault(f => f.name == "Vollkorn-PC SemiBold")
                       ?? Resources.FindObjectsOfTypeAll<Font>().FirstOrDefault(f => f.name.StartsWith("Vollkorn"));
            Plugin.Log.LogInfo($"Panel assets: font={gameFont?.name ?? "-"} paper={sprPaper != null} line={sprLine != null} " +
                               $"knob={sprKnob != null} check={sprCheckOn != null} frame={sprFrame != null} divider={sprDivider != null}");
        }
        catch (Exception e) { Plugin.Log.LogError(e); }

        title = new GUIStyle(GUI.skin.label) { richText = true, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft };
        value = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold };
        hint = new GUIStyle(GUI.skin.label) { richText = true, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        foreach (var st in new[] { title, label, value, hint })
        {
            if (gameFont != null) st.font = gameFont;
            st.normal.textColor = Ink;
        }
        value.normal.textColor = ValueInk;
        hint.normal.textColor = InkSoft;
    }

    private static string K(string key) => $"<b><color=#7a2e10>{key}</color></b>";

    public void OnGUI()
    {
        if (!open)
        {
            if (PauseMenuOpen && Event.current.type == EventType.Repaint)
            {
                EnsureStyles();
                hint.fontSize = Mathf.Max(12, Mathf.RoundToInt(Screen.height * 0.02f));
                var r = new Rect(Screen.width * 0.35f, Screen.height * 0.925f, Screen.width * 0.3f, Screen.height * 0.045f);
                GUI.DrawTexture(r, paperTex);
                GUI.Label(r, $"{K("Select")}  ajustes de Gamepad Stir", hint);
            }
            return;
        }

        EnsureStyles();
        float h = Screen.height;
        int fs = Mathf.Max(13, Mathf.RoundToInt(h * 0.022f));
        title.fontSize = Mathf.RoundToInt(fs * 1.45f);
        label.fontSize = value.fontSize = fs;
        hint.fontSize = Mathf.RoundToInt(fs * 0.82f);

        float rowH = fs * 2.0f;
        float w = Mathf.Min(Screen.width * 0.9f, fs * 36f);
        float totalH = rowH * (rows.Count + 3.6f);
        var box = new Rect((Screen.width - w) / 2f, (h - totalH) / 2f, w, totalH);

        // dim the game behind, then parchment with a dark ink border
        GUI.DrawTexture(new Rect(0, 0, Screen.width, h), Tex2(ref dimTex, new Color(0f, 0f, 0f, 0.45f)));
        float b = Mathf.Max(2f, fs * 0.15f);
        GUI.DrawTexture(new Rect(box.x - b, box.y - b, box.width + 2 * b, box.height + 2 * b), inkTex);
        GUI.DrawTexture(box, paperTex);
        if (sprPaper != null) DrawSprite(box, sprPaper, new Color(1f, 1f, 1f, 0.55f));

        var titleRect = new Rect(box.x, box.y + rowH * 0.25f, w, rowH);
        GUI.Label(titleRect, "Gamepad Stir", title);
        if (sprDivider != null)
            DrawSprite(new Rect(box.x + w * 0.2f, titleRect.yMax + rowH * 0.05f, w * 0.6f, rowH * 0.22f), sprDivider);

        float y = box.y + rowH * 1.75f;
        float pad = fs;
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            var rr = new Rect(box.x + pad, y, w - pad * 2f, rowH);
            if (i == sel)
            {
                GUI.DrawTexture(rr, selTex);
                if (sprFrame != null) DrawSprite(new Rect(rr.x - fs * 0.3f, rr.y, rr.width + fs * 0.6f, rr.height), sprFrame);
            }
            float labelW = rr.width * 0.48f;
            GUI.Label(new Rect(rr.x + pad * 0.5f, rr.y, labelW, rowH), r.Label, label);
            float valueW = fs * 3.6f;
            var ctrl = new Rect(rr.x + labelW + pad * 0.5f, rr.y, rr.width - labelW - valueW - pad * 1.5f, rowH);
            if (r.Fraction != null)
            {
                float f = Mathf.Clamp01(r.Fraction());
                var line = new Rect(ctrl.x, ctrl.center.y - fs * 0.12f, ctrl.width, fs * 0.24f);
                if (sprLine != null) DrawSprite(line, sprLine);
                else GUI.DrawTexture(new Rect(line.x, line.center.y - 1, line.width, 2), inkTex);
                float k = fs * 1.0f;
                var knob = new Rect(line.x + f * line.width - k / 2f, ctrl.center.y - k / 2f, k, k);
                if (sprKnob != null) DrawSprite(knob, sprKnob);
                else GUI.DrawTexture(knob, inkTex);

                var hit = new Rect(ctrl.x, rr.y, ctrl.width, rowH);
                if ((Event.current.type == EventType.MouseDown || Event.current.type == EventType.MouseDrag) &&
                    hit.Contains(Event.current.mousePosition))
                {
                    sel = i;
                    r.SetFraction((Event.current.mousePosition.x - line.x) / line.width);
                    Event.current.Use();
                }
                GUI.Label(new Rect(rr.xMax - valueW - pad * 0.5f, rr.y, valueW, rowH), r.Value(), value);
            }
            else
            {
                bool on = r.Value() == "Sí";
                float c = fs * 1.25f;
                var box2 = new Rect(rr.xMax - c - pad * 0.8f, rr.center.y - c / 2f, c, c);
                var spr = on ? sprCheckOn : sprCheckOff;
                if (spr != null) DrawSprite(box2, spr);
                else GUI.Label(new Rect(rr.xMax - valueW - pad * 0.5f, rr.y, valueW, rowH), r.Value(), value);
                if (Event.current.type == EventType.MouseDown && rr.Contains(Event.current.mousePosition))
                {
                    sel = i;
                    r.Change(1);
                    Event.current.Use();
                }
            }
            y += rowH;
        }
        if (sprDivider != null)
            DrawSprite(new Rect(box.x + w * 0.1f, y + rowH * 0.2f, w * 0.8f, rowH * 0.18f), sprDivider, new Color(1f, 1f, 1f, 0.7f));
        GUI.Label(new Rect(box.x + pad, y + rowH * 0.45f, w - pad * 2f, rowH * 1.3f),
                  $"{K("↑/↓")} elegir    {K("←/→")} cambiar (mantén para ir más rápido)    {K("A")} sí/no    {K("B")} cerrar",
                  hint);
    }

    private Texture2D dimTex;
    private static Texture2D Tex2(ref Texture2D cache, Color c) => cache ??= Tex(c);
}
