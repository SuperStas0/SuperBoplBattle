using System;
using System.Collections.Generic;
using BepInEx.Bootstrap;

namespace SuperBoplBattle;

public static class ModList {
    private const char separator = '\n';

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
        if (extra.Count > 0) parts.Add("has " + string.Join(", ", extra));
        if (missing.Count > 0) parts.Add("lacks " + string.Join(", ", missing));
        return parts.Count == 0 ? null : string.Join(", ", parts);
    }
}
