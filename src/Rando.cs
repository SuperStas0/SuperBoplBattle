using System.Collections.Generic;
using BepInEx.Configuration;

namespace SuperBoplBattle;

public static class Rando {
    public static ConfigEntry<bool> suddenOn;
    public static ConfigEntry<double> suddenMin;
    public static ConfigEntry<double> suddenMax;
    public static ConfigEntry<bool> suddenExpose;
    public static ConfigEntry<bool> cooldownOn;
    public static ConfigEntry<double> cooldownMin;
    public static ConfigEntry<double> cooldownMax;
    public static ConfigEntry<bool> cooldownUnique;
    public static ConfigEntry<bool> amountOn;
    public static ConfigEntry<double> amountTwo;
    public static ConfigEntry<double> amountOne;
    public static ConfigEntry<bool> hideOn;
    public static ConfigEntry<double> hideChance;
    public static ConfigEntry<bool> hideUnique;
    public static ConfigEntry<bool> rerollOn;
    public static ConfigEntry<double> rerollChance;
    public static ConfigEntry<bool> jumpOn;
    public static ConfigEntry<double> jumpMin;
    public static ConfigEntry<double> jumpMax;
    public static ConfigEntry<bool> jumpsOn;
    public static ConfigEntry<double> jumpsMin;
    public static ConfigEntry<double> jumpsMax;
    public static ConfigEntry<bool> castOn;
    public static ConfigEntry<double> castMin;
    public static ConfigEntry<double> castMax;
    public static ConfigEntry<bool> projScaleOn;
    public static ConfigEntry<double> projScaleMin;
    public static ConfigEntry<double> projScaleMax;
    public static ConfigEntry<bool> projSpeedOn;
    public static ConfigEntry<double> projSpeedMin;
    public static ConfigEntry<double> projSpeedMax;
    public static ConfigEntry<bool> playerScaleOn;
    public static ConfigEntry<double> playerScaleMin;
    public static ConfigEntry<double> playerScaleMax;
    public static ConfigEntry<bool> playerScaleUnique;
    public static ConfigEntry<bool> spawnOn;
    public static ConfigEntry<double> spawnIntervalMin;
    public static ConfigEntry<double> spawnIntervalMax;
    public static ConfigEntry<double> spawnAmountMin;
    public static ConfigEntry<double> spawnAmountMax;

    private static readonly List<ConfigEntryBase> entries = new List<ConfigEntryBase>();

    public static List<ConfigEntryBase> all {
        get {
            return entries;
        }
    }

    private static ConfigEntry<T> bind<T>(ConfigFile config, string key, T value, string description) {
        var entry = config.Bind("Randomizer", key, value, description);
        entries.Add(entry);
        return entry;
    }

    private static ConfigEntry<T> bind<T>(ConfigFile config, string key, T value, AcceptableValueBase range, string description) {
        var entry = config.Bind("Randomizer", key, value, new ConfigDescription(description, range));
        entries.Add(entry);
        return entry;
    }

    public static void init(ConfigFile config) {
        suddenOn = bind(config, "SuddenDeathOn", false, "Rolls the sudden death time every round.");
        suddenMin = bind(config, "SuddenDeathMin", 30.0, new AtLeast<double>(0.0), "Lowest rolled sudden death time in seconds.");
        suddenMax = bind(config, "SuddenDeathMax", 90.0, new AtLeast<double>(0.0), "Highest rolled sudden death time in seconds.");
        suddenExpose = bind(config, "SuddenDeathExposeTime", true, "On shows the sudden death countdown. Off shows the time passed since the round started instead.");
        cooldownOn = bind(config, "CooldownOn", false, "Rolls the cooldown multiplier every round.");
        cooldownMin = bind(config, "CooldownMinTenths", 5.0, new AtLeast<double>(0.0), "Lowest rolled cooldown multiplier in tenths.");
        cooldownMax = bind(config, "CooldownMaxTenths", 15.0, new AtLeast<double>(0.0), "Highest rolled cooldown multiplier in tenths.");
        cooldownUnique = bind(config, "CooldownUnique", false, "Off rolls one multiplier per round. On rolls one per ability slot, shared by all players.");
        amountOn = bind(config, "AbilityAmountOn", false, "Rolls the number of abilities every round, the same for all players.");
        amountTwo = bind(config, "AbilityAmountTwoChance", 20.0, new AcceptableValueRange<double>(0.0, 100.0), "Percent chance of 2 abilities. What remains after 2 and 1 abilities is the chance of 3.");
        amountOne = bind(config, "AbilityAmountOneChance", 10.0, new AcceptableValueRange<double>(0.0, 100.0), "Percent chance of 1 ability.");
        hideOn = bind(config, "HideAbilitiesOn", false, "Rolls whether abilities are hidden every round.");
        hideChance = bind(config, "HideAbilitiesChance", 50.0, new AcceptableValueRange<double>(0.0, 100.0), "Percent chance of hiding abilities.");
        hideUnique = bind(config, "HideAbilitiesUnique", false, "Off hides all ability slots or none. On rolls every ability slot, shared by all players.");
        rerollOn = bind(config, "RerollOn", false, "Rolls whether used abilities turn into other random abilities every round.");
        rerollChance = bind(config, "RerollChance", 50.0, new AcceptableValueRange<double>(0.0, 100.0), "Percent chance of randomizing abilities after use.");
        jumpOn = bind(config, "JumpHeightOn", false, "Rolls the jump height multiplier every round, the same for all players.");
        jumpMin = bind(config, "JumpHeightMinTenths", 5.0, new AtLeast<double>(0.0), "Lowest rolled jump height multiplier in tenths.");
        jumpMax = bind(config, "JumpHeightMaxTenths", 15.0, new AtLeast<double>(0.0), "Highest rolled jump height multiplier in tenths.");
        jumpsOn = bind(config, "JumpsAmountOn", false, "Rolls the jumps amount every round, the same for all players.");
        jumpsMin = bind(config, "JumpsAmountMin", 1.0, new AcceptableValueRange<double>(1.0, 3.0), "Lowest rolled jumps amount.");
        jumpsMax = bind(config, "JumpsAmountMax", 2.0, new AcceptableValueRange<double>(1.0, 3.0), "Highest rolled jumps amount.");
        castOn = bind(config, "CastTimeOn", false, "Rolls the ability cast time multiplier every round, the same for all players.");
        castMin = bind(config, "CastTimeMinTenths", 5.0, new AtLeast<double>(0.0), "Lowest rolled cast time multiplier in tenths.");
        castMax = bind(config, "CastTimeMaxTenths", 15.0, new AtLeast<double>(0.0), "Highest rolled cast time multiplier in tenths.");
        projScaleOn = bind(config, "ProjectileScaleOn", false, "Rolls the projectile scale multiplier every round, the same for all players.");
        projScaleMin = bind(config, "ProjectileScaleMinTenths", 5.0, new AtLeast<double>(0.0), "Lowest rolled projectile scale multiplier in tenths.");
        projScaleMax = bind(config, "ProjectileScaleMaxTenths", 15.0, new AtLeast<double>(0.0), "Highest rolled projectile scale multiplier in tenths.");
        projSpeedOn = bind(config, "ProjectileSpeedOn", false, "Rolls the projectile speed multiplier every round, the same for all players.");
        projSpeedMin = bind(config, "ProjectileSpeedMinTenths", 5.0, new AtLeast<double>(0.0), "Lowest rolled projectile speed multiplier in tenths.");
        projSpeedMax = bind(config, "ProjectileSpeedMaxTenths", 15.0, new AtLeast<double>(0.0), "Highest rolled projectile speed multiplier in tenths.");
        playerScaleOn = bind(config, "PlayerScaleOn", false, "Rolls the initial player size every round.");
        playerScaleMin = bind(config, "PlayerScaleMinTenths", -10.0, null, "Lowest rolled initial player size in tenths of ray hits.");
        playerScaleMax = bind(config, "PlayerScaleMaxTenths", 10.0, null, "Highest rolled initial player size in tenths of ray hits.");
        playerScaleUnique = bind(config, "PlayerScaleUnique", false, "Off rolls one size per round for all players. On rolls a size for every player.");
        spawnOn = bind(config, "NaturalSpawnOn", false, "Rolls the natural ability spawning interval and amount every round.");
        spawnIntervalMin = bind(config, "NaturalSpawnIntervalMin", 20.0, new AcceptableValueRange<double>(1.0, 120.0), "Lowest rolled seconds between natural ability spawns.");
        spawnIntervalMax = bind(config, "NaturalSpawnIntervalMax", 60.0, new AcceptableValueRange<double>(1.0, 120.0), "Highest rolled seconds between natural ability spawns.");
        spawnAmountMin = bind(config, "NaturalSpawnAmountMin", 0.0, new AcceptableValueRange<double>(0.0, 20.0), "Lowest rolled number of natural ability spawns.");
        spawnAmountMax = bind(config, "NaturalSpawnAmountMax", 5.0, new AcceptableValueRange<double>(0.0, 20.0), "Highest rolled number of natural ability spawns.");
    }

    public static void reset() {
        foreach (var entry in entries) {
            entry.BoxedValue = entry.DefaultValue;
        }
        Persist.dirty = true;
    }
}
