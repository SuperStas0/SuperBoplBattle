using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using TMPro;
using UnityEngine;

namespace SuperBoplBattle;

public enum EntryKind {
    Bars,
    Toggle,
    Choice,
    Stepper,
    Track,
    Range
}

public class SettingCard {
    public string title;
    public string helpKey;
    public string helpTitle;
    public string randomKey;
    public SettingsEntry random;
    public SettingsEntry[] fixedEntries;
    public SettingsEntry[] randomEntries;
    public SettingsEntry sub;
    public SettingsEntry extra;
    public Func<string> info;
    public bool wide;
}

public class SettingsEntry {
    public string label;
    public string helpKey;
    public string helpTitle;
    public EntryKind kind;
    public bool wide;
    public bool large;
    public float share = 0.4f;
    public int mark = -1;
    public string[] names;
    public int max;
    public Func<int> get;
    public Action<int> set;
    public Func<int> getHigh;
    public Action<int> setHigh;
    public int[] marks;
    public Func<bool> enabled;
    public string reason;
    public bool synced;
    public bool moddedOnly;
    public float valueMin = 0.56f;
    public TextAlignmentOptions valueAlign = TextAlignmentOptions.MidlineRight;
    public string prefix = "";
    public float captionWidth;
    public bool inline;
    public float arrow = 44f;
    public bool focused;
    public bool highActive;
    public RectTransform[] parts;
    public Func<double> value;
    public Action<double> store;
    public Func<double> valueHigh;
    public Action<double> storeHigh;
    public Func<double, float> position;
    public Func<int, double> valueAt;
    public Func<double, string> format;
    public Func<string, double?> parse;
    public Func<double, double> rank;
    public double? initial;
    public double? initialHigh;

    public void restore(bool high) {
        var target = high ? initialHigh : initial;
        if (!target.HasValue) return;
        if (high) storeHigh(target.Value);
        else store(target.Value);
        Persist.dirty = true;
    }

    public void restoreAll() {
        restore(false);
        restore(true);
    }

    public int index(double number) {
        return Mathf.Clamp(Mathf.RoundToInt(position(number)), 0, max);
    }

    public bool swapped {
        get {
            return rank(value()) > rank(valueHigh());
        }
    }

    public void normalize() {
        if (!swapped) return;
        var first = value();
        store(valueHigh());
        storeHigh(first);
        Persist.dirty = true;
    }
}

public class Scale {
    public double origin;
    public double unit = 1.0;
    public string suffix = "";
    public bool signed;
    public bool whole;
    public double floor = double.NegativeInfinity;
    public double ceiling = double.PositiveInfinity;
}

public static class SettingsEntries {
    private static readonly string[] offOn = new string[] { "OFF", "ON" };
    private static readonly Scale secondsScale = new Scale { suffix = "s", floor = 0.0 };
    private static readonly Scale percentScale = new Scale { suffix = "%", floor = 0.0, ceiling = 100.0 };
    private static readonly Scale instantScale = new Scale { unit = 10.0, suffix = "x", floor = 0.0 };
    private static readonly Scale multiplierScale = new Scale { origin = 1.0, unit = 10.0, suffix = "x", floor = 0.0 };
    private static readonly Scale holeScaleSteps = new Scale { origin = -5.0, signed = true, whole = true };
    private static readonly Scale playerScaleTenths = new Scale { origin = -20.0, unit = 10.0, signed = true };
    private static readonly Scale jumpSteps = new Scale { origin = 1.0, whole = true, floor = 1.0, ceiling = 3.0 };
    private static readonly string[] jumpNames = new string[] { "1", "2", "3" };
    private static readonly Scale spawnSeconds = new Scale { suffix = "s", whole = true, floor = 0.0, ceiling = 120.0 };
    private static readonly Scale spawnCount = new Scale { whole = true, floor = 0.0, ceiling = 20.0 };

    public static SettingsEntry[] general() {
        var settings = Settings.Get();
        var resolutions = new List<Resolution>();
        foreach (var resolution in Screen.resolutions) {
            if (!resolutions.Exists(item => item.width == resolution.width && item.height == resolution.height)) resolutions.Add(resolution);
        }
        if (resolutions.Count == 0) {
            var current = new Resolution();
            current.width = settings.ResolutionWidth;
            current.height = settings.ResolutionHeight;
            resolutions.Add(current);
        }
        var resolutionNames = new string[resolutions.Count];
        for (var i = 0; i < resolutionNames.Length; i++) {
            resolutionNames[i] = resolutions[i].width + "x" + resolutions[i].height;
        }
        return new SettingsEntry[] {
            bars("SFX volume", 10, () => settings.SfxVolume, value => settings.SfxVolume = value, () => {
                AudioManager.Get().ReInitializeSfx();
                AudioManager.Get().Play("arrowShoot");
            }),
            bars("Music volume", 10, () => settings.MusicVolume, value => settings.MusicVolume = value, () => AudioManager.Get().UpdateMusicMasterVolume()),
            toggle("Screen shake", 0.4f, () => settings.AllowScreenShake, value => settings.AllowScreenShake = value),
            choice("Rumble", false, new string[] { "OFF", "ON", "STRONG" }, () => settings.Rumble, value => settings.Rumble = value),
            toggle("Vsync", 0.4f, () => settings.Vsync, value => settings.Vsync = value),
            stepper("Resolution", resolutionNames, () => resolutions.FindIndex(item => item.width == settings.ResolutionWidth && item.height == settings.ResolutionHeight), value => {
                settings.ResolutionWidth = resolutions[value].width;
                settings.ResolutionHeight = resolutions[value].height;
            }),
            choice("Screen", true, new string[] { "WINDOWED", "BORDERLESS", "FULLSCREEN" }, () => settings.FullScreen, value => settings.FullScreen = value),
            choice("Hide in online", true, new string[] { "NOTHING", "NAMES", "ALL" }, () => settings.Hide, value => settings.Hide = value)
        };
    }

    public static SettingsEntry help() {
        return toggle("Help", 0f, () => Features.help.Value, value => Features.help.Value = value);
    }

    public static SettingsEntry flag(string label, bool initial) {
        var state = initial;
        return toggle(label, 0.4f, () => state, value => state = value);
    }

    private static string[] spawnIntervalNames() {
        var names = numbered(121, "s");
        names[0] = "OFF";
        return names;
    }

    private static string[] spawnAmountNames() {
        var names = numbered(21, "");
        names[0] = "OFF";
        return names;
    }

    private static string[] numbered(int count, string suffix) {
        var names = new string[count];
        for (var i = 0; i < count; i++) {
            names[i] = i + suffix;
        }
        return names;
    }

    private static SettingsEntry chance(string prefix, int mark, ConfigEntry<double> value) {
        var entry = slider("", numbered(101, "%"), mark, percentScale, () => value.Value, number => value.Value = number);
        entry.prefix = prefix;
        defaults(entry, value, null);
        return entry;
    }

    public static SettingCard[] matchCards() {
        var settings = Settings.Get();
        var amountTwo = slider("", numbered(101, "%"), 20, percentScale, () => Rando.amountTwo.Value, value => {
            Rando.amountTwo.Value = value;
            if (value + Rando.amountOne.Value > 100.0) Rando.amountOne.Value = 100.0 - value;
        });
        amountTwo.prefix = "2 abilities: ";
        defaults(amountTwo, Rando.amountTwo, null);
        var amountOne = slider("", numbered(101, "%"), 10, percentScale, () => Rando.amountOne.Value, value => {
            Rando.amountOne.Value = value;
            if (value + Rando.amountTwo.Value > 100.0) Rando.amountTwo.Value = 100.0 - value;
        });
        amountOne.prefix = "1 ability: ";
        defaults(amountOne, Rando.amountOne, null);
        var amountFixed = choice("Abilities amount", false, new string[] { "1", "2", "3" }, () => RandomAmountGetter.stored(settings) - 1, value => {
            settings.NumberOfAbilities = value + 1;
            OnlineSync.changed();
        });
        amountFixed.large = true;
        var amount = card("Abilities amount", Rando.amountOn, new SettingsEntry[] { amountFixed }, new SettingsEntry[] { amountOne, amountTwo }, null,
            () => "3 abilities: " + Numbers.text(Math.Max(0.0, 100.0 - Rando.amountTwo.Value - Rando.amountOne.Value), 1.0) + "%");
        amount.wide = true;
        var interval = defaults(slider("", spawnIntervalNames(), 40, spawnSeconds, () => Features.spawnInterval.Value, value => Features.spawnInterval.Value = value), Features.spawnInterval, null);
        interval.prefix = "Every: ";
        var drops = defaults(slider("", spawnAmountNames(), 3, spawnCount, () => Features.spawnAmount.Value, value => Features.spawnAmount.Value = value), Features.spawnAmount, null);
        drops.prefix = "Drops: ";
        var intervalRange = rangeOf(spawnIntervalNames(), new int[] { 20, 60 }, Rando.spawnIntervalMin, Rando.spawnIntervalMax, spawnSeconds);
        intervalRange.prefix = "Every: ";
        var dropsRange = rangeOf(spawnAmountNames(), new int[] { 0, 5 }, Rando.spawnAmountMin, Rando.spawnAmountMax, spawnCount);
        dropsRange.prefix = "Drops: ";
        var spawning = card("Natural ability spawning", Rando.spawnOn, new SettingsEntry[] { interval, drops }, new SettingsEntry[] { intervalRange, dropsRange }, null, null);
        spawning.wide = true;
        return new SettingCard[] {
            amount,
            spawning,
            card("Hide abilities", Rando.hideOn, new SettingsEntry[] {
                toggle("Hide abilities", 0f, () => Features.hideAbilities.Value, value => Features.hideAbilities.Value = value)
            }, new SettingsEntry[] { chance("Chance: ", -1, Rando.hideChance) }, toggle("Unique hide", 0f, () => Rando.hideUnique.Value, value => Rando.hideUnique.Value = value), null),
            card("Randomize abilities after use", Rando.rerollOn, new SettingsEntry[] {
                toggle("Randomize abilities after use", 0f, () => Features.rerollAfterUse.Value, value => Features.rerollAfterUse.Value = value)
            }, new SettingsEntry[] { chance("Chance: ", -1, Rando.rerollChance) }, null, null),
            card("Cooldown multiplier", Rando.cooldownOn, new SettingsEntry[] { cooldown() }, new SettingsEntry[] {
                rangeOf(instantNames(), new int[] { 5, 15 }, Rando.cooldownMin, Rando.cooldownMax, instantScale)
            }, toggle("Unique cooldowns", 0f, () => Rando.cooldownUnique.Value, value => Rando.cooldownUnique.Value = value), null),
            card("Cast time multiplier", Rando.castOn, new SettingsEntry[] { castTime() }, new SettingsEntry[] {
                rangeOf(instantNames(), new int[] { 5, 15 }, Rando.castMin, Rando.castMax, instantScale)
            }, null, null),
            card("Sudden death", Rando.suddenOn, new SettingsEntry[] { suddenDeath() }, new SettingsEntry[] {
                rangeOf(numbered(121, "s"), new int[] { 30, 90 }, Rando.suddenMin, Rando.suddenMax, secondsScale)
            }, toggle("Expose time", 0f, () => Rando.suddenExpose.Value, value => Rando.suddenExpose.Value = value), null),
            multiplierCard("Jump height", Features.jumpTenths, Rando.jumpOn, Rando.jumpMin, Rando.jumpMax),
            card("Jumps amount", Rando.jumpsOn, new SettingsEntry[] {
                defaults(dial("Jumps amount", jumpNames, 0, jumpSteps, () => Features.jumps.Value, value => Features.jumps.Value = value), Features.jumps, null)
            }, new SettingsEntry[] {
                rangeOf(jumpNames, new int[] { 0, 1 }, Rando.jumpsMin, Rando.jumpsMax, jumpSteps)
            }, null, null),
            scaleCard(),
            multiplierCard("Projectile scale", Features.projScaleTenths, Rando.projScaleOn, Rando.projScaleMin, Rando.projScaleMax),
            multiplierCard("Projectile speed", Features.projSpeedTenths, Rando.projSpeedOn, Rando.projSpeedMin, Rando.projSpeedMax)
        };
    }

    private static SettingCard scaleCard() {
        var item = card("Player scale", Rando.playerScaleOn, new SettingsEntry[] { playerScale() }, new SettingsEntry[] {
            rangeOf(playerScaleNames(), new int[] { 10, 30 }, Rando.playerScaleMin, Rando.playerScaleMax, playerScaleTenths)
        }, toggle("Unique scales", 0f, () => Rando.playerScaleUnique.Value, value => Rando.playerScaleUnique.Value = value), null);
        item.extra = shared(toggle("No cap", 0f, () => Features.bypassScaleCap.Value, value => Features.bypassScaleCap.Value = value));
        item.extra.helpKey = "Bypass scale cap";
        item.extra.helpTitle = "Bypass scale cap";
        return item;
    }

    public static SettingsEntry[] matchBand() {
        return new SettingsEntry[] {
            shared(toggle("Guarantee offensive weapon", 0f, () => Features.guaranteeOffense.Value, value => Features.guaranteeOffense.Value = value)),
            shared(toggle("Random mirroring", 0f, () => Features.randomMirror.Value, value => Features.randomMirror.Value = value)),
            moddedOnly(shared(toggle("Fair draw", 0f, () => Features.fairDraw.Value, value => Features.fairDraw.Value = value))),
            shared(toggle("Bypass clone cap", 0f, () => Features.bypassCloneCap.Value, value => Features.bypassCloneCap.Value = value))
        };
    }

    public static SettingCard[] abilityCards(AbilityInfo info) {
        var list = new List<SettingCard>();
        if (info.cooldown != null) list.Add(propertyCard(info.cooldown));
        if (info.cast != null && AbilitySettings.baseCast(info.name) > 0.0) list.Add(propertyCard(info.cast));
        if (info.name == "Black hole") {
            var usesRange = range(useNames(), null, () => AbilitySettings.holeUsesMin.Value, value => AbilitySettings.holeUsesMin.Value = Numbers.whole(value), () => AbilitySettings.holeUsesMax.Value, value => AbilitySettings.holeUsesMax.Value = Numbers.whole(value));
            uses(usesRange);
            defaults(usesRange, AbilitySettings.holeUsesMin, AbilitySettings.holeUsesMax);
            var usesCard = card("Uses", AbilitySettings.holeUsesRandom, new SettingsEntry[] { holeUses() }, new SettingsEntry[] { usesRange }, null, null);
            usesCard.helpKey = "Black hole uses";
            usesCard.helpTitle = usesCard.helpKey;
            usesCard.randomKey = "Random Black hole uses";
            list.Add(usesCard);
            var scaleCard = card("Initial scale", AbilitySettings.holeScaleRandom, new SettingsEntry[] { holeScale() }, new SettingsEntry[] {
                rangeOf(scaleNames(), null, AbilitySettings.holeScaleMin, AbilitySettings.holeScaleMax, holeScaleSteps)
            }, toggle("Unique blackholes", 0f, () => AbilitySettings.holeScaleUnique.Value, value => AbilitySettings.holeScaleUnique.Value = value), null);
            scaleCard.helpKey = "Black hole initial scale";
            scaleCard.helpTitle = scaleCard.helpKey;
            scaleCard.randomKey = "Random Black hole initial scale";
            list.Add(scaleCard);
        }
        foreach (var setting in info.properties) {
            list.Add(propertyCard(setting));
        }
        if (info.pushable != null) {
            var pushable = info.pushable;
            list.Add(card("Pushable", null, new SettingsEntry[] {
                toggle("Pushable", 0f, () => pushable.Value, value => pushable.Value = value)
            }, new SettingsEntry[0], null, null));
        }
        foreach (var item in info.toggles) {
            var entry = item.entry;
            list.Add(card(item.label, null, new SettingsEntry[] {
                toggle(item.label, 0f, () => entry.Value, value => entry.Value = value)
            }, new SettingsEntry[0], null, null));
        }
        return list.ToArray();
    }

    public static SettingsEntry uniqueProperties() {
        return shared(toggle("Unique properties", 0f, () => AbilitySettings.uniqueProperties.Value, value => AbilitySettings.uniqueProperties.Value = value));
    }

    public static SettingsEntry banned(Func<string> name) {
        return shared(toggle("Banned", 0f, () => BannedAbilities.contains(name()), value => {
            if (name() != null && value != BannedAbilities.contains(name())) BannedAbilities.toggle(name());
        }));
    }

    private static SettingCard propertyCard(PropertySetting setting) {
        var names = setting.perRound ? instantNames() : cooldownNames();
        var scale = setting.perRound ? instantScale : multiplierScale;
        var marks = setting.perRound ? new int[] { 5, 15 } : new int[] { 4, 19 };
        var fixedEntry = defaults(dial(setting.title, names, setting.perRound ? 10 : 9, scale, () => setting.tenths.Value, value => setting.tenths.Value = value), setting.tenths, null);
        var rangeEntry = rangeOf(names, marks, setting.min, setting.max, scale);
        if (setting.perRound) {
            var ability = setting.ability;
            var full = setting.cast ? new Func<double>(() => AbilitySettings.baseCast(ability)) : () => AbilitySettings.baseCooldown(ability);
            seconds(fixedEntry, full);
            seconds(rangeEntry, full);
        }
        else {
            var property = (AbilityProperty)Array.IndexOf(AbilitySettings.specific, setting);
            based(fixedEntry, property);
            based(rangeEntry, property);
        }
        var item = card(setting.label, setting.random, new SettingsEntry[] { fixedEntry }, new SettingsEntry[] { rangeEntry }, null, null);
        item.helpKey = setting.helpKey;
        item.helpTitle = setting.title;
        item.randomKey = "Random ability property";
        return item;
    }

    private static void seconds(SettingsEntry entry, Func<double> whole) {
        var multiplierText = entry.format;
        var multiplierValue = entry.parse;
        entry.format = tenths => {
            var full = whole();
            if (full < 0.0) return multiplierText(tenths);
            return Numbers.text(Math.Round(full * tenths / 10.0, 2), 1.0) + "s";
        };
        entry.parse = text => {
            var full = whole();
            if (full <= 0.0) return multiplierValue(text);
            double number;
            if (!Numbers.read(text, 1.0, out number)) return null;
            return Math.Max(0.0, number / full * 10.0);
        };
    }

    private static void based(SettingsEntry entry, AbilityProperty property) {
        var multiplierText = entry.format;
        var multiplierValue = entry.parse;
        entry.format = tenths => BaseValues.known(property) ? BaseValues.text(property, tenths / 10.0) : multiplierText(tenths);
        entry.parse = text => {
            if (!BaseValues.known(property)) return multiplierValue(text);
            double number;
            if (!Numbers.read(text, 1.0, out number)) return null;
            return Math.Max(0.0, number / BaseValues.of(property) * 10.0);
        };
    }

    private static SettingCard multiplierCard(string title, ConfigEntry<double> value, ConfigEntry<bool> random, ConfigEntry<double> low, ConfigEntry<double> high) {
        return card(title, random, new SettingsEntry[] {
            defaults(dial(title, cooldownNames(), 9, multiplierScale, () => value.Value, number => value.Value = number), value, null)
        }, new SettingsEntry[] { rangeOf(cooldownNames(), new int[] { 4, 14 }, low, high, multiplierScale) }, null, null);
    }

    private static SettingCard card(string title, ConfigEntry<bool> random, SettingsEntry[] fixedEntries, SettingsEntry[] randomEntries, SettingsEntry sub, Func<string> info) {
        var item = new SettingCard();
        item.title = title;
        item.helpKey = title;
        item.helpTitle = title;
        item.randomKey = "Random " + title;
        if (random != null) item.random = toggle("Random", 0f, () => random.Value, value => random.Value = value);
        item.fixedEntries = fixedEntries;
        item.randomEntries = randomEntries;
        item.sub = sub;
        item.info = info;
        shared(item.random);
        shared(sub);
        foreach (var entry in fixedEntries) {
            shared(entry);
        }
        foreach (var entry in randomEntries) {
            shared(entry);
        }
        return item;
    }

    private static SettingsEntry shared(SettingsEntry entry) {
        if (entry != null) entry.synced = true;
        return entry;
    }

    private static SettingsEntry moddedOnly(SettingsEntry entry) {
        entry.moddedOnly = true;
        return entry;
    }

    private static string[] useNames() {
        return new string[] { "1", "2", "3", "4", "5", UiKit.infinity() };
    }

    private static string[] cooldownNames() {
        var names = new string[20];
        for (var i = 0; i < names.Length; i++) {
            names[i] = (i + 1) / 10 + "." + (i + 1) % 10 + "x";
        }
        return names;
    }

    private static string[] instantNames() {
        var names = new string[21];
        for (var i = 0; i < names.Length; i++) {
            names[i] = i / 10 + "." + i % 10 + "x";
        }
        return names;
    }

    private static string[] scaleNames() {
        var names = new string[11];
        for (var i = 0; i < names.Length; i++) {
            names[i] = i == 5 ? "0" : i > 5 ? "+" + (i - 5) : (i - 5).ToString();
        }
        return names;
    }

    private static string[] playerScaleNames() {
        var names = new string[41];
        for (var i = 0; i < names.Length; i++) {
            var tenths = i - 20;
            var text = Mathf.Abs(tenths) / 10 + "." + Mathf.Abs(tenths) % 10;
            names[i] = tenths == 0 ? "0" : tenths > 0 ? "+" + text : "-" + text;
        }
        return names;
    }

    private static SettingsEntry defaults(SettingsEntry entry, ConfigEntryBase low, ConfigEntryBase high) {
        entry.initial = Convert.ToDouble(low.DefaultValue);
        if (high != null) entry.initialHigh = Convert.ToDouble(high.DefaultValue);
        return entry;
    }

    private static SettingsEntry slider(string label, string[] names, int mark, Scale scale, Func<double> value, Action<double> store) {
        var entry = dial(label, names, mark, scale, value, store);
        entry.wide = false;
        entry.valueMin = 0f;
        entry.valueAlign = TextAlignmentOptions.Center;
        return entry;
    }

    private static SettingsEntry rangeOf(string[] names, int[] marks, ConfigEntry<double> low, ConfigEntry<double> high, Scale scale) {
        var entry = range(names, marks, () => low.Value, value => low.Value = value, () => high.Value, value => high.Value = value);
        linear(entry, scale);
        defaults(entry, low, high);
        return entry;
    }

    private static SettingsEntry rangeOf(string[] names, int[] marks, ConfigEntry<int> low, ConfigEntry<int> high, Scale scale) {
        var entry = range(names, marks, () => low.Value, value => low.Value = Numbers.whole(value), () => high.Value, value => high.Value = Numbers.whole(value));
        linear(entry, scale);
        defaults(entry, low, high);
        return entry;
    }

    private static SettingsEntry range(string[] names, int[] marks, Func<double> first, Action<double> storeFirst, Func<double> second, Action<double> storeSecond) {
        var entry = make("", EntryKind.Range, false, names, names.Length - 1, null, null, null);
        entry.value = first;
        entry.store = storeFirst;
        entry.valueHigh = second;
        entry.storeHigh = storeSecond;
        entry.marks = marks;
        entry.valueMin = 0f;
        entry.valueAlign = TextAlignmentOptions.Center;
        return numeric(entry);
    }

    private static SettingsEntry numeric(SettingsEntry entry) {
        entry.get = () => entry.index(entry.value());
        entry.set = index => {
            entry.store(entry.valueAt(Mathf.Clamp(index, 0, entry.max)));
            Persist.dirty = true;
        };
        if (entry.kind != EntryKind.Range) return entry;
        entry.getHigh = () => entry.index(entry.valueHigh());
        entry.setHigh = index => {
            entry.storeHigh(entry.valueAt(Mathf.Clamp(index, 0, entry.max)));
            Persist.dirty = true;
        };
        return entry;
    }

    private static void linear(SettingsEntry entry, Scale scale) {
        entry.position = number => (float)Math.Max(0.0, Math.Min(entry.max, number - scale.origin));
        entry.valueAt = index => scale.origin + index;
        entry.format = number => {
            var offset = number - scale.origin;
            if (offset >= 0.0 && offset <= entry.max && offset == Math.Floor(offset)) return entry.names[(int)offset];
            return (scale.signed ? Numbers.signed(number, scale.unit) : Numbers.text(number, scale.unit)) + scale.suffix;
        };
        entry.parse = text => {
            double number;
            if (!Numbers.read(text, scale.unit, out number)) return null;
            if (scale.whole) number = Math.Round(number, MidpointRounding.AwayFromZero);
            return Math.Max(scale.floor, Math.Min(scale.ceiling, number));
        };
        entry.rank = number => number;
    }

    private static void uses(SettingsEntry entry) {
        entry.position = number => number <= Round.unlimited ? entry.max : (float)Math.Max(0.0, Math.Min(Round.highestUses - 1, number - 1.0));
        entry.valueAt = index => index >= entry.max ? Round.unlimited : index + 1;
        entry.format = number => number <= Round.unlimited ? UiKit.infinity() : Numbers.text(number, 1.0);
        entry.parse = text => {
            var clean = text.Trim().ToLowerInvariant();
            if (clean == "inf" || clean == "infinity" || clean == "\u221e") return Round.unlimited;
            double number;
            if (!Numbers.read(text, 1.0, out number)) return null;
            if (number == 0.0) return Round.unlimited;
            return Math.Max(1.0, Math.Round(number, MidpointRounding.AwayFromZero));
        };
        entry.rank = number => number <= Round.unlimited ? double.PositiveInfinity : number;
    }

    private static SettingsEntry holeUses() {
        var entry = track("Black hole uses", useNames(), 0, () => AbilitySettings.holeUses.Value, value => AbilitySettings.holeUses.Value = Numbers.whole(value));
        defaults(entry, AbilitySettings.holeUses, null);
        uses(entry);
        return entry;
    }

    private static SettingsEntry holeScale() {
        return defaults(dial("Black hole initial scale", scaleNames(), 5, holeScaleSteps, () => AbilitySettings.holeScale.Value, value => AbilitySettings.holeScale.Value = Numbers.whole(value)), AbilitySettings.holeScale, null);
    }

    private static SettingsEntry playerScale() {
        return defaults(dial("Player scale", playerScaleNames(), 20, playerScaleTenths, () => Features.playerScale.Value, value => Features.playerScale.Value = value), Features.playerScale, null);
    }

    public static SettingsEntry[] super() {
        return new SettingsEntry[] {
            toggle("Overwrite settings menu", 0.68f, () => Features.overwriteSettings.Value, value => Features.overwriteSettings.Value = value),
            toggle("Overwrite pause menu", 0.68f, () => Features.overwritePause.Value, value => Features.overwritePause.Value = value),
            toggle("Auto continue", 0.68f, () => Features.autoContinue.Value, value => Features.autoContinue.Value = value),
            toggle("Fix held leave button", 0.68f, () => Features.fixHeldLeave.Value, value => Features.fixHeldLeave.Value = value),
            toggle("Player memory", 0.68f, () => Features.playerMemory.Value, value => Features.playerMemory.Value = value),
            toggle("Auto random", 0.68f, () => Features.autoRandom.Value, value => Features.autoRandom.Value = value),
            shared(toggle("Prevent ability swap", 0.68f, () => Features.preventSwap.Value, value => Features.preventSwap.Value = value)),
            toggle("8-directional keyboard aiming", 0.68f, () => Features.keyboardAim.Value, value => Features.keyboardAim.Value = value),
            toggle("Aim assist", 0.68f, () => Features.aimAssist.Value, value => Features.aimAssist.Value = value),
            toggle("Optimize game", 0.68f, () => Features.optimizeGame.Value, value => Features.optimizeGame.Value = value),
            toggle("Mouse coloring", 0.68f, () => Features.mouseColoring.Value, value => Features.mouseColoring.Value = value),
            toggle("Display sudden death timer", 0.68f, () => Features.suddenTimer.Value, value => Features.suddenTimer.Value = value),
            toggle("Display randomizations", 0.68f, () => Features.displayRandomizations.Value, value => Features.displayRandomizations.Value = value),
            toggle("Display timers", 0.68f, () => Features.displayTimers.Value, value => Features.displayTimers.Value = value),
            toggle("Display ping and FPS", 0.68f, () => Features.displayStats.Value, value => Features.displayStats.Value = value),
            toggle("Display trajectories", 0.68f, () => Features.displayTrajectories.Value, value => Features.displayTrajectories.Value = value)
        };
    }

    private static SettingsEntry make(string label, EntryKind kind, bool wide, string[] names, int max, Func<int> get, Action<int> set, Action apply) {
        var entry = new SettingsEntry();
        entry.label = label;
        entry.kind = kind;
        entry.wide = wide;
        entry.names = names;
        entry.max = max;
        entry.get = get;
        if (set == null) return entry;
        entry.set = value => {
            set(Mathf.Clamp(value, 0, max));
            if (apply != null) apply();
            Persist.dirty = true;
        };
        return entry;
    }

    private static SettingsEntry bars(string label, int count, Func<int> get, Action<int> set, Action apply) {
        return make(label, EntryKind.Bars, false, null, count, get, set, apply);
    }

    private static SettingsEntry toggle(string label, float share, Func<bool> get, Action<bool> set) {
        var entry = make(label, EntryKind.Toggle, false, offOn, 1, () => get() ? 1 : 0, value => set(value == 1), null);
        entry.share = share;
        return entry;
    }

    private static SettingsEntry track(string label, string[] names, int mark, Func<double> value, Action<double> store) {
        var entry = make(label, EntryKind.Track, true, names, names.Length - 1, null, null, null);
        entry.mark = mark;
        entry.value = value;
        entry.store = store;
        return numeric(entry);
    }

    private static SettingsEntry dial(string label, string[] names, int mark, Scale scale, Func<double> value, Action<double> store) {
        var entry = track(label, names, mark, value, store);
        linear(entry, scale);
        return entry;
    }

    private static SettingsEntry suddenDeath() {
        var stops = SuddenDeath.stops();
        var names = new string[stops.Length + 1];
        names[0] = "OFF";
        for (var i = 0; i < stops.Length; i++) {
            names[i + 1] = stops[i] + "s";
        }
        var mark = Array.IndexOf(stops, SuddenDeath.normalSeconds) + 1;
        var entry = track("Sudden death", names, mark, () => SuddenDeath.selected, value => SuddenDeath.selected = value);
        defaults(entry, SuddenDeath.timeEntry, null);
        entry.position = number => {
            if (number == SuddenDeath.off) return 0f;
            if (number < 0.0) return mark;
            for (var i = 1; i < stops.Length; i++) {
                if (number <= stops[i]) return (float)(i + (number - stops[i - 1]) / (stops[i] - stops[i - 1]));
            }
            return stops.Length;
        };
        entry.valueAt = index => index == 0 ? SuddenDeath.off : index == mark ? SuddenDeath.normal : stops[index - 1];
        entry.format = number => {
            if (number == SuddenDeath.off) return names[0];
            if (number < 0.0) return names[mark];
            return Numbers.text(number, 1.0) + "s";
        };
        entry.parse = text => {
            if (text.Trim().ToLowerInvariant() == "off") return SuddenDeath.off;
            double number;
            if (!Numbers.read(text, 1.0, out number)) return null;
            return Math.Max(0.0, number);
        };
        entry.rank = number => number;
        return entry;
    }

    private static SettingsEntry cooldown() {
        return defaults(dial("Cooldown multiplier", instantNames(), 10, instantScale, () => Features.cooldownTenths.Value, value => Features.cooldownTenths.Value = value), Features.cooldownTenths, null);
    }

    private static SettingsEntry castTime() {
        return defaults(dial("Cast time multiplier", instantNames(), 10, instantScale, () => Features.castTenths.Value, value => Features.castTenths.Value = value), Features.castTenths, null);
    }

    private static SettingsEntry choice(string label, bool wide, string[] names, Func<int> get, Action<int> set) {
        return make(label, EntryKind.Choice, wide, names, names.Length - 1, get, set, null);
    }

    private static SettingsEntry stepper(string label, string[] names, Func<int> get, Action<int> set) {
        return make(label, EntryKind.Stepper, false, names, names.Length - 1, get, set, null);
    }
}
