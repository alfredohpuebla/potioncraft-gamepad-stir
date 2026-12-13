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
/// Looks like the game's menus: parchment with the leaf pattern, leaf border, brush stroke on the selected row.
/// </summary>
internal class SettingsPanel
{
    private class Row
    {
        public Func<string> Label;
        public bool Header;
        public Func<string> Value;
        public Func<bool> IsOn;          // toggles
        public Action<int> Change;       // -1 / +1 (times acceleration)
        public Func<float> Fraction;     // sliders
        public Action<float> SetFraction;
    }

    private readonly List<Row> rows = new();
    private bool open;
    private int sel = 1;
    private bool savedGamepadEnabled = true;
    private bool restorePending;
    private float repeatAt;
    private int repeatDir;
    private float heldSince;

    public SettingsPanel()
    {
        Header("Remover", "Stir");
        Slider("Normal (R2)", "Normal (R2)", Plugin.StirNormal, 0.01f);
        Slider("Lento (L1 + R2)", "Slow (L1 + R2)", Plugin.StirSlow, 0.005f);
        Toggle("Depende del calor", "Depends on heat", () => !Plugin.StirIgnoresHeat.Value, v => Plugin.StirIgnoresHeat.Value = !v);
        Header("Agua", "Water");
        Slider("Normal (↑ mantenido)", "Normal (hold ↑)", Plugin.PourNormal, 0.01f);
        Slider("Lento (L1 + ↑)", "Slow (L1 + ↑)", Plugin.PourSlow, 0.005f);
        Header("Moler", "Grind");
        Slider("Normal (R1)", "Normal (R1)", Plugin.GrindNormal, 0.01f);
        Slider("Lento (L1 + R1)", "Slow (L1 + R1)", Plugin.GrindSlow, 0.005f);
        Toggle("Mostrar camino al moler", "Show path while grinding", () => Plugin.ShowMortarPath.Value, v => Plugin.ShowMortarPath.Value = v);
        Header("Fuelle", "Bellows");
        Slider("Normal (L2)", "Normal (L2)", Plugin.HeatNormal, 0.01f);
        Slider("Lento (L1 + L2)", "Slow (L1 + L2)", Plugin.HeatSlow, 0.005f);
        Header("Otros", "Other");
        Toggle("Ocultar camino al remover/agua", "Hide path while stirring/pouring", () => Plugin.HidePathWhileMoving.Value, v => Plugin.HidePathWhileMoving.Value = v);
        Toggle("Barra de ayuda", "Help bar", () => Plugin.ShowHelpBar.Value, v => Plugin.ShowHelpBar.Value = v);
        Toggle("Bloquear cursor libre (R2)", "Block free cursor (R2)", () => Plugin.BlockFreeCursorInLab.Value,
               v => Plugin.BlockFreeCursorInLab.Value = v);
        rows.Add(new Row
        {
            Label = () => L.T("Niveles de zoom (R3)", "Zoom levels (R3)"),
            Value = () => Plugin.ZoomLevels.Value.ToString(),
            Change = d => Plugin.ZoomLevels.Value = Mathf.Clamp(Plugin.ZoomLevels.Value + Math.Sign(d), 2, 8),
            Fraction = () => (Plugin.ZoomLevels.Value - 2) / 6f,
            SetFraction = f => Plugin.ZoomLevels.Value = Mathf.Clamp(Mathf.RoundToInt(2 + f * 6), 2, 8),
        });
        LanguageRow();
    }

    private void Header(string es, string en) => rows.Add(new Row { Label = () => L.T(es, en), Header = true });

    private static readonly string[] Languages = { "Auto", "Español", "English" };

    private void LanguageRow()
    {
        rows.Add(new Row
        {
            Label = () => "Idioma / Language",
            Value = () => Plugin.Language.Value,
            Change = d =>
            {
                int i = Array.IndexOf(Languages, Plugin.Language.Value);
                Plugin.Language.Value = Languages[((i < 0 ? 0 : i) + (d < 0 ? -1 : 1) + Languages.Length) % Languages.Length];
            },
        });
    }

    private static string Percent(float v)
    {
        float p = v * 100f;
        return (p < 10f && !Mathf.Approximately(p, Mathf.Round(p)) ? p.ToString("0.0") : p.ToString("0")) + " %";
    }

    private void Slider(string es, string en, ConfigEntry<float> e, float step)
    {
        rows.Add(new Row
        {
            Label = () => L.T(es, en),
            Value = () => Percent(e.Value),
            Change = d => e.Value = Mathf.Clamp01((float)Math.Round(e.Value + d * step, 3)),
            Fraction = () => e.Value,
            SetFraction = f => e.Value = Mathf.Clamp01((float)Math.Round(f, 3)),
        });
    }

    private void Toggle(string es, string en, Func<bool> get, Action<bool> set)
    {
        rows.Add(new Row { Label = () => L.T(es, en), IsOn = get, Change = _ => set(!get()) });
    }

    private static bool PauseMenuOpen =>
        Game.Loaded && Managers.Menu.CurrentMenu == MenuManager.MenuScreen.Pause;

    // ---------------- input ----------------

    private void Move(int dir)
    {
        int i = sel;
        do { i = (i + dir + rows.Count) % rows.Count; } while (rows[i].Header);
        sel = i;
    }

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

        var row = rows[sel];
        if (Pad.ADown && row.Fraction == null) row.Change(1); // toggles and choices

        int vdir = Pad.Up ? -1 : Pad.Down ? 1 : 0;
        int hdir = Pad.Left ? -1 : Pad.Right ? 1 : 0;
        int dir = vdir != 0 ? vdir * 10 : hdir; // encode: vertical = ±10
        float now = Time.unscaledTime;
        if (dir == 0) { repeatDir = 0; return; }
        bool fire = false, first = false;
        if (dir != repeatDir) { repeatDir = dir; heldSince = now; repeatAt = now + 0.35f; fire = first = true; }
        else if (now >= repeatAt) { repeatAt = now + 0.06f; fire = true; }
        if (!fire) return;

        if (vdir != 0) Move(vdir);
        else if (row.Fraction != null) row.Change(hdir * (now - heldSince > 1.5f ? 5 : 1)); // hold longer = faster
        else if (first) row.Change(hdir); // toggles: only on the first press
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

    // ---------------- look ----------------

    private static readonly Color Ink = new(0.23f, 0.14f, 0.08f);
    private static readonly Color InkSoft = new(0.42f, 0.27f, 0.15f);
    private static readonly Color ValueInk = new(0.5f, 0.2f, 0.08f);

    private bool stylesReady;
    private GUIStyle title, label, header, value, hint;
    private Texture2D inkTex, dimTex, paperFallback;
    // read from the installed game at runtime (see GameArt)
    internal Texture borderH => GameArt.BorderH;
    internal Texture borderV => GameArt.BorderV;
    private static readonly Color PatternTint = new(0.45f, 0.3f, 0.17f, 0.22f);
    internal Font gameFont;
    private Sprite sprLine, sprKnob, sprCheckOn, sprCheckOff, sprDivider;

    private static Texture2D Tex(Color c)
    {
        var t = new Texture2D(1, 1);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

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

    internal static void DrawTinted(Rect r, Texture t, Color tint)
    {
        var old = GUI.color;
        GUI.color = tint;
        GUI.DrawTexture(r, t);
        GUI.color = old;
    }

    internal void EnsureStyles()
    {
        if (stylesReady) return;
        stylesReady = true;
        inkTex = Tex(Ink);
        dimTex = Tex(new Color(0f, 0f, 0f, 0.45f));
        paperFallback = Tex(new Color(0.9f, 0.8f, 0.6f, 1f));
        try
        {
            var sprites = Resources.FindObjectsOfTypeAll<Sprite>();
            sprLine = FindSprite(sprites, "Zoom Scroller");
            sprKnob = FindSprite(sprites, "Zoom Scroller Pointer");
            sprCheckOn = FindSprite(sprites, "FollowButton Checkbox Ticked");
            sprCheckOff = FindSprite(sprites, "FollowButton Checkbox Idle");
            sprDivider = FindSprite(sprites, "RecipeBooks List Divider") ?? FindSprite(sprites, "MainMenu Divider");
            var fonts = Resources.FindObjectsOfTypeAll<Font>();
            gameFont = fonts.FirstOrDefault(f => f.name == "Vollkorn-PC SemiBold") ?? fonts.FirstOrDefault(f => f.name.StartsWith("Vollkorn"));
        }
        catch (Exception e) { Plugin.Log.LogError(e); }
        GameArt.Log();
        Plugin.Log.LogInfo($"Panel assets: font={gameFont?.name ?? "-"} line={sprLine != null} knob={sprKnob != null} check={sprCheckOn != null} divider={sprDivider != null}");

        title = new GUIStyle(GUI.skin.label) { richText = true, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        header = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerLeft, fontStyle = FontStyle.Bold };
        label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Overflow };
        value = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold };
        hint = new GUIStyle(GUI.skin.label) { richText = true, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        foreach (var st in new[] { title, header, label, value, hint })
        {
            if (gameFont != null) st.font = gameFont;
            st.normal.textColor = Ink;
        }
        header.normal.textColor = ValueInk;
        value.normal.textColor = ValueInk;
        hint.normal.textColor = InkSoft;
    }

    private static string K(string key) => $"<b><color=#7a2e10>{key}</color></b>";

    /// <summary>Parchment filling r, at the texture's native density (tiled, no stretching).</summary>
    internal void DrawPaper(Rect r, float scale)
    {
        // same recipe as the pause screen look: parchment a bit lighter, faint leaf pattern, scratches
        scale *= 0.75f;
        var paper = GameArt.Paper;
        if (!paper) { GUI.DrawTexture(r, paperFallback); return; }
        Tile(r, paper, scale, Color.white);
        GUI.DrawTexture(r, Tex2(ref lightTex, new Color(1f, 1f, 1f, 0.08f)));
        if (GameArt.Pattern) Tile(r, GameArt.Pattern, scale, PatternTint);
        if (GameArt.Scratches) Tile(r, GameArt.Scratches, scale, new Color(1f, 1f, 1f, 0.5f));
    }

    private Texture2D lightTex;

    private static void Tile(Rect r, Texture t, float scale, Color tint)
    {
        var old = GUI.color;
        GUI.color = tint;
        GUI.DrawTextureWithTexCoords(r, t, new Rect(0, 0, r.width / (t.width * scale), r.height / (t.height * scale)));
        GUI.color = old;
    }

    /// <summary>The leaf border of the pause screen, around r.</summary>
    private void DrawBorder(Rect r, float thick)
    {
        if (borderH == null || borderV == null)
        {
            GUI.DrawTexture(new Rect(r.x - thick, r.y - thick, r.width + 2 * thick, thick), inkTex);
            GUI.DrawTexture(new Rect(r.x - thick, r.yMax, r.width + 2 * thick, thick), inkTex);
            GUI.DrawTexture(new Rect(r.x - thick, r.y, thick, r.height), inkTex);
            GUI.DrawTexture(new Rect(r.xMax, r.y, thick, r.height), inkTex);
            return;
        }
        float hRep = (r.width + 2 * thick) / (borderH.width * thick / borderH.height);
        float vRep = r.height / (borderV.height * thick / borderV.width);
        GUI.DrawTextureWithTexCoords(new Rect(r.x - thick, r.y - thick, r.width + 2 * thick, thick), borderH, new Rect(0, 0, hRep, 1));
        GUI.DrawTextureWithTexCoords(new Rect(r.x - thick, r.yMax, r.width + 2 * thick, thick), borderH, new Rect(0, 0, hRep, 1));
        GUI.DrawTextureWithTexCoords(new Rect(r.x - thick, r.y, thick, r.height), borderV, new Rect(0, 0, 1, vRep));
        GUI.DrawTextureWithTexCoords(new Rect(r.xMax, r.y, thick, r.height), borderV, new Rect(0, 0, 1, vRep));
    }

    public void OnGUI()
    {
        if (!open)
        {
            if (PauseMenuOpen && Event.current.type == EventType.Repaint)
            {
                EnsureStyles();
                hint.fontSize = Mathf.Max(12, Mathf.RoundToInt(Screen.height * 0.02f));
                var r = new Rect(Screen.width * 0.33f, Screen.height * 0.925f, Screen.width * 0.34f, Screen.height * 0.042f);
                DrawPaper(r, Screen.height / 1440f);
                GUI.Label(r, $"{K("Select")}  {L.T("ajustes de Gamepad Stir", "Gamepad Stir settings")} <size={Mathf.RoundToInt(hint.fontSize * 0.8f)}>v{Plugin.Version}</size>", hint);
            }
            return;
        }

        EnsureStyles();
        float h = Screen.height;
        int fs = Mathf.Max(12, Mathf.RoundToInt(h * 0.02f));
        title.fontSize = Mathf.RoundToInt(fs * 1.55f);
        header.fontSize = Mathf.RoundToInt(fs * 1.05f);
        label.fontSize = value.fontSize = fs;
        hint.fontSize = Mathf.RoundToInt(fs * 0.85f);

        float rowH = fs * 1.75f, headH = fs * 1.75f;
        int nHeaders = rows.Count(r => r.Header);
        float w = Mathf.Min(Screen.width * 0.9f, fs * 34f);
        float totalH = rowH * (rows.Count - nHeaders) + headH * nHeaders + fs * 7.2f;
        var box = new Rect((Screen.width - w) / 2f, (h - totalH) / 2f, w, totalH);

        GUI.DrawTexture(new Rect(0, 0, Screen.width, h), dimTex);
        DrawPaper(box, h / 1440f);
        DrawBorder(box, Mathf.Max(8f, fs * 0.7f));

        var titleRect = new Rect(box.x, box.y + fs * 0.6f, w, fs * 2.2f);
        GUI.Label(titleRect, $"Gamepad Stir <size={Mathf.RoundToInt(fs * 0.85f)}><color=#7a5a3a>v{Plugin.Version}</color></size>", title);
        if (sprDivider != null)
            DrawSprite(new Rect(box.x + w * 0.2f, titleRect.yMax, w * 0.6f, fs * 0.45f), sprDivider);

        float y = titleRect.yMax + fs * 0.6f;
        float pad = fs * 1.3f;
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            if (r.Header)
            {
                GUI.Label(new Rect(box.x + pad, y, w - pad * 2f, headH * 0.92f), r.Label(), header);
                y += headH;
                continue;
            }
            var rr = new Rect(box.x + pad, y, w - pad * 2f, rowH);
            if (i == sel)
            {
                if (GameArt.Stroke != null) DrawSprite(new Rect(rr.x - fs * 0.6f, rr.y - rowH * 0.05f, rr.width + fs * 1.2f, rowH * 1.1f),
                                                      GameArt.Stroke, new Color(1f, 1f, 1f, 0.32f));
                else GUI.DrawTexture(rr, Tex2(ref selFallback, new Color(0.55f, 0.36f, 0.18f, 0.16f)));
            }
            float labelW = rr.width * 0.52f;
            GUI.Label(new Rect(rr.x + fs * 0.8f, rr.y, labelW, rowH), r.Label(), label);
            float valueW = fs * 3.6f;
            var ctrl = new Rect(rr.x + labelW + fs, rr.y, rr.width - labelW - valueW - fs * 2f, rowH);
            if (r.Fraction != null)
            {
                float f = Mathf.Clamp01(r.Fraction());
                var line = new Rect(ctrl.x, ctrl.center.y - fs * 0.11f, ctrl.width, fs * 0.22f);
                if (sprLine != null) DrawSprite(line, sprLine);
                else GUI.DrawTexture(new Rect(line.x, line.center.y - 1, line.width, 2), inkTex);
                float k = fs * 0.95f;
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
                GUI.Label(new Rect(rr.xMax - valueW - fs * 0.6f, rr.y, valueW, rowH), r.Value(), value);
            }
            else if (r.IsOn == null)
            {
                // choice (language): value text, click or ←/→ to cycle
                GUI.Label(new Rect(rr.xMax - fs * 8f, rr.y, fs * 8f - fs * 0.6f, rowH), $"‹ {r.Value()} ›", value);
                if (Event.current.type == EventType.MouseDown && rr.Contains(Event.current.mousePosition))
                {
                    sel = i;
                    r.Change(1);
                    Event.current.Use();
                }
            }
            else
            {
                bool on = r.IsOn();
                float c = fs * 1.2f;
                var cb = new Rect(rr.xMax - c - fs * 0.9f, rr.center.y - c / 2f, c, c);
                var spr = on ? sprCheckOn : sprCheckOff;
                if (spr != null) DrawSprite(cb, spr);
                else GUI.Label(new Rect(rr.xMax - valueW - fs * 0.6f, rr.y, valueW, rowH), on ? L.T("Sí", "On") : L.T("No", "Off"), value);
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
            DrawSprite(new Rect(box.x + w * 0.12f, y + fs * 0.5f, w * 0.76f, fs * 0.4f), sprDivider, new Color(1f, 1f, 1f, 0.7f));
        GUI.Label(new Rect(box.x + pad, y + fs * 0.9f, w - pad * 2f, fs * 2.2f),
                  L.T($"{K("↑/↓")} elegir    {K("←/→")} cambiar (mantén para ir más rápido)    {K("A")} sí/no    {K("B")} cerrar",
                      $"{K("↑/↓")} select    {K("←/→")} change (hold to go faster)    {K("A")} on/off    {K("B")} close"),
                  hint);
    }

    private Texture2D selFallback;
    private static Texture2D Tex2(ref Texture2D cache, Color c) => cache ??= Tex(c);
}
