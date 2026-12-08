using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(CursorUpdater), nameof(CursorUpdater.SetCursor))]
public static class CursorColor {
    private const string shadow = "_ShadowColor";

    private static readonly FieldInfo localSelect = AccessTools.Field(typeof(CharacterSelectHandler), "selfRef");
    private static readonly FieldInfo onlineSelect = AccessTools.Field(typeof(CharacterSelectHandler_online), "selfRef");
    private static readonly FieldInfo session = AccessTools.Field(typeof(GameSessionHandler), "selfRef");
    private static bool applying;
    private static bool changed;
    private static bool known;
    private static bool stale = true;
    private static Color shown;
    private static Color vanilla;

    [HarmonyPrefix]
    private static void prefix(Color __0) {
        if (applying) return;
        vanilla = __0;
        known = true;
        changed = false;
        stale = true;
    }

    public static void tick() {
        var updater = CursorUpdater.selfRef;
        if (updater == null || updater.alwaysHideCursorInstead || updater.originalTexture == null || updater.CursorBufferTexture == null) return;
        if (!Features.mouseColoring.Value) {
            if (changed) apply(updater, known ? vanilla : updater.defaultCursorColor);
            changed = false;
            return;
        }
        var color = keyboardColor() ?? updater.defaultCursorColor;
        if (!stale && color == shown) return;
        apply(updater, color);
        changed = true;
    }

    private static void apply(CursorUpdater updater, Color color) {
        applying = true;
        try {
            updater.SetCursor(color);
        }
        finally {
            applying = false;
        }
        shown = color;
        stale = false;
    }

    private static Color? keyboardColor() {
        var local = (CharacterSelectHandler)localSelect.GetValue(null);
        if (local != null) {
            foreach (var box in local.characterSelectBoxes) {
                var color = boxColor(box);
                if (color != null) return color;
            }
            return null;
        }
        var online = (CharacterSelectHandler_online)onlineSelect.GetValue(null);
        if (online != null) return boxColor(online.characterSelectBox);
        var game = (GameSessionHandler)session.GetValue(null);
        var players = PlayerHandler.Get();
        if (game == null || players == null) return null;
        foreach (var player in players.PlayerList()) {
            if (player.IsLocalPlayer && player.UsesKeyboardAndMouse && player.Color != null) return player.Color.GetColor(shadow);
        }
        return null;
    }

    private static Color? boxColor(CharacterSelectBox box) {
        if (box == null || !box.UseskeyboardMouse || box.menuState == CharSelectMenu.join) return null;
        foreach (var item in box.selectables) {
            var select = item as SelectColor;
            if (select == null || select.selectedIndex < 0 || select.selectedIndex >= select.playerColors.Length) continue;
            var material = select.playerColors[select.selectedIndex].playerMaterial;
            if (material != null) return material.GetColor(shadow);
        }
        return null;
    }
}
