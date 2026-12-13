using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(CursorUpdater), nameof(CursorUpdater.SetCursor))]
public static class CursorColor {
    private const string shadow = "_ShadowColor";

    private static readonly FieldInfo localSelect = AccessTools.Field(typeof(CharacterSelectHandler), "selfRef");
    private static readonly FieldInfo onlineSelect = AccessTools.Field(typeof(CharacterSelectHandler_online), "selfRef");
    private static readonly FieldInfo session = AccessTools.Field(typeof(GameSessionHandler), "selfRef");
    private static readonly Dictionary<Color, Texture2D> textures = new Dictionary<Color, Texture2D>();
    private static ConfigEntry<string> last;
    private static Color? remembered;
    private static Texture2D original;
    private static Color fallback;
    private static bool changed;
    private static bool known;
    private static bool stale = true;
    private static Color shown;
    private static Color vanilla;

    public static void init(ConfigFile config) {
        last = config.Bind("MouseColoring", "LastColor", "", "Last mouse cursor color from a player, used while there is no player to take it from, for example in the main menu.");
        Color color;
        if (ColorUtility.TryParseHtmlString(last.Value, out color)) remembered = color;
    }

    [HarmonyPrefix]
    private static void prefix(Color __0) {
        vanilla = __0;
        known = true;
        changed = false;
        stale = true;
    }

    public static void tick() {
        var updater = CursorUpdater.selfRef;
        if (updater != null) {
            if (updater.alwaysHideCursorInstead) return;
            if (updater.originalTexture != null) original = updater.originalTexture;
            fallback = updater.defaultCursorColor;
        }
        if (original == null) return;
        if (!Features.mouseColoring.Value) {
            if (changed) apply(known ? vanilla : fallback);
            changed = false;
            return;
        }
        var found = keyboardColor();
        if (found != null && found != remembered) {
            remembered = found;
            last.Value = "#" + ColorUtility.ToHtmlStringRGBA(found.Value);
        }
        var color = remembered ?? fallback;
        if (!stale && color == shown) return;
        apply(color);
        changed = true;
    }

    private static void apply(Color color) {
        Texture2D texture;
        if (!textures.TryGetValue(color, out texture) || texture == null) {
            texture = tinted(color);
            textures[color] = texture;
        }
        Cursor.SetCursor(texture, Vector2.zero, CursorMode.Auto);
        shown = color;
        stale = false;
    }

    private static Texture2D tinted(Color color) {
        var pixels = original.GetPixels();
        for (var i = 0; i < pixels.Length; i++) {
            var alpha = pixels[i].a;
            pixels[i] = Color.Lerp(Color.black, color, pixels[i].g);
            pixels[i].a = alpha;
        }
        var texture = new Texture2D(original.width, original.height, TextureFormat.RGBA32, false);
        texture.SetPixels(pixels);
        texture.hideFlags = HideFlags.DontUnloadUnusedAsset;
        texture.Apply(false, false);
        return texture;
    }

    private static Color? keyboardColor() {
        var local = (CharacterSelectHandler)localSelect.GetValue(null);
        if (local != null) {
            Color? first = null;
            foreach (var box in local.characterSelectBoxes) {
                var color = boxColor(box);
                if (color == null) continue;
                if (box.UseskeyboardMouse) return color;
                if (first == null) first = color;
            }
            return first;
        }
        var online = (CharacterSelectHandler_online)onlineSelect.GetValue(null);
        if (online != null) return boxColor(online.characterSelectBox);
        var game = (GameSessionHandler)session.GetValue(null);
        var players = PlayerHandler.Get();
        if (players == null || game == null && GameSession.inMenus) return null;
        Color? firstPlayer = null;
        foreach (var player in players.PlayerList()) {
            if (!player.IsLocalPlayer || player.Color == null) continue;
            if (player.UsesKeyboardAndMouse) return player.Color.GetColor(shadow);
            if (firstPlayer == null) firstPlayer = player.Color.GetColor(shadow);
        }
        return firstPlayer;
    }

    private static Color? boxColor(CharacterSelectBox box) {
        if (box == null || box.menuState == CharSelectMenu.join) return null;
        foreach (var item in box.selectables) {
            var select = item as SelectColor;
            if (select == null || select.selectedIndex < 0 || select.selectedIndex >= select.playerColors.Length) continue;
            var material = select.playerColors[select.selectedIndex].playerMaterial;
            if (material != null) return material.GetColor(shadow);
        }
        return null;
    }
}
