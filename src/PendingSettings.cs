using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;

namespace SuperBoplBattle;

public static class PendingSettings {
    private class Change {
        public object round;
        public object value;
    }

    private const string kept = "Presets";

    private static readonly Dictionary<ConfigEntryBase, Change> changes = new Dictionary<ConfigEntryBase, Change>();
    private static readonly Dictionary<ConfigEntryBase, object> opened = new Dictionary<ConfigEntryBase, object>();
    private static int roundAbilities = -1;
    private static int abilities = -1;

    public static bool waiting {
        get {
            return changes.Count > 0 || abilities >= 0;
        }
    }

    public static void open() {
        var settings = Settings.Get();
        if (abilities < 0 && settings != null) roundAbilities = RandomAmountGetter.stored(settings);
        foreach (var pair in changes) {
            pair.Key.BoxedValue = pair.Value.value;
        }
        if (abilities >= 0 && settings != null) settings.NumberOfAbilities = abilities;
        opened.Clear();
        foreach (var pair in Plugin.config) {
            if (pair.Key.Section == kept) continue;
            Change change;
            opened[pair.Value] = changes.TryGetValue(pair.Value, out change) ? change.round : pair.Value.BoxedValue;
        }
    }

    public static void close() {
        foreach (var pair in opened) {
            var current = pair.Key.BoxedValue;
            if (Equals(current, pair.Value)) {
                changes.Remove(pair.Key);
                continue;
            }
            changes[pair.Key] = new Change { round = pair.Value, value = current };
            pair.Key.BoxedValue = pair.Value;
        }
        opened.Clear();
        var settings = Settings.Get();
        if (settings == null || roundAbilities < 0) return;
        var stored = RandomAmountGetter.stored(settings);
        if (stored == roundAbilities) abilities = -1;
        else {
            abilities = stored;
            settings.NumberOfAbilities = roundAbilities;
            Persist.dirty = true;
        }
    }

    public static object latest(ConfigEntryBase entry) {
        Change change;
        return changes.TryGetValue(entry, out change) ? change.value : entry.BoxedValue;
    }

    public static void apply() {
        foreach (var pair in changes) {
            pair.Key.BoxedValue = pair.Value.value;
        }
        changes.Clear();
        var settings = Settings.Get();
        if (abilities >= 0 && settings != null) {
            settings.NumberOfAbilities = abilities;
            Persist.dirty = true;
        }
        abilities = -1;
    }

    [HarmonyPatch(typeof(GameSessionHandler), "Awake")]
    public static class NextRound {
        [HarmonyPrefix]
        private static void prefix() {
            if (waiting) apply();
        }
    }
}
