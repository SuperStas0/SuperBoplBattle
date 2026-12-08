using System.Collections.Generic;
using BepInEx.Configuration;

namespace SuperBoplBattle;

public static class BannedAbilities {
    public const int firstBannable = 2;

    private static HashSet<string> names = new HashSet<string>();
    private static ConfigEntry<string> entry;

    public static NamedSpriteList known;

    public static ConfigEntryBase stored {
        get {
            return entry;
        }
    }

    public static void init(ConfigFile config) {
        entry = config.Bind("Abilities", "Banned", "", "Banned ability names, comma separated. Changed in game with right click in the ability grid.");
        reload();
    }

    public static void reload() {
        names.Clear();
        foreach (var part in entry.Value.Split(',')) {
            var name = part.Trim();
            if (name.Length > 0) names.Add(name);
        }
    }

    public static NamedSpriteList icons() {
        if (known != null && known.sprites.Count > firstBannable) return known;
        var manager = SteamManager.instance;
        if (manager != null && manager.abilityIcons != null && manager.abilityIcons.sprites.Count > firstBannable) return manager.abilityIcons;
        return null;
    }

    public static bool contains(string name) {
        return names.Contains(name);
    }

    public static void toggle(string name) {
        if (OnlineSync.following) return;
        if (!names.Remove(name)) names.Add(name);
        save();
    }

    public static void setAll(IEnumerable<string> list, bool banned) {
        if (OnlineSync.following) return;
        foreach (var name in list) {
            if (banned) names.Add(name);
            else names.Remove(name);
        }
        save();
    }

    public static void setAllIn(NamedSpriteList list, bool banned) {
        var listed = new List<string>();
        for (var i = firstBannable; i < list.sprites.Count; i++) {
            listed.Add(list.sprites[i].name);
        }
        setAll(listed, banned);
    }

    public static bool allBanned(NamedSpriteList list) {
        if (list.sprites.Count <= firstBannable) return false;
        for (var i = firstBannable; i < list.sprites.Count; i++) {
            if (!names.Contains(list.sprites[i].name)) return false;
        }
        return true;
    }

    private static void save() {
        var sorted = new List<string>(names);
        sorted.Sort(string.CompareOrdinal);
        entry.Value = string.Join(",", sorted);
    }
}
