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
    public static ConfigEntry<bool> usesOn;
    public static ConfigEntry<int> usesMin;
    public static ConfigEntry<int> usesMax;
    public static ConfigEntry<bool> scaleOn;
    public static ConfigEntry<int> scaleMin;
    public static ConfigEntry<int> scaleMax;
    public static ConfigEntry<bool> scaleUnique;
    public static ConfigEntry<bool> hideOn;
    public static ConfigEntry<double> hideChance;
    public static ConfigEntry<bool> hideUnique;
    public static ConfigEntry<bool> rerollOn;
    public static ConfigEntry<bool> jumpOn;
    public static ConfigEntry<double> jumpMin;
    public static ConfigEntry<double> jumpMax;
    public static ConfigEntry<bool> castOn;
    public static ConfigEntry<double> castMin;
    public static ConfigEntry<double> castMax;
    public static ConfigEntry<bool> projScaleOn;
    public static ConfigEntry<double> projScaleMin;
    public static ConfigEntry<double> projScaleMax;
    public static ConfigEntry<bool> projSpeedOn;
    public static ConfigEntry<double> projSpeedMin;
    public static ConfigEntry<double> projSpeedMax;
    public static ConfigEntry<bool> gustOn;
    public static ConfigEntry<bool> dashOn;
    public static ConfigEntry<bool> engineOn;
    public static ConfigEntry<bool> blinkOn;
    public static ConfigEntry<bool> rockOn;
    public static ConfigEntry<bool> meteorOn;
    public static ConfigEntry<bool> beamOn;
    public static ConfigEntry<bool> propertiesUnique;
    public static ConfigEntry<bool> display;
    public static ConfigEntry<bool> playerScaleOn;
    public static ConfigEntry<double> playerScaleMin;
    public static ConfigEntry<double> playerScaleMax;
    public static ConfigEntry<bool> playerScaleUnique;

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
        suddenOn = bind(config, "SuddenDeathOn", false, "Local games: rolls the sudden death time every round.");
        suddenMin = bind(config, "SuddenDeathMin", 30.0, new AtLeast<double>(0.0), "Lowest rolled sudden death time in seconds.");
        suddenMax = bind(config, "SuddenDeathMax", 90.0, new AtLeast<double>(0.0), "Highest rolled sudden death time in seconds.");
        suddenExpose = bind(config, "SuddenDeathExposeTime", true, "On shows the sudden death countdown. Off shows the time passed since the round started instead.");
        cooldownOn = bind(config, "CooldownOn", false, "Local games: rolls the cooldown multiplier every round.");
        cooldownMin = bind(config, "CooldownMinTenths", 5.0, new AtLeast<double>(0.0), "Lowest rolled cooldown multiplier in tenths.");
        cooldownMax = bind(config, "CooldownMaxTenths", 15.0, new AtLeast<double>(0.0), "Highest rolled cooldown multiplier in tenths.");
        cooldownUnique = bind(config, "CooldownUnique", false, "Off rolls one multiplier per round. On rolls one per ability slot, shared by all players.");
        amountOn = bind(config, "AbilityAmountOn", false, "Local games: rolls the number of abilities every round, the same for all players.");
        amountTwo = bind(config, "AbilityAmountTwoChance", 20.0, new AcceptableValueRange<double>(0.0, 100.0), "Percent chance of 2 abilities. What remains after 2 and 1 abilities is the chance of 3.");
        amountOne = bind(config, "AbilityAmountOneChance", 10.0, new AcceptableValueRange<double>(0.0, 100.0), "Percent chance of 1 ability.");
        usesOn = bind(config, "BlackHoleUsesOn", false, "Local games: rolls the black hole uses every round, the same for all players.");
        usesMin = bind(config, "BlackHoleUseCountMin", 1, new AtLeast<int>(0), "Lowest rolled black hole uses. 0 is unlimited.");
        usesMax = bind(config, "BlackHoleUseCountMax", 0, new AtLeast<int>(0), "Highest rolled black hole uses. 0 is unlimited.");
        scaleOn = bind(config, "BlackHoleScaleOn", false, "Local games: rolls the initial black hole size.");
        scaleMin = bind(config, "BlackHoleScaleMin", -5, null, "Lowest rolled initial black hole size.");
        scaleMax = bind(config, "BlackHoleScaleMax", 5, null, "Highest rolled initial black hole size.");
        scaleUnique = bind(config, "BlackHoleScaleUnique", false, "Off rolls one size per round for all black holes. On rolls for every black hole.");
        hideOn = bind(config, "HideAbilitiesOn", false, "Local games: rolls whether abilities are hidden every round.");
        hideChance = bind(config, "HideAbilitiesChance", 50.0, new AcceptableValueRange<double>(0.0, 100.0), "Percent chance of hiding abilities.");
        hideUnique = bind(config, "HideAbilitiesUnique", false, "Off hides all ability slots or none. On rolls every ability slot, shared by all players.");
        rerollOn = bind(config, "RerollAfterUseOn", false, "Local games: a used ability turns into another random ability and starts its cooldown. Teleport and Tesla coil change after 2 uses. Banned abilities are not rolled.");
        jumpOn = bind(config, "JumpHeightOn", false, "Local games: rolls the jump height multiplier every round, the same for all players.");
        jumpMin = bind(config, "JumpHeightMinTenths", 5.0, new AtLeast<double>(0.0), "Lowest rolled jump height multiplier in tenths.");
        jumpMax = bind(config, "JumpHeightMaxTenths", 15.0, new AtLeast<double>(0.0), "Highest rolled jump height multiplier in tenths.");
        castOn = bind(config, "CastTimeOn", false, "Local games: rolls the ability cast time multiplier every round, the same for all players.");
        castMin = bind(config, "CastTimeMinTenths", 5.0, new AtLeast<double>(0.0), "Lowest rolled cast time multiplier in tenths.");
        castMax = bind(config, "CastTimeMaxTenths", 15.0, new AtLeast<double>(0.0), "Highest rolled cast time multiplier in tenths.");
        projScaleOn = bind(config, "ProjectileScaleOn", false, "Local games: rolls the projectile scale multiplier every round, the same for all players.");
        projScaleMin = bind(config, "ProjectileScaleMinTenths", 5.0, new AtLeast<double>(0.0), "Lowest rolled projectile scale multiplier in tenths.");
        projScaleMax = bind(config, "ProjectileScaleMaxTenths", 15.0, new AtLeast<double>(0.0), "Highest rolled projectile scale multiplier in tenths.");
        projSpeedOn = bind(config, "ProjectileSpeedOn", false, "Local games: rolls the projectile speed multiplier every round, the same for all players.");
        projSpeedMin = bind(config, "ProjectileSpeedMinTenths", 5.0, new AtLeast<double>(0.0), "Lowest rolled projectile speed multiplier in tenths.");
        projSpeedMax = bind(config, "ProjectileSpeedMaxTenths", 15.0, new AtLeast<double>(0.0), "Highest rolled projectile speed multiplier in tenths.");
        gustOn = bind(config, "GustOn", false, "Local games: rolls the gust power multiplier (0.5x to 2x).");
        dashOn = bind(config, "DashOn", false, "Local games: rolls the dash length and dash speed multipliers (0.5x to 2x).");
        engineOn = bind(config, "EngineOn", false, "Local games: rolls the engine power and engine lifespan multipliers (0.5x to 2x).");
        blinkOn = bind(config, "BlinkGunOn", false, "Local games: rolls the blink gun duration multiplier (0.5x to 2x).");
        rockOn = bind(config, "RockOn", false, "Local games: rolls the rock duration and rock scale multipliers (0.5x to 2x).");
        meteorOn = bind(config, "MeteorOn", false, "Local games: rolls the meteor power multiplier (0.5x to 2x).");
        beamOn = bind(config, "BeamOn", false, "Local games: rolls the beam rotation speed and beam duration multipliers (0.5x to 2x).");
        propertiesUnique = bind(config, "UniqueAbilityProperties", false, "On: ability properties are rolled again on every use. Off: rolled once per round, the same for all players.");
        display = bind(config, "DisplayRandomizations", false, "Shows the rolled multipliers in the bottom left corner at the start of every round.");
        playerScaleOn = bind(config, "PlayerScaleOn", false, "Local games: rolls the initial player size every round.");
        playerScaleMin = bind(config, "PlayerScaleMinTenths", -10.0, null, "Lowest rolled initial player size in tenths of ray hits.");
        playerScaleMax = bind(config, "PlayerScaleMaxTenths", 10.0, null, "Highest rolled initial player size in tenths of ray hits.");
        playerScaleUnique = bind(config, "PlayerScaleUnique", false, "Off rolls one size per round for all players. On rolls a size for every player.");
    }

    public static void reset() {
        foreach (var entry in entries) {
            entry.BoxedValue = entry.DefaultValue;
        }
        Persist.dirty = true;
    }
}
