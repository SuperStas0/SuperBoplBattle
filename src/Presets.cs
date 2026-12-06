using System.Collections.Generic;
using System.Text;
using BepInEx.Configuration;

namespace SuperBoplBattle;

public static class Presets {
    public const int slots = 6;
    public const int match = 0;
    public const int randomizer = 1;
    public const int bans = 2;
    public const int nameLimit = 24;

    private const char field = '|';
    private const char pair = ';';
    private const char equal = '=';
    private static readonly string[] partCodes = new string[] { "M", "R", "B" };
    private const string abilitiesKey = "Match.NumberOfAbilities";

    private static readonly ConfigEntry<string>[] stored = new ConfigEntry<string>[slots];

    public static void init(ConfigFile config) {
        for (var i = 0; i < slots; i++) {
            stored[i] = config.Bind("Presets", "Slot" + (i + 1), "", "Saved preset. Written by the presets popup of the settings menu.");
        }
    }

    public static bool empty(int slot) {
        return fields(slot) == null;
    }

    public static string defaultName(int slot) {
        return "Preset " + (slot + 1);
    }

    public static string name(int slot) {
        var parts = fields(slot);
        return parts == null ? defaultName(slot) : parts[0];
    }

    public static bool contains(int slot, int part) {
        var parts = fields(slot);
        return parts != null && parts[1].Contains(partCodes[part]);
    }

    public static string clean(string text) {
        var builder = new StringBuilder();
        foreach (var character in text ?? "") {
            if (character == field || character == pair || character == equal || char.IsControl(character)) continue;
            builder.Append(character);
        }
        var result = builder.ToString().Trim();
        return result.Length > nameLimit ? result.Substring(0, nameLimit) : result;
    }

    public static void save(int slot, string title, bool[] include) {
        var codes = new StringBuilder();
        var values = new List<string>();
        if (include[match]) {
            codes.Append(partCodes[match]);
            foreach (var entry in Features.matchEntries()) {
                values.Add(keyOf(entry) + equal + entry.GetSerializedValue());
            }
            var settings = Settings.Get();
            if (settings != null) values.Add(abilitiesKey + equal + settings.NumberOfAbilities);
        }
        if (include[randomizer]) {
            codes.Append(partCodes[randomizer]);
            foreach (var entry in Rando.all) {
                values.Add(keyOf(entry) + equal + entry.GetSerializedValue());
            }
        }
        if (include[bans]) {
            codes.Append(partCodes[bans]);
            values.Add(keyOf(BannedAbilities.stored) + equal + BannedAbilities.stored.GetSerializedValue());
        }
        if (codes.Length == 0) return;
        var named = clean(title);
        if (named.Length == 0) named = defaultName(slot);
        stored[slot].Value = named + field + codes + field + string.Join(pair.ToString(), values);
        Persist.dirty = true;
    }

    public static void load(int slot, bool[] include) {
        var parts = fields(slot);
        if (parts == null) return;
        var targets = new Dictionary<string, ConfigEntryBase>();
        if (include[match] && parts[1].Contains(partCodes[match])) {
            foreach (var entry in Features.matchEntries()) {
                targets[keyOf(entry)] = entry;
            }
        }
        if (include[randomizer] && parts[1].Contains(partCodes[randomizer])) {
            foreach (var entry in Rando.all) {
                targets[keyOf(entry)] = entry;
            }
        }
        var loadBans = include[bans] && parts[1].Contains(partCodes[bans]);
        if (loadBans) targets[keyOf(BannedAbilities.stored)] = BannedAbilities.stored;
        var loadAbilities = include[match] && parts[1].Contains(partCodes[match]);
        foreach (var item in parts[2].Split(pair)) {
            var split = item.IndexOf(equal);
            if (split <= 0) continue;
            var key = item.Substring(0, split);
            var value = item.Substring(split + 1);
            if (key == abilitiesKey) {
                int count;
                if (loadAbilities && int.TryParse(value, out count) && Settings.Get() != null) Settings.Get().NumberOfAbilities = UnityEngine.Mathf.Clamp(count, 1, 3);
                continue;
            }
            ConfigEntryBase entry;
            if (!targets.TryGetValue(key, out entry)) continue;
            try {
                entry.SetSerializedValue(value);
            }
            catch (System.Exception error) {
                Plugin.log.LogWarning("Preset value " + key + " skipped: " + error.Message);
            }
        }
        if (loadBans) BannedAbilities.reload();
        Persist.dirty = true;
    }

    public static void rename(int slot, string title) {
        var parts = fields(slot);
        if (parts == null) return;
        var named = clean(title);
        if (named.Length == 0) named = defaultName(slot);
        if (named == parts[0]) return;
        stored[slot].Value = named + field + parts[1] + field + parts[2];
        Persist.dirty = true;
    }

    public static void delete(int slot) {
        stored[slot].Value = "";
        Persist.dirty = true;
    }

    private static string keyOf(ConfigEntryBase entry) {
        return entry.Definition.Section + "." + entry.Definition.Key;
    }

    private static string[] fields(int slot) {
        if (slot < 0 || slot >= slots) return null;
        var parts = stored[slot].Value.Split(new char[] { field }, 3);
        if (parts.Length < 3 || parts[1].Length == 0) return null;
        return parts;
    }
}
