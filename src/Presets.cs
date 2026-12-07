using System.Collections.Generic;
using System.Text;
using BepInEx.Configuration;

namespace SuperBoplBattle;

public static class Presets {
    public const int slots = 10;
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
    private static readonly string[] defaults = new string[] {
        "Competitive|MRB|Match.HideAbilities=true;Match.GuaranteeOffensiveWeapon=true;Match.NaturalAbilitySpawning=false;Match.RandomMirroring=true;Match.BlackHoleUseCount=1;Match.BlackHoleScale=0;Match.AbilityCooldownTenths=10;Match.CastTimeTenths=10;Match.PlayerScaleTenths=0;Match.SuddenDeathSeconds=-2;Match.NumberOfAbilities=3;Randomizer.SuddenDeathOn=true;Randomizer.SuddenDeathMin=15;Randomizer.SuddenDeathMax=60;Randomizer.SuddenDeathExposeTime=true;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=3;Randomizer.CooldownMaxTenths=13;Randomizer.CooldownUnique=true;Randomizer.AbilityAmountOn=true;Randomizer.AbilityAmountTwoChance=20;Randomizer.AbilityAmountOneChance=10;Randomizer.BlackHoleUsesOn=true;Randomizer.BlackHoleUseCountMin=1;Randomizer.BlackHoleUseCountMax=3;Randomizer.BlackHoleScaleOn=true;Randomizer.BlackHoleScaleMin=-5;Randomizer.BlackHoleScaleMax=2;Randomizer.BlackHoleScaleUnique=true;Randomizer.HideAbilitiesOn=true;Randomizer.HideAbilitiesChance=20;Randomizer.HideAbilitiesUnique=true;Randomizer.RerollAfterUseOn=false;Randomizer.JumpHeightOn=false;Randomizer.JumpHeightMinTenths=5;Randomizer.JumpHeightMaxTenths=15;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=3;Randomizer.CastTimeMaxTenths=13;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileScaleMinTenths=3;Randomizer.ProjectileScaleMaxTenths=18;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=3;Randomizer.ProjectileSpeedMaxTenths=18;Randomizer.GustOn=true;Randomizer.DashOn=true;Randomizer.EngineOn=true;Randomizer.BlinkGunOn=true;Randomizer.RockOn=true;Randomizer.MeteorOn=true;Randomizer.BeamOn=true;Randomizer.UniqueAbilityProperties=true;Randomizer.DisplayRandomizations=true;Randomizer.PlayerScaleOn=true;Randomizer.PlayerScaleMinTenths=-5;Randomizer.PlayerScaleMaxTenths=5;Randomizer.PlayerScaleUnique=false;Abilities.Banned=Grappling hook,Growth ray,Invisibility,Platform,Push,Revival,Shrink ray,Time stop",
        "Relaxed|MRB|Match.HideAbilities=false;Match.GuaranteeOffensiveWeapon=true;Match.NaturalAbilitySpawning=true;Match.RandomMirroring=false;Match.BlackHoleUseCount=1;Match.BlackHoleScale=0;Match.AbilityCooldownTenths=10;Match.CastTimeTenths=10;Match.PlayerScaleTenths=0;Match.SuddenDeathSeconds=-2;Match.NumberOfAbilities=3;Randomizer.SuddenDeathOn=true;Randomizer.SuddenDeathMin=30;Randomizer.SuddenDeathMax=90;Randomizer.SuddenDeathExposeTime=true;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=3;Randomizer.CooldownMaxTenths=10;Randomizer.CooldownUnique=true;Randomizer.AbilityAmountOn=false;Randomizer.AbilityAmountTwoChance=20;Randomizer.AbilityAmountOneChance=10;Randomizer.BlackHoleUsesOn=true;Randomizer.BlackHoleUseCountMin=1;Randomizer.BlackHoleUseCountMax=5;Randomizer.BlackHoleScaleOn=true;Randomizer.BlackHoleScaleMin=-3;Randomizer.BlackHoleScaleMax=0;Randomizer.BlackHoleScaleUnique=true;Randomizer.HideAbilitiesOn=false;Randomizer.HideAbilitiesChance=50;Randomizer.HideAbilitiesUnique=false;Randomizer.RerollAfterUseOn=false;Randomizer.JumpHeightOn=false;Randomizer.JumpHeightMinTenths=5;Randomizer.JumpHeightMaxTenths=15;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=2;Randomizer.CastTimeMaxTenths=10;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileScaleMinTenths=5;Randomizer.ProjectileScaleMaxTenths=15;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=5;Randomizer.ProjectileSpeedMaxTenths=15;Randomizer.GustOn=false;Randomizer.DashOn=false;Randomizer.EngineOn=false;Randomizer.BlinkGunOn=false;Randomizer.RockOn=false;Randomizer.MeteorOn=false;Randomizer.BeamOn=false;Randomizer.UniqueAbilityProperties=false;Randomizer.DisplayRandomizations=false;Randomizer.PlayerScaleOn=true;Randomizer.PlayerScaleMinTenths=-10;Randomizer.PlayerScaleMaxTenths=10;Randomizer.PlayerScaleUnique=false;Abilities.Banned=",
        "Mayhem|MRB|Match.HideAbilities=false;Match.GuaranteeOffensiveWeapon=true;Match.NaturalAbilitySpawning=true;Match.RandomMirroring=false;Match.BlackHoleUseCount=1;Match.BlackHoleScale=0;Match.AbilityCooldownTenths=5;Match.CastTimeTenths=5;Match.PlayerScaleTenths=0;Match.SuddenDeathSeconds=-2;Match.NumberOfAbilities=3;Randomizer.SuddenDeathOn=false;Randomizer.SuddenDeathMin=30;Randomizer.SuddenDeathMax=90;Randomizer.SuddenDeathExposeTime=true;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=2;Randomizer.CooldownMaxTenths=7;Randomizer.CooldownUnique=true;Randomizer.AbilityAmountOn=false;Randomizer.AbilityAmountTwoChance=20;Randomizer.AbilityAmountOneChance=10;Randomizer.BlackHoleUsesOn=false;Randomizer.BlackHoleUseCountMin=1;Randomizer.BlackHoleUseCountMax=5;Randomizer.BlackHoleScaleOn=false;Randomizer.BlackHoleScaleMin=-3;Randomizer.BlackHoleScaleMax=0;Randomizer.BlackHoleScaleUnique=true;Randomizer.HideAbilitiesOn=false;Randomizer.HideAbilitiesChance=50;Randomizer.HideAbilitiesUnique=false;Randomizer.RerollAfterUseOn=true;Randomizer.JumpHeightOn=false;Randomizer.JumpHeightMinTenths=5;Randomizer.JumpHeightMaxTenths=15;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=2;Randomizer.CastTimeMaxTenths=6;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileScaleMinTenths=13;Randomizer.ProjectileScaleMaxTenths=20;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=12;Randomizer.ProjectileSpeedMaxTenths=18;Randomizer.GustOn=false;Randomizer.DashOn=false;Randomizer.EngineOn=false;Randomizer.BlinkGunOn=false;Randomizer.RockOn=false;Randomizer.MeteorOn=false;Randomizer.BeamOn=false;Randomizer.UniqueAbilityProperties=false;Randomizer.DisplayRandomizations=true;Randomizer.PlayerScaleOn=false;Randomizer.PlayerScaleMinTenths=-10;Randomizer.PlayerScaleMaxTenths=10;Randomizer.PlayerScaleUnique=false;Abilities.Banned=Beam,Black hole,Drill,Engine,Grappling hook,Gust,Invisibility,Magnet gun,Platform,Push,Revival,Rock,Roll,Smoke,Spike,Teleport,Tesla coil,Throw,Time stop",
        "Secrets|MRB|Match.HideAbilities=true;Match.GuaranteeOffensiveWeapon=true;Match.NaturalAbilitySpawning=true;Match.RandomMirroring=false;Match.BlackHoleUseCount=1;Match.BlackHoleScale=0;Match.AbilityCooldownTenths=15;Match.CastTimeTenths=13;Match.PlayerScaleTenths=0;Match.SuddenDeathSeconds=-2;Match.NumberOfAbilities=3;Randomizer.SuddenDeathOn=true;Randomizer.SuddenDeathMin=60;Randomizer.SuddenDeathMax=120;Randomizer.SuddenDeathExposeTime=false;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=12;Randomizer.CooldownMaxTenths=20;Randomizer.CooldownUnique=true;Randomizer.AbilityAmountOn=false;Randomizer.AbilityAmountTwoChance=20;Randomizer.AbilityAmountOneChance=10;Randomizer.BlackHoleUsesOn=false;Randomizer.BlackHoleUseCountMin=1;Randomizer.BlackHoleUseCountMax=5;Randomizer.BlackHoleScaleOn=false;Randomizer.BlackHoleScaleMin=-3;Randomizer.BlackHoleScaleMax=0;Randomizer.BlackHoleScaleUnique=true;Randomizer.HideAbilitiesOn=false;Randomizer.HideAbilitiesChance=50;Randomizer.HideAbilitiesUnique=false;Randomizer.RerollAfterUseOn=true;Randomizer.JumpHeightOn=false;Randomizer.JumpHeightMinTenths=5;Randomizer.JumpHeightMaxTenths=15;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=10;Randomizer.CastTimeMaxTenths=16;Randomizer.ProjectileScaleOn=false;Randomizer.ProjectileScaleMinTenths=5;Randomizer.ProjectileScaleMaxTenths=15;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=6;Randomizer.ProjectileSpeedMaxTenths=10;Randomizer.GustOn=false;Randomizer.DashOn=false;Randomizer.EngineOn=false;Randomizer.BlinkGunOn=false;Randomizer.RockOn=false;Randomizer.MeteorOn=false;Randomizer.BeamOn=false;Randomizer.UniqueAbilityProperties=false;Randomizer.DisplayRandomizations=false;Randomizer.PlayerScaleOn=false;Randomizer.PlayerScaleMinTenths=-10;Randomizer.PlayerScaleMaxTenths=10;Randomizer.PlayerScaleUnique=false;Abilities.Banned=",
        "Chaos|MRB|Match.HideAbilities=false;Match.GuaranteeOffensiveWeapon=true;Match.NaturalAbilitySpawning=true;Match.RandomMirroring=false;Match.BlackHoleUseCount=1;Match.BlackHoleScale=0;Match.AbilityCooldownTenths=10;Match.CastTimeTenths=10;Match.PlayerScaleTenths=0;Match.SuddenDeathSeconds=-2;Match.NumberOfAbilities=3;Randomizer.SuddenDeathOn=true;Randomizer.SuddenDeathMin=10;Randomizer.SuddenDeathMax=120;Randomizer.SuddenDeathExposeTime=true;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=1;Randomizer.CooldownMaxTenths=20;Randomizer.CooldownUnique=true;Randomizer.AbilityAmountOn=true;Randomizer.AbilityAmountTwoChance=15;Randomizer.AbilityAmountOneChance=15;Randomizer.BlackHoleUsesOn=true;Randomizer.BlackHoleUseCountMin=1;Randomizer.BlackHoleUseCountMax=0;Randomizer.BlackHoleScaleOn=true;Randomizer.BlackHoleScaleMin=-5;Randomizer.BlackHoleScaleMax=5;Randomizer.BlackHoleScaleUnique=true;Randomizer.HideAbilitiesOn=true;Randomizer.HideAbilitiesChance=33;Randomizer.HideAbilitiesUnique=true;Randomizer.RerollAfterUseOn=true;Randomizer.JumpHeightOn=true;Randomizer.JumpHeightMinTenths=3;Randomizer.JumpHeightMaxTenths=20;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=0;Randomizer.CastTimeMaxTenths=20;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileScaleMinTenths=2;Randomizer.ProjectileScaleMaxTenths=20;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=2;Randomizer.ProjectileSpeedMaxTenths=20;Randomizer.GustOn=true;Randomizer.DashOn=true;Randomizer.EngineOn=true;Randomizer.BlinkGunOn=true;Randomizer.RockOn=true;Randomizer.MeteorOn=true;Randomizer.BeamOn=true;Randomizer.UniqueAbilityProperties=true;Randomizer.DisplayRandomizations=true;Randomizer.PlayerScaleOn=true;Randomizer.PlayerScaleMinTenths=-15;Randomizer.PlayerScaleMaxTenths=20;Randomizer.PlayerScaleUnique=true;Abilities.Banned="
    };

    private static readonly string[] previous = new string[] {
        null,
        null,
        "Explosions|MRB|Match.HideAbilities=false;Match.GuaranteeOffensiveWeapon=true;Match.NaturalAbilitySpawning=true;Match.RandomMirroring=false;Match.BlackHoleUses=1;Match.BlackHoleScale=0;Match.AbilityCooldownTenths=5;Match.CastTimeTenths=5;Match.PlayerScaleTenths=0;Match.SuddenDeathSeconds=-2;Match.NumberOfAbilities=3;Randomizer.SuddenDeathOn=false;Randomizer.SuddenDeathMin=30;Randomizer.SuddenDeathMax=90;Randomizer.SuddenDeathExposeTime=true;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=2;Randomizer.CooldownMaxTenths=7;Randomizer.CooldownUnique=true;Randomizer.AbilityAmountOn=false;Randomizer.AbilityAmountTwoChance=20;Randomizer.AbilityAmountOneChance=10;Randomizer.BlackHoleUsesOn=false;Randomizer.BlackHoleUsesMin=1;Randomizer.BlackHoleUsesMax=5;Randomizer.BlackHoleScaleOn=false;Randomizer.BlackHoleScaleMin=-3;Randomizer.BlackHoleScaleMax=0;Randomizer.BlackHoleScaleUnique=true;Randomizer.HideAbilitiesOn=false;Randomizer.HideAbilitiesChance=50;Randomizer.HideAbilitiesUnique=false;Randomizer.RerollAfterUseOn=true;Randomizer.JumpHeightOn=false;Randomizer.JumpHeightMinTenths=5;Randomizer.JumpHeightMaxTenths=15;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=2;Randomizer.CastTimeMaxTenths=6;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileScaleMinTenths=13;Randomizer.ProjectileScaleMaxTenths=20;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=12;Randomizer.ProjectileSpeedMaxTenths=18;Randomizer.GustOn=false;Randomizer.DashOn=false;Randomizer.EngineOn=false;Randomizer.BlinkGunOn=false;Randomizer.RockOn=false;Randomizer.MeteorOn=false;Randomizer.BeamOn=false;Randomizer.UniqueAbilityProperties=false;Randomizer.DisplayRandomizations=true;Randomizer.PlayerScaleOn=false;Randomizer.PlayerScaleMinTenths=-10;Randomizer.PlayerScaleMaxTenths=10;Randomizer.PlayerScaleUnique=false;Abilities.Banned=Beam,Black hole,Drill,Duplicator,Engine,Grappling hook,Gust,Invisibility,Magnet gun,Platform,Push,Revival,Rock,Roll,Smoke,Spike,Teleport,Tesla coil,Throw,Time stop",
        null,
        "Chaos|MRB|Match.HideAbilities=false;Match.GuaranteeOffensiveWeapon=true;Match.NaturalAbilitySpawning=true;Match.RandomMirroring=false;Match.BlackHoleUses=1;Match.BlackHoleScale=0;Match.AbilityCooldownTenths=10;Match.CastTimeTenths=10;Match.PlayerScaleTenths=0;Match.SuddenDeathSeconds=-2;Match.NumberOfAbilities=3;Randomizer.SuddenDeathOn=true;Randomizer.SuddenDeathMin=10;Randomizer.SuddenDeathMax=120;Randomizer.SuddenDeathExposeTime=true;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=1;Randomizer.CooldownMaxTenths=20;Randomizer.CooldownUnique=true;Randomizer.AbilityAmountOn=true;Randomizer.AbilityAmountTwoChance=15;Randomizer.AbilityAmountOneChance=15;Randomizer.BlackHoleUsesOn=true;Randomizer.BlackHoleUsesMin=1;Randomizer.BlackHoleUsesMax=6;Randomizer.BlackHoleScaleOn=true;Randomizer.BlackHoleScaleMin=-5;Randomizer.BlackHoleScaleMax=5;Randomizer.BlackHoleScaleUnique=true;Randomizer.HideAbilitiesOn=true;Randomizer.HideAbilitiesChance=50;Randomizer.HideAbilitiesUnique=true;Randomizer.RerollAfterUseOn=true;Randomizer.JumpHeightOn=true;Randomizer.JumpHeightMinTenths=3;Randomizer.JumpHeightMaxTenths=20;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=0;Randomizer.CastTimeMaxTenths=20;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileScaleMinTenths=2;Randomizer.ProjectileScaleMaxTenths=20;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=2;Randomizer.ProjectileSpeedMaxTenths=20;Randomizer.GustOn=true;Randomizer.DashOn=true;Randomizer.EngineOn=true;Randomizer.BlinkGunOn=true;Randomizer.RockOn=true;Randomizer.MeteorOn=true;Randomizer.BeamOn=true;Randomizer.UniqueAbilityProperties=true;Randomizer.DisplayRandomizations=true;Randomizer.PlayerScaleOn=true;Randomizer.PlayerScaleMinTenths=-15;Randomizer.PlayerScaleMaxTenths=20;Randomizer.PlayerScaleUnique=true;Abilities.Banned="
    };

    public static void init(ConfigFile config) {
        for (var i = 0; i < slots; i++) {
            stored[i] = config.Bind("Presets", "Slot" + (i + 1), i < defaults.Length ? defaults[i] : "", "Saved preset. Written by the presets popup of the settings menu.");
            var migrated = migrate(stored[i].Value);
            if (migrated != stored[i].Value) stored[i].Value = migrated;
            if (builtIn(i) && (fields(i) == null || stored[i].Value == migrate(previous[i]))) stored[i].Value = defaults[i];
        }
    }

    private static string migrate(string text) {
        if (string.IsNullOrEmpty(text)) return text;
        var parts = text.Split(new char[] { field }, 3);
        if (parts.Length < 3) return text;
        var items = parts[2].Split(pair);
        for (var i = 0; i < items.Length; i++) {
            var split = items[i].IndexOf(equal);
            if (split > 0) items[i] = OldKeys.presetItem(items[i].Substring(0, split), items[i].Substring(split + 1));
        }
        return parts[0] + field + parts[1] + field + string.Join(pair.ToString(), items);
    }

    public static bool builtIn(int slot) {
        return slot >= 0 && slot < defaults.Length;
    }

    public static bool modified(int slot) {
        return builtIn(slot) && stored[slot].Value != defaults[slot];
    }

    public static bool empty(int slot) {
        return fields(slot) == null;
    }

    public static string defaultName(int slot) {
        return builtIn(slot) ? defaults[slot].Substring(0, defaults[slot].IndexOf(field)) : "Slot " + (slot - defaults.Length + 1);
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

    public static void reset(int slot) {
        if (!builtIn(slot)) return;
        stored[slot].Value = defaults[slot];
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
