using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;

namespace SuperBoplBattle;

public static class OldKeys {
    private const string oldUnlimited = "6";

    private static readonly string[][] renamed = new string[][] {
        new string[] { "Match.BlackHoleUses", "Abilities.BlackHoleUseCount" },
        new string[] { "Match.BlackHoleUseCount", "Abilities.BlackHoleUseCount" },
        new string[] { "Match.BlackHoleScale", "Abilities.BlackHoleScale" },
        new string[] { "Randomizer.BlackHoleUsesOn", "Abilities.BlackHoleUseCountRandom" },
        new string[] { "Randomizer.BlackHoleUsesMin", "Abilities.BlackHoleUseCountMin" },
        new string[] { "Randomizer.BlackHoleUsesMax", "Abilities.BlackHoleUseCountMax" },
        new string[] { "Randomizer.BlackHoleUseCountMin", "Abilities.BlackHoleUseCountMin" },
        new string[] { "Randomizer.BlackHoleUseCountMax", "Abilities.BlackHoleUseCountMax" },
        new string[] { "Randomizer.BlackHoleScaleOn", "Abilities.BlackHoleScaleRandom" },
        new string[] { "Randomizer.BlackHoleScaleMin", "Abilities.BlackHoleScaleMin" },
        new string[] { "Randomizer.BlackHoleScaleMax", "Abilities.BlackHoleScaleMax" },
        new string[] { "Randomizer.BlackHoleScaleUnique", "Abilities.BlackHoleScaleUnique" },
        new string[] { "Randomizer.GustOn", "Abilities.GustPowerRandom" },
        new string[] { "Randomizer.DashOn", "Abilities.DashLengthRandom", "Abilities.DashSpeedRandom" },
        new string[] { "Randomizer.EngineOn", "Abilities.EnginePowerRandom", "Abilities.EngineLifespanRandom" },
        new string[] { "Randomizer.BlinkGunOn", "Abilities.BlinkGunDurationRandom" },
        new string[] { "Randomizer.RockOn", "Abilities.RockDurationRandom", "Abilities.RockScaleRandom" },
        new string[] { "Randomizer.MeteorOn", "Abilities.MeteorPowerRandom" },
        new string[] { "Randomizer.BeamOn", "Abilities.BeamRotationSpeedRandom", "Abilities.BeamDurationRandom" },
        new string[] { "Randomizer.UniqueAbilityProperties", "Abilities.UniqueProperties" },
        new string[] { "Randomizer.RerollAfterUseOn", "Match.RerollAfterUse" },
        new string[] { "Randomizer.DisplayRandomizations", "Features.DisplayRandomizations" },
        new string[] { "Features.FairDraw", "Match.FairDraw" },
        new string[] { "Match.NaturalAbilitySpawning", "Match.NaturalSpawnAmount" }
    };

    private static readonly HashSet<string> oldUses = new HashSet<string> { "Match.BlackHoleUses", "Randomizer.BlackHoleUsesMin", "Randomizer.BlackHoleUsesMax" };

    private static string convert(string key, string value) {
        if (key == "Match.NaturalAbilitySpawning") return value.Trim().ToLowerInvariant() == "false" ? "0" : "3";
        return oldUses.Contains(key) && value.Trim() == oldUnlimited ? Round.unlimited.ToString() : value;
    }

    private static ConfigDefinition definition(string key) {
        var split = key.IndexOf('.');
        return new ConfigDefinition(key.Substring(0, split), key.Substring(split + 1));
    }

    public static void migrate(ConfigFile config) {
        var orphans = Traverse.Create(config).Property("OrphanedEntries").GetValue<Dictionary<ConfigDefinition, string>>();
        if (orphans == null) return;
        foreach (var item in renamed) {
            var old = definition(item[0]);
            string value;
            if (!orphans.TryGetValue(old, out value)) continue;
            orphans.Remove(old);
            for (var i = 1; i < item.Length; i++) {
                var current = definition(item[i]);
                if (!config.ContainsKey(current)) continue;
                try {
                    config[current].SetSerializedValue(convert(item[0], value));
                }
                catch (System.Exception error) {
                    Plugin.log.LogWarning("Old value " + item[0] + " skipped: " + error.Message);
                }
            }
        }
    }

    public static string presetItem(string key, string value) {
        foreach (var item in renamed) {
            if (key != item[0]) continue;
            var parts = new List<string>();
            for (var i = 1; i < item.Length; i++) {
                parts.Add(item[i] + "=" + convert(key, value));
            }
            return string.Join(";", parts);
        }
        return key + "=" + value;
    }
}
