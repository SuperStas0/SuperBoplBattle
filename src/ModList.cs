using System;
using System.Collections.Generic;
using BepInEx.Bootstrap;
using UnityEngine;

namespace SuperBoplBattle;

public static class ModList {
    private const char separator = '\n';
    private static readonly Color missingColor = new Color(1f, 0.38f, 0.38f, 1f);

    private static string built;

    public static string text {
        get {
            if (built == null) built = build();
            return built;
        }
    }

    private static string build() {
        var mods = new List<string>();
        foreach (var info in Chainloader.PluginInfos.Values) {
            if (info.Metadata.GUID == Plugin.guid) continue;
            mods.Add(info.Metadata.Name + " " + info.Metadata.Version);
        }
        mods.Sort(StringComparer.OrdinalIgnoreCase);
        return mods.Count + "" + separator + string.Join(separator.ToString(), mods);
    }

    private static List<string> split(string value) {
        var mods = new List<string>(value.Split(separator));
        mods.RemoveAt(0);
        mods.RemoveAll(mod => mod.Length == 0);
        return mods;
    }

    public static string compare(string other) {
        if (string.IsNullOrEmpty(other) || other == text) return null;
        var mine = split(text);
        var theirs = split(other);
        var extra = theirs.FindAll(mod => !mine.Contains(mod));
        var missing = mine.FindAll(mod => !theirs.Contains(mod));
        var parts = new List<string>();
        foreach (var mod in extra) {
            parts.Add(tinted("+" + mod, UiKit.green));
        }
        foreach (var mod in missing) {
            parts.Add(tinted("-" + mod, missingColor));
        }
        return parts.Count == 0 ? null : string.Join("\n", parts);
    }

    public static string legend() {
        return tinted("+ only they have", UiKit.green) + "  " + tinted("- only you have", missingColor);
    }

    private static string tinted(string text, Color color) {
        return "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + Chat.escape(text) + "</color>";
    }
}
