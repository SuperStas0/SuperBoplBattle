using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;

namespace SuperBoplBattle;

public static class FrozenSettings {
    private static readonly Dictionary<ConfigEntryBase, object> round = new Dictionary<ConfigEntryBase, object>();
    private static readonly HashSet<ConfigEntryBase> touched = new HashSet<ConfigEntryBase>();
    private static readonly Dictionary<ConfigEntryBase, object> held = new Dictionary<ConfigEntryBase, object>();
    private static readonly Dictionary<Type, FieldInfo> fields = new Dictionary<Type, FieldInfo>();
    private static bool watching;
    private static bool silent;
    private static int depth;

    private static bool online {
        get {
            return GameLobby.isOnlineGame && !GameLobby.isPlayingAReplay;
        }
    }

    public static void init(ConfigFile config) {
        config.SettingChanged += (sender, args) => {
            if (watching && !silent && args.ChangedSetting != null) touched.Add(args.ChangedSetting);
        };
    }

    private static void snapshot() {
        round.Clear();
        touched.Clear();
        held.Clear();
        watching = online;
        if (!watching) return;
        foreach (var pair in Plugin.config) {
            round[pair.Value] = pair.Value.BoxedValue;
        }
    }

    private static void write(ConfigEntryBase entry, object value) {
        var type = entry.GetType();
        FieldInfo field;
        if (!fields.TryGetValue(type, out field)) {
            field = AccessTools.Field(type, "_typedValue");
            fields[type] = field;
        }
        if (field == null) throw new MissingFieldException(type.Name, "_typedValue");
        field.SetValue(entry, value);
    }

    private static void freeze() {
        if (depth++ > 0 || !watching || touched.Count == 0 || !online) return;
        silent = true;
        try {
            foreach (var entry in touched) {
                object value;
                if (!round.TryGetValue(entry, out value) || Equals(entry.BoxedValue, value)) continue;
                held[entry] = entry.BoxedValue;
                write(entry, value);
            }
            if (held.ContainsKey(BannedAbilities.stored)) BannedAbilities.reload();
        }
        catch (Exception error) {
            watching = false;
            Plugin.log.LogError(error);
        }
        finally {
            silent = false;
        }
    }

    private static void thaw() {
        if (--depth > 0 || held.Count == 0) return;
        silent = true;
        try {
            foreach (var pair in held) {
                write(pair.Key, pair.Value);
            }
            if (held.ContainsKey(BannedAbilities.stored)) BannedAbilities.reload();
        }
        catch (Exception error) {
            watching = false;
            Plugin.log.LogError(error);
        }
        finally {
            held.Clear();
            silent = false;
        }
    }

    [HarmonyPatch(typeof(GameSessionHandler), "Awake")]
    public static class Start {
        [HarmonyPrefix]
        [HarmonyPriority(Priority.Last)]
        private static void prefix() {
            snapshot();
        }
    }

    [HarmonyPatch(typeof(Updater), nameof(Updater.TickSimulation))]
    public static class Tick {
        [HarmonyPrefix]
        private static void prefix() {
            freeze();
        }

        [HarmonyFinalizer]
        private static void finalizer() {
            thaw();
        }
    }
}
