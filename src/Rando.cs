using System.Collections.Generic;
using BepInEx.Configuration;

namespace SuperBoplBattle;

public static class Rando {
    public static ConfigEntry<bool> suddenOn;
    public static ConfigEntry<int> suddenMin;
    public static ConfigEntry<int> suddenMax;
    public static ConfigEntry<bool> suddenExpose;
    public static ConfigEntry<bool> cooldownOn;
    public static ConfigEntry<int> cooldownMin;
    public static ConfigEntry<int> cooldownMax;
    public static ConfigEntry<bool> cooldownUnique;
    public static ConfigEntry<bool> amountOn;
    public static ConfigEntry<int> amountTwo;
    public static ConfigEntry<int> amountOne;
    public static ConfigEntry<bool> usesOn;
    public static ConfigEntry<int> usesMin;
    public static ConfigEntry<int> usesMax;
    public static ConfigEntry<bool> scaleOn;
    public static ConfigEntry<int> scaleMin;
    public static ConfigEntry<int> scaleMax;
    public static ConfigEntry<bool> scaleUnique;
    public static ConfigEntry<bool> hideOn;
    public static ConfigEntry<int> hideChance;
    public static ConfigEntry<bool> hideUnique;
    public static ConfigEntry<bool> display;

    private static readonly List<ConfigEntryBase> entries = new List<ConfigEntryBase>();

    private static ConfigEntry<T> bind<T>(ConfigFile config, string key, T value, string description) {
        var entry = config.Bind("Randomizer", key, value, description);
        entries.Add(entry);
        return entry;
    }

    private static ConfigEntry<int> bind(ConfigFile config, string key, int value, int min, int max, string description) {
        var entry = config.Bind("Randomizer", key, value, new ConfigDescription(description, new AcceptableValueRange<int>(min, max)));
        entries.Add(entry);
        return entry;
    }

    public static void init(ConfigFile config) {
        suddenOn = bind(config, "SuddenDeathOn", false, "Local games: rolls the sudden death time every round.");
        suddenMin = bind(config, "SuddenDeathMin", 30, 0, 120, "Lowest rolled sudden death time in seconds.");
        suddenMax = bind(config, "SuddenDeathMax", 90, 0, 120, "Highest rolled sudden death time in seconds.");
        suddenExpose = bind(config, "SuddenDeathExposeTime", true, "On shows the sudden death countdown. Off shows the time passed since the round started instead.");
        cooldownOn = bind(config, "CooldownOn", false, "Local games: rolls the ability cooldown multiplier every round.");
        cooldownMin = bind(config, "CooldownMinTenths", 5, 1, 20, "Lowest rolled cooldown multiplier in tenths.");
        cooldownMax = bind(config, "CooldownMaxTenths", 15, 1, 20, "Highest rolled cooldown multiplier in tenths.");
        cooldownUnique = bind(config, "CooldownUnique", false, "Off rolls one multiplier per round. On rolls one per ability slot, shared by all players.");
        amountOn = bind(config, "AbilityAmountOn", false, "Local games: rolls the number of abilities every round, the same for all players.");
        amountTwo = bind(config, "AbilityAmountTwoChance", 20, 0, 100, "Percent chance of 2 abilities. What remains after 2 and 1 abilities is the chance of 3.");
        amountOne = bind(config, "AbilityAmountOneChance", 10, 0, 100, "Percent chance of 1 ability.");
        usesOn = bind(config, "BlackHoleUsesOn", false, "Local games: rolls the black hole uses every round, the same for all players.");
        usesMin = bind(config, "BlackHoleUsesMin", 1, 1, 6, "Lowest rolled black hole uses. 6 is unlimited.");
        usesMax = bind(config, "BlackHoleUsesMax", 6, 1, 6, "Highest rolled black hole uses. 6 is unlimited.");
        scaleOn = bind(config, "BlackHoleScaleOn", false, "Local games: rolls the initial black hole size.");
        scaleMin = bind(config, "BlackHoleScaleMin", -5, -5, 5, "Lowest rolled initial black hole size.");
        scaleMax = bind(config, "BlackHoleScaleMax", 5, -5, 5, "Highest rolled initial black hole size.");
        scaleUnique = bind(config, "BlackHoleScaleUnique", false, "Off rolls one size per round for all black holes. On rolls for every black hole.");
        hideOn = bind(config, "HideAbilitiesOn", false, "Local games: rolls whether abilities are hidden every round.");
        hideChance = bind(config, "HideAbilitiesChance", 50, 0, 100, "Percent chance of hiding abilities.");
        hideUnique = bind(config, "HideAbilitiesUnique", false, "Off hides all ability slots or none. On rolls every ability slot, shared by all players.");
        display = bind(config, "DisplayRandomizations", false, "Shows the rolled ability cooldown multiplier in the bottom left corner at the start of every round.");
    }

    public static void reset() {
        foreach (var entry in entries) {
            entry.BoxedValue = entry.DefaultValue;
        }
        Persist.dirty = true;
    }
}
