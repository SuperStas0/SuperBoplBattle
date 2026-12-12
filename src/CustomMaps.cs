using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace SuperBoplBattle;

public class CustomMap {
    public int index;
    public string id;
    public string type;
    public string mod;
}

public static class CustomMaps {
    private const string typeName = "MapMaker.Plugin";
    private const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

    private static FieldInfo metaField;
    private static FieldInfo leftField;

    private static Type plugin() {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies()) {
            var type = assembly.GetType(typeName, false);
            if (type != null) return type;
        }
        return null;
    }

    public static void apply(Harmony harmony) {
        try {
            var type = plugin();
            if (type == null) return;
            metaField = type.GetField("MetaDataJsons", flags);
            leftField = type.GetField("MapIndiciesLeft", flags);
            var method = type.GetMethod("RandomBagLevel", flags, null, Type.EmptyTypes, null);
            if (metaField == null || leftField == null || method == null) {
                Plugin.log.LogWarning("Custom maps: Map Loader map picking not found, custom map bans are off");
                return;
            }
            harmony.Patch(method, new HarmonyMethod(typeof(CustomMaps), nameof(pick)));
        }
        catch (Exception error) {
            Plugin.log.LogWarning("Custom maps: " + error.Message);
        }
    }

    private static void pick() {
        try {
            var metas = metaField.GetValue(null) as string[];
            var left = leftField.GetValue(null) as List<int>;
            if (metas == null || left == null) return;
            var allowed = new List<int>();
            for (var i = 0; i < metas.Length; i++) {
                if (!BannedMaps.customBanned(idOf(metas[i], i))) allowed.Add(i);
            }
            if (allowed.Count == 0 || allowed.Count == metas.Length) return;
            left.RemoveAll(index => !allowed.Contains(index));
            if (left.Count == 0) left.AddRange(allowed);
        }
        catch (Exception error) {
            Plugin.log.LogWarning("Custom maps: " + error.Message);
        }
    }

    private static string idOf(string json, int index) {
        return value(json, "\"MapUUID\"\\s*:\\s*\"?(-?[0-9]+)") ?? (index + 1).ToString();
    }

    public static List<CustomMap> load() {
        var list = new List<CustomMap>();
        try {
            var type = plugin();
            if (type == null) return list;
            var field = type.GetField("MetaDataJsons", flags);
            var metas = field == null ? null : field.GetValue(null) as string[];
            if (metas == null) return list;
            var mod = modName(type);
            for (var i = 0; i < metas.Length; i++) {
                var map = new CustomMap();
                map.index = i;
                map.id = idOf(metas[i], i);
                map.type = (value(metas[i], "\"MapType\"\\s*:\\s*\"([^\"]+)\"") ?? "grass").ToLowerInvariant();
                map.mod = mod;
                list.Add(map);
            }
        }
        catch (Exception error) {
            Plugin.log.LogWarning("Custom maps: " + error.Message);
        }
        return list;
    }

    private static string modName(Type plugin) {
        foreach (var info in Chainloader.PluginInfos.Values) {
            if (info.Instance != null && info.Instance.GetType().Assembly == plugin.Assembly) return info.Metadata.Name;
        }
        return plugin.Assembly.GetName().Name;
    }

    private static string value(string json, string pattern) {
        if (string.IsNullOrEmpty(json)) return null;
        var match = Regex.Match(json, pattern);
        return match.Success ? match.Groups[1].Value : null;
    }
}
