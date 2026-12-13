using System.Linq;
using UnityEngine;

namespace PotionCraftGamepadStir;

/// <summary>
/// The parchment, leaf pattern, scratches and leaf border of the game's menus, read from the
/// installed game at runtime (nothing of the game's art is shipped with the mod).
/// Each sprite is copied into our own repeatable RenderTexture as soon as it is loaded, because
/// some of them (the leaf pattern) only exist while the loading screen is up.
/// </summary>
internal static class GameArt
{
    public static Texture Paper, Pattern, Scratches, BorderH, BorderV;
    public static Sprite Stroke;

    private static float nextScan;
    private static float firstScan = -1f;
    private static bool done, logged;
    private const float GiveUpAfterLoaded = 60f;
    private static float loadedAt = -1f;

    // "Background Seamless" exists twice: a dark olive one for the loading screen (1584 px) and the
    // light parchment of the menus (2560 px). Only the big one is the parchment.
    private const float ParchmentMinWidth = 2000f;

    public static bool Complete => Paper && Pattern && Scratches && BorderH && BorderV && Stroke;

    public static void Poll()
    {
        if (done) return;
        float now = Time.unscaledTime;
        if (now < nextScan) return;
        nextScan = now + 0.5f;
        if (firstScan < 0f) firstScan = now;
        try { Scan(); }
        catch (System.Exception e) { Plugin.Log.LogError(e); done = true; }

        if (Game.Loaded && loadedAt < 0f) loadedAt = now;
        if (Complete || (loadedAt > 0f && now - loadedAt > GiveUpAfterLoaded))
        {
            done = true;
            Log();
        }
    }

    public static void Log()
    {
        if (logged) return;
        logged = true;
        Plugin.Log.LogInfo($"Game art: paper={(bool)Paper} pattern={(bool)Pattern} scratches={(bool)Scratches} " +
                           $"border={(bool)BorderH && (bool)BorderV} stroke={(bool)Stroke}");
    }

    private static void Scan()
    {
        var sprites = Resources.FindObjectsOfTypeAll<Sprite>();
        Sprite Find(string name) => sprites.Where(s => s != null && s.name == name && s.texture != null)
                                           .OrderByDescending(s => s.textureRect.width * s.textureRect.height)
                                           .FirstOrDefault();
        if (!Paper)
        {
            var bg = Find("Background Seamless");
            if (bg != null && bg.textureRect.width >= ParchmentMinWidth) Paper = Copy(bg, 1f, 1f);
        }
        if (!Pattern) Pattern = Copy(Find("Pattern Seamless"), 1f, 1f);
        if (!Scratches) Scratches = Copy(Find("MainMenu Scratches"), 1f, 1f);
        // the borders are long strips; a piece of them repeats cleanly
        if (!BorderH) BorderH = Copy(Find("Border Top"), 1200f / 2492f, 1f);
        if (!BorderV) BorderV = Copy(Find("Border Left"), 1f, 1200f / 1372f);
        if (!Stroke) Stroke = Find("MainMenu HoverSlot Large 5");
    }

    /// <summary>Copies (part of) a sprite into a texture of our own that can be tiled.</summary>
    private static Texture Copy(Sprite s, float fracW, float fracH)
    {
        if (s == null) return null;
        var tex = s.texture;
        var tr = s.textureRect;
        int w = Mathf.Max(1, Mathf.RoundToInt(tr.width * fracW));
        int h = Mathf.Max(1, Mathf.RoundToInt(tr.height * fracH));
        var rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32)
        {
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Bilinear,
            name = "GamepadStir " + s.name,
        };
        rt.Create();
        var scale = new Vector2(w / (float)tex.width, h / (float)tex.height);
        var offset = new Vector2(tr.x / tex.width, tr.y / tex.height);
        Graphics.Blit(tex, rt, scale, offset);
        return rt;
    }
}
