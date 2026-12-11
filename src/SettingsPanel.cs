using System;
using System.Collections.Generic;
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

    private GUIStyle title, label, value, hint, rowBg;
    private Texture2D bgTex, selTex, barBgTex, barTex;

    public SettingsPanel()
    {
        AddSlider("Remover", Plugin.StirNormal, 0.01f);
        AddSlider("Remover lento (L1)", Plugin.StirSlow, 0.005f);
        AddSlider("Agua", Plugin.PourNormal, 0.01f);
        AddSlider("Agua lenta (L1)", Plugin.PourSlow, 0.005f);
        AddSlider("Moler", Plugin.GrindNormal, 0.01f);
        AddSlider("Moler lento (L1)", Plugin.GrindSlow, 0.005f);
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

    private void EnsureStyles()
    {
        if (title != null) return;
        bgTex = Tex(new Color(0.1f, 0.07f, 0.13f, 0.95f));
        selTex = Tex(new Color(0.42f, 0.28f, 0.6f, 0.55f));
        barBgTex = Tex(new Color(1f, 1f, 1f, 0.15f));
        barTex = Tex(new Color(1f, 0.82f, 0.48f, 0.95f));
        title = new GUIStyle(GUI.skin.label) { richText = true, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft };
        value = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight };
        hint = new GUIStyle(GUI.skin.label) { richText = true, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        rowBg = new GUIStyle();
        foreach (var s in new[] { title, label, value, hint }) s.normal.textColor = new Color(0.95f, 0.93f, 0.9f);
    }

    public void OnGUI()
    {
        if (!open)
        {
            if (PauseMenuOpen && Event.current.type == EventType.Repaint)
            {
                EnsureStyles();
                hint.fontSize = Mathf.Max(12, Mathf.RoundToInt(Screen.height * 0.018f));
                GUI.Label(new Rect(0, Screen.height * 0.93f, Screen.width, Screen.height * 0.05f),
                          "<b><color=#ffd27a>Select</color></b>  ajustes de Gamepad Stir", hint);
            }
            return;
        }

        EnsureStyles();
        float h = Screen.height;
        int fs = Mathf.Max(13, Mathf.RoundToInt(h * 0.021f));
        title.fontSize = Mathf.RoundToInt(fs * 1.3f);
        label.fontSize = value.fontSize = fs;
        hint.fontSize = Mathf.RoundToInt(fs * 0.8f);

        float rowH = fs * 2.1f;
        float w = Mathf.Min(Screen.width * 0.9f, fs * 38f);
        float totalH = rowH * (rows.Count + 3.2f);
        var box = new Rect((Screen.width - w) / 2f, (h - totalH) / 2f, w, totalH);
        GUI.DrawTexture(box, bgTex);
        GUI.Label(new Rect(box.x, box.y + rowH * 0.2f, w, rowH), "Gamepad Stir · ajustes", title);

        float y = box.y + rowH * 1.4f;
        float pad = fs;
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            var rr = new Rect(box.x + pad * 0.5f, y, w - pad, rowH);
            if (i == sel) GUI.DrawTexture(rr, selTex);
            float labelW = rr.width * 0.47f;
            GUI.Label(new Rect(rr.x + pad * 0.5f, rr.y, labelW, rowH), r.Label, label);
            float valueW = fs * 4f;
            if (r.Fraction != null)
            {
                var bar = new Rect(rr.x + labelW + pad * 0.5f, rr.y + rowH * 0.4f, rr.width - labelW - valueW - pad * 1.5f, rowH * 0.2f);
                GUI.DrawTexture(bar, barBgTex);
                GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(r.Fraction()), bar.height), barTex);
                // mouse support
                var hit = new Rect(bar.x, rr.y, bar.width, rowH);
                if ((Event.current.type == EventType.MouseDown || Event.current.type == EventType.MouseDrag) &&
                    hit.Contains(Event.current.mousePosition))
                {
                    sel = i;
                    r.SetFraction((Event.current.mousePosition.x - bar.x) / bar.width);
                    Event.current.Use();
                }
            }
            else if (Event.current.type == EventType.MouseDown && rr.Contains(Event.current.mousePosition))
            {
                sel = i;
                r.Change(1);
                Event.current.Use();
            }
            GUI.Label(new Rect(rr.xMax - valueW - pad * 0.5f, rr.y, valueW, rowH), r.Value(), value);
            y += rowH;
        }
        GUI.Label(new Rect(box.x, y + rowH * 0.3f, w, rowH * 1.2f),
                  "<b><color=#ffd27a>↑/↓</color></b> elegir   <b><color=#ffd27a>←/→</color></b> cambiar (mantén para ir más rápido)   " +
                  "<b><color=#ffd27a>A</color></b> sí/no   <b><color=#ffd27a>B</color></b> cerrar", hint);
    }
}
