using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;

namespace SuperBoplBattle;

public static class OldKeys {
    private const string oldUnlimited = "6";

    private static readonly string[][] renamed = new string[][] {
        new string[] { "Match", "BlackHoleUses", "BlackHoleUseCount" },
        new string[] { "Randomizer", "BlackHoleUsesMin", "BlackHoleUseCountMin" },
        new string[] { "Randomizer", "BlackHoleUsesMax", "BlackHoleUseCountMax" }
    };

    private static string uses(string value) {
        return value.Trim() == oldUnlimited ? Round.unlimited.ToString() : value;
    }

    public static void migrate(ConfigFile config) {
        var orphans = Traverse.Create(config).Property("OrphanedEntries").GetValue<Dictionary<ConfigDefinition, string>>();
        if (orphans == null) return;
        foreach (var item in renamed) {
            var old = new ConfigDefinition(item[0], item[1]);
            string value;
            if (!orphans.TryGetValue(old, out value)) continue;
            orphans.Remove(old);
            var current = new ConfigDefinition(item[0], item[2]);
            if (!config.ContainsKey(current)) continue;
            try {
                config[current].SetSerializedValue(uses(value));
            }
            catch (System.Exception error) {
                Plugin.log.LogWarning("Old value " + item[0] + "." + item[1] + " skipped: " + error.Message);
            }
        }
    }

    public static string presetItem(string key, string value) {
        foreach (var item in renamed) {
            if (key == item[0] + "." + item[1]) return item[0] + "." + item[2] + "=" + uses(value);
        }
        return key + "=" + value;
    }
}
