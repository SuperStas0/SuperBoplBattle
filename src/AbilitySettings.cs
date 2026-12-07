using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

public class PropertySetting {
    public string ability;
    public string label;
    public string title;
    public string helpKey;
    public bool higherBetter;
    public bool cooldown;
    public bool cast;
    public ConfigEntry<double> tenths;
    public ConfigEntry<bool> random;
    public ConfigEntry<double> min;
    public ConfigEntry<double> max;
    public bool rolledOn;
    public double rolled = 1.0;

    public bool perRound {
        get {
            return cooldown || cast;
        }
    }
}

public class AbilityInfo {
    public string name;
    public readonly List<PropertySetting> properties = new List<PropertySetting>();
    public PropertySetting cooldown;
    public PropertySetting cast;
}

public static class AbilitySettings {
    private const string section = "Abilities";

    public static readonly string[] vanilla = new string[] {
        "Dash", "Grenade", "Bow", "Engine", "Blink gun", "Gust", "Growth ray", "Rock", "Missile", "Spike",
        "Time stop", "Smoke", "Platform", "Revival", "Roll", "Shrink ray", "Black hole", "Invisibility", "Meteor", "Throw",
        "Push", "Tesla coil", "Mine", "Teleport", "Drill", "Grappling hook", "Beam", "Duplicator", "Magnet gun"
    };

    public static ConfigEntry<int> holeUses;
    public static ConfigEntry<bool> holeUsesRandom;
    public static ConfigEntry<int> holeUsesMin;
    public static ConfigEntry<int> holeUsesMax;
    public static ConfigEntry<int> holeScale;
    public static ConfigEntry<bool> holeScaleRandom;
    public static ConfigEntry<int> holeScaleMin;
    public static ConfigEntry<int> holeScaleMax;
    public static ConfigEntry<bool> holeScaleUnique;
    public static ConfigEntry<bool> uniqueProperties;

    public static readonly PropertySetting[] specific = new PropertySetting[11];
    public static readonly List<PropertySetting> settings = new List<PropertySetting>();

    private class Named {
        public string name;
    }

    private static readonly Dictionary<string, AbilityInfo> infos = new Dictionary<string, AbilityInfo>();
    private static readonly List<ConfigEntryBase> entries = new List<ConfigEntryBase>();
    private static readonly ConditionalWeakTable<AbilityMonoBehaviour, Named> names = new ConditionalWeakTable<AbilityMonoBehaviour, Named>();
    private static readonly Dictionary<string, double> baseCooldowns = new Dictionary<string, double>();
    private static readonly Dictionary<string, double> baseCasts = new Dictionary<string, double>();
    private static readonly Dictionary<string, string[]> windups = new Dictionary<string, string[]> {
        { "Beam", new string[] { "enterFrame1", "enter" } },
        { "BlackHoleClap", new string[] { "enter" } },
        { "BowTransform", new string[] { "transform" } },
        { "CastSpell", new string[] { "idleToFall", "castSpell" } },
        { "ControlPlatform", new string[] { "grabGround" } },
        { "Drill", new string[] { "enter" } },
        { "MachoClap", new string[] { "enterClap" } },
        { "Machoman", new string[] { "transform" } },
        { "MachoThrow2", new string[] { "enter" } },
        { "MagnetGun", new string[] { "enter" } },
        { "MeteorSmash", new string[] { "gEnter" } },
        { "PlantObjectOnPlatform", new string[] { "cast" } },
        { "PlatformTransform", new string[] { "Anticipation" } },
        { "QuickSpell", new string[] { "castAir" } },
        { "RocketEngine", new string[] { "start" } },
        { "SparkShot", new string[] { "enter" } },
        { "Spike", new string[] { "cast" } },
        { "ThrowFireball", new string[] { "enterAir" } },
        { "ThrowItem", new string[] { "gEnter" } },
        { "ThrowItem2", new string[] { "gEnter" } },
        { "UseOrb", new string[] { "enter" } }
    };
    private static readonly AccessTools.FieldRef<CastSpell, Fix> castTime = AccessTools.FieldRefAccess<CastSpell, Fix>("castTime");
    private static readonly FieldInfo frameDuration = AccessTools.Field(typeof(SpriteFrame), "frameDuration");
    private const double ticksPerSecond = 60.0;
    private static readonly AccessTools.FieldRef<Ability, Fix> abilityCooldown = AccessTools.FieldRefAccess<Ability, Fix>("Cooldown");
    private static readonly AccessTools.FieldRef<InstantAbility, Fix> instantCooldown = AccessTools.FieldRefAccess<InstantAbility, Fix>("cooldown");

    public static List<ConfigEntryBase> all {
        get {
            return entries;
        }
    }

    private static ConfigEntry<T> bind<T>(ConfigFile config, string key, T value, AcceptableValueBase range, string description) {
        var entry = config.Bind(section, key, value, new ConfigDescription(description, range));
        entries.Add(entry);
        return entry;
    }

    private static string id(string name) {
        var result = "";
        foreach (var word in name.Split(' ')) {
            if (word.Length > 0) result += char.ToUpperInvariant(word[0]) + word.Substring(1);
        }
        return result;
    }

    private static PropertySetting property(ConfigFile config, string ability, string label, string key, bool higherBetter, bool cooldown, bool cast, double low, double high, string text) {
        var setting = new PropertySetting();
        setting.ability = ability;
        setting.label = label;
        setting.title = ability + " " + label.ToLowerInvariant();
        setting.helpKey = cooldown ? "Ability cooldown" : cast ? "Ability cast time" : setting.title;
        setting.higherBetter = higherBetter;
        setting.cooldown = cooldown;
        setting.cast = cast;
        setting.tenths = bind(config, key + "Tenths", 10.0, new AtLeast<double>(0.0), "Local games: " + text + " multiplier in tenths. 10 is 1x.");
        setting.random = bind(config, key + "Random", false, null, "Local games: rolls the " + text + " multiplier every round.");
        setting.min = bind(config, key + "MinTenths", low, new AtLeast<double>(0.0), "Lowest rolled " + text + " multiplier in tenths.");
        setting.max = bind(config, key + "MaxTenths", high, new AtLeast<double>(0.0), "Highest rolled " + text + " multiplier in tenths.");
        settings.Add(setting);
        AbilityInfo info;
        if (!infos.TryGetValue(ability, out info)) {
            info = new AbilityInfo();
            info.name = ability;
            infos[ability] = info;
        }
        if (cooldown) info.cooldown = setting;
        else if (cast) info.cast = setting;
        else info.properties.Add(setting);
        return setting;
    }

    private static void define(ConfigFile config, AbilityProperty value, string ability, string label, string key, bool higherBetter, string text) {
        specific[(int)value] = property(config, ability, label, key, higherBetter, false, false, 5.0, 20.0, text);
    }

    public static void init(ConfigFile config) {
        holeUses = bind(config, "BlackHoleUseCount", 1, new AtLeast<int>(0), "Local games: black hole casts per round. 0 is unlimited.");
        holeUsesRandom = bind(config, "BlackHoleUseCountRandom", false, null, "Local games: rolls the black hole uses every round, the same for all players.");
        holeUsesMin = bind(config, "BlackHoleUseCountMin", 1, new AtLeast<int>(0), "Lowest rolled black hole uses. 0 is unlimited.");
        holeUsesMax = bind(config, "BlackHoleUseCountMax", 0, new AtLeast<int>(0), "Highest rolled black hole uses. 0 is unlimited.");
        holeScale = bind(config, "BlackHoleScale", 0, null, "Local games: initial black hole size in growth ray steps. 0 is the smallest black hole, -1 the smallest white hole.");
        holeScaleRandom = bind(config, "BlackHoleScaleRandom", false, null, "Local games: rolls the initial black hole size.");
        holeScaleMin = bind(config, "BlackHoleScaleMin", -5, null, "Lowest rolled initial black hole size.");
        holeScaleMax = bind(config, "BlackHoleScaleMax", 5, null, "Highest rolled initial black hole size.");
        holeScaleUnique = bind(config, "BlackHoleScaleUnique", false, null, "Off rolls one size per round for all black holes. On rolls for every black hole.");
        uniqueProperties = bind(config, "UniqueProperties", false, null, "On: randomized ability properties are rolled again on every use. Off: rolled once per round, the same for all players. Cooldowns and cast times are always rolled once per round.");
        define(config, AbilityProperty.GustPower, "Gust", "Power", "GustPower", true, "gust power");
        define(config, AbilityProperty.DashLength, "Dash", "Length", "DashLength", true, "dash length");
        define(config, AbilityProperty.DashSpeed, "Dash", "Speed", "DashSpeed", true, "dash speed");
        define(config, AbilityProperty.EnginePower, "Engine", "Power", "EnginePower", true, "engine power");
        define(config, AbilityProperty.EngineLifespan, "Engine", "Lifespan", "EngineLifespan", true, "engine lifespan");
        define(config, AbilityProperty.BlinkDuration, "Blink gun", "Duration", "BlinkGunDuration", true, "blink gun duration");
        define(config, AbilityProperty.RockDuration, "Rock", "Duration", "RockDuration", false, "rock duration");
        define(config, AbilityProperty.RockScale, "Rock", "Scale", "RockScale", true, "rock scale");
        define(config, AbilityProperty.MeteorPower, "Meteor", "Power", "MeteorPower", true, "meteor power");
        define(config, AbilityProperty.BeamSpeed, "Beam", "Rotation speed", "BeamRotationSpeed", true, "beam rotation speed");
        define(config, AbilityProperty.BeamDuration, "Beam", "Duration", "BeamDuration", true, "beam duration");
        foreach (var name in vanilla) {
            property(config, name, "Cast time", id(name) + "CastTime", false, false, true, 5.0, 15.0, name.ToLowerInvariant() + " cast time");
            property(config, name, "Cooldown", id(name) + "Cooldown", false, true, false, 5.0, 15.0, name.ToLowerInvariant() + " cooldown");
        }
    }

    public static AbilityInfo find(string name) {
        AbilityInfo info;
        return name != null && infos.TryGetValue(name, out info) ? info : null;
    }

    public static string nameOf(AbilityMonoBehaviour ability) {
        Named named;
        if (names.TryGetValue(ability, out named)) return named.name;
        named = new Named();
        var prefab = ability.gameObject.name;
        if (prefab.EndsWith("(Clone)")) prefab = prefab.Substring(0, prefab.Length - 7);
        if (SteamManager.instance != null && SteamManager.instance.abilityIcons != null) {
            foreach (var entry in SteamManager.instance.abilityIcons.sprites) {
                if (entry.associatedGameObject == null || entry.associatedGameObject.name != prefab) continue;
                named.name = entry.name;
                break;
            }
        }
        names.Add(ability, named);
        return named.name;
    }

    private static GameObject prefabOf(string name) {
        if (SteamManager.instance == null || SteamManager.instance.abilityIcons == null) return null;
        foreach (var entry in SteamManager.instance.abilityIcons.sprites) {
            if (entry.name == name && entry.associatedGameObject != null) return entry.associatedGameObject;
        }
        return null;
    }

    public static double baseCooldown(string name) {
        double value;
        if (baseCooldowns.TryGetValue(name, out value)) return value;
        var prefab = prefabOf(name);
        if (prefab == null) return -1.0;
        var ability = prefab.GetComponent<AbilityMonoBehaviour>();
        var timed = ability as Ability;
        var instant = ability as InstantAbility;
        if (timed != null) value = (float)abilityCooldown(timed);
        else if (instant != null) value = (float)instantCooldown(instant);
        else return -1.0;
        baseCooldowns[name] = value;
        return value;
    }

    public static double baseCast(string name) {
        double value;
        if (baseCasts.TryGetValue(name, out value)) return value;
        var prefab = prefabOf(name);
        if (prefab == null) return -1.0;
        value = 0.0;
        foreach (var component in prefab.GetComponents<MonoBehaviour>()) {
            if (component == null) continue;
            var type = component.GetType().Name;
            string[] animations;
            if (!windups.TryGetValue(type, out animations)) continue;
            var data = Traverse.Create(component).Field(type == "RocketEngine" ? "FireData" : "animData").GetValue() as AnimationData;
            value = seconds(data, animations);
            var spell = component as CastSpell;
            if (spell != null) value += (float)castTime(spell);
            break;
        }
        baseCasts[name] = value;
        return value;
    }

    private static double seconds(AnimationData data, string[] animations) {
        if (data == null) return 0.0;
        var list = Traverse.Create(data).Field("animations").GetValue() as Array;
        if (list == null) return 0.0;
        var ticks = 0;
        foreach (var animation in list) {
            var item = Traverse.Create(animation);
            if (Array.IndexOf(animations, item.Field("name").GetValue<string>()) < 0) continue;
            var frames = item.Field("animation").GetValue() as Array;
            if (frames == null) continue;
            foreach (var frame in frames) {
                ticks += Math.Abs((int)frameDuration.GetValue(frame));
            }
        }
        return ticks / ticksPerSecond;
    }

    public static void reset() {
        foreach (var entry in entries) {
            entry.BoxedValue = entry.DefaultValue;
        }
        Persist.dirty = true;
    }
}
