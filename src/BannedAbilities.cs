using System.Collections.Generic;
using BepInEx.Configuration;

namespace RandomizerBoplBattle;

public static class BannedAbilities {
    private static HashSet<string> names = new HashSet<string>();
    private static ConfigEntry<string> entry;

    public static void init(ConfigFile config) {
        entry = config.Bind("Abilities", "Banned", "", "Banned ability names, comma separated. Changed in game with right click in the ability grid.");
        names.Clear();
        foreach (var part in entry.Value.Split(',')) {
            var name = part.Trim();
            if (name.Length > 0) names.Add(name);
        }
    }

    public static bool contains(string name) {
        return names.Contains(name);
    }

    public static void toggle(string name) {
        if (!names.Remove(name)) names.Add(name);
        save();
    }

    public static void setAll(IEnumerable<string> list, bool banned) {
        foreach (var name in list) {
            if (banned) names.Add(name);
            else names.Remove(name);
        }
        save();
    }

    private static void save() {
        var sorted = new List<string>(names);
        sorted.Sort(string.CompareOrdinal);
        entry.Value = string.Join(",", sorted);
    }
}
