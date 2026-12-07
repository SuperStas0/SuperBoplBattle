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

public class RandomRow {
    public string title;
    public SettingsEntry master;
    public SettingsEntry[] sliders;
    public SettingsEntry sub;
    public System.Func<string> info;
}

public class SettingsEntry {
    public string label;
    public string helpKey;
    public string helpTitle;
    public EntryKind kind;
    public bool wide;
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
    public float valueMin = 0.56f;
    public TextAlignmentOptions valueAlign = TextAlignmentOptions.MidlineRight;
    public string prefix = "";
    public bool inline;
    public float inlineSplit = 0.4f;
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

    public static SettingsEntry[] match() {
        var settings = Settings.Get();
        return new SettingsEntry[] {
            gated(choice("Abilities", false, new string[] { "1", "2", "3" }, () => settings.NumberOfAbilities - 1, value => settings.NumberOfAbilities = value + 1), () => !Rando.amountOn.Value),
            gated(suddenDeath(), () => !Rando.suddenOn.Value),
            toggle("Natural ability spawning", 0.7f, () => Features.naturalSpawns.Value, value => Features.naturalSpawns.Value = value),
            toggle("Guarantee offensive weapon", 0.7f, () => Features.guaranteeOffense.Value, value => Features.guaranteeOffense.Value = value),
            toggle("Random mirroring", 0.7f, () => Features.randomMirror.Value, value => Features.randomMirror.Value = value),
            gated(toggle("Hide abilities", 0.7f, () => Features.hideAbilities.Value, value => Features.hideAbilities.Value = value), () => !Rando.hideOn.Value),
            gated(cooldown(), () => !Rando.cooldownOn.Value),
            gated(castTime(), () => !Rando.castOn.Value),
            gated(playerScale(), () => !Rando.playerScaleOn.Value),
            gated(holeUses(), () => !Rando.usesOn.Value),
            gated(holeScale(), () => !Rando.scaleOn.Value)
        };
    }

    public static SettingsEntry display() {
        return toggle("Display randomizations", 0f, () => Rando.display.Value, value => Rando.display.Value = value);
    }

    public static SettingsEntry help() {
        return toggle("Help", 0f, () => Features.help.Value, value => Features.help.Value = value);
    }

    public static SettingsEntry flag(string label, bool initial) {
        var state = initial;
        return toggle(label, 0.4f, () => state, value => state = value);
    }

    public static RandomRow[] randomizer() {
        var percents = new string[101];
        for (var i = 0; i < percents.Length; i++) {
            percents[i] = i + "%";
        }
        var seconds = new string[121];
        for (var i = 0; i < seconds.Length; i++) {
            seconds[i] = i + "s";
        }
        var amountTwo = slider("", percents, 20, percentScale, () => Rando.amountTwo.Value, value => {
            Rando.amountTwo.Value = value;
            if (value + Rando.amountOne.Value > 100.0) Rando.amountOne.Value = 100.0 - value;
        });
        amountTwo.prefix = "2 abilities: ";
        inline(amountTwo);
        var amountOne = slider("", percents, 10, percentScale, () => Rando.amountOne.Value, value => {
            Rando.amountOne.Value = value;
            if (value + Rando.amountTwo.Value > 100.0) Rando.amountTwo.Value = 100.0 - value;
        });
        amountOne.prefix = "1 ability: ";
        inline(amountOne);
        var hideChance = slider("", percents, -1, percentScale, () => Rando.hideChance.Value, value => Rando.hideChance.Value = value);
        var usesRange = range(useNames(), null, () => Rando.usesMin.Value, value => Rando.usesMin.Value = Numbers.whole(value), () => Rando.usesMax.Value, value => Rando.usesMax.Value = Numbers.whole(value));
        uses(usesRange);
        hideChance.prefix = "Chance: ";
        return new RandomRow[] {
            row("Sudden death timer", Rando.suddenOn, new SettingsEntry[] {
                rangeOf(seconds, new int[] { 30, 90 }, Rando.suddenMin, Rando.suddenMax, secondsScale)
            }, toggle("Expose time", 0f, () => Rando.suddenExpose.Value, value => Rando.suddenExpose.Value = value), null),
            row("Abilities amount", Rando.amountOn, new SettingsEntry[] { amountTwo, amountOne }, null,
                () => "3 abilities: " + Numbers.text(Math.Max(0.0, 100.0 - Rando.amountTwo.Value - Rando.amountOne.Value), 1.0) + "%"),
            row("Hide abilities", Rando.hideOn, new SettingsEntry[] { hideChance },
                toggle("Unique hide", 0f, () => Rando.hideUnique.Value, value => Rando.hideUnique.Value = value), null),
            row("Randomize abilities after use", Rando.rerollOn, new SettingsEntry[0], null, null),
            row("Cooldown", Rando.cooldownOn, new SettingsEntry[] {
                rangeOf(instantNames(), new int[] { 5, 15 }, Rando.cooldownMin, Rando.cooldownMax, instantScale)
            }, toggle("Unique cooldowns", 0f, () => Rando.cooldownUnique.Value, value => Rando.cooldownUnique.Value = value), null),
            row("Cast time", Rando.castOn, new SettingsEntry[] {
                rangeOf(instantNames(), new int[] { 5, 15 }, Rando.castMin, Rando.castMax, instantScale)
            }, null, null),
            multiplierRow("Jump height", Rando.jumpOn, Rando.jumpMin, Rando.jumpMax),
            row("Player scale", Rando.playerScaleOn, new SettingsEntry[] {
                rangeOf(playerScaleNames(), new int[] { 10, 30 }, Rando.playerScaleMin, Rando.playerScaleMax, playerScaleTenths)
            }, toggle("Unique scales", 0f, () => Rando.playerScaleUnique.Value, value => Rando.playerScaleUnique.Value = value), null),
            multiplierRow("Projectile scale", Rando.projScaleOn, Rando.projScaleMin, Rando.projScaleMax),
            multiplierRow("Projectile speed", Rando.projSpeedOn, Rando.projSpeedMin, Rando.projSpeedMax),
            row("Black hole uses", Rando.usesOn, new SettingsEntry[] { usesRange }, null, null),
            row("Black hole initial scale", Rando.scaleOn, new SettingsEntry[] {
                rangeOf(scaleNames(), null, Rando.scaleMin, Rando.scaleMax, holeScaleSteps)
            }, toggle("Unique blackholes", 0f, () => Rando.scaleUnique.Value, value => Rando.scaleUnique.Value = value), null)
        };
    }

    public static SettingsEntry[] band() {
        return new SettingsEntry[] {
            toggle("Gust", 0f, () => Rando.gustOn.Value, value => Rando.gustOn.Value = value),
            toggle("Dash", 0f, () => Rando.dashOn.Value, value => Rando.dashOn.Value = value),
            toggle("Engine", 0f, () => Rando.engineOn.Value, value => Rando.engineOn.Value = value),
            toggle("Blink gun", 0f, () => Rando.blinkOn.Value, value => Rando.blinkOn.Value = value),
            toggle("Rock", 0f, () => Rando.rockOn.Value, value => Rando.rockOn.Value = value),
            toggle("Meteor", 0f, () => Rando.meteorOn.Value, value => Rando.meteorOn.Value = value),
            toggle("Beam", 0f, () => Rando.beamOn.Value, value => Rando.beamOn.Value = value),
            toggle("Unique properties", 0f, () => Rando.propertiesUnique.Value, value => Rando.propertiesUnique.Value = value)
        };
    }

    private static RandomRow multiplierRow(string title, ConfigEntry<bool> master, ConfigEntry<double> low, ConfigEntry<double> high) {
        return row(title, master, new SettingsEntry[] {
            rangeOf(cooldownNames(), new int[] { 4, 14 }, low, high, multiplierScale)
        }, null, null);
    }

    private static RandomRow row(string title, ConfigEntry<bool> master, SettingsEntry[] sliders, SettingsEntry sub, Func<string> info) {
        var item = new RandomRow();
        item.title = title;
        item.master = toggle(title, 0f, () => master.Value, value => master.Value = value);
        item.master.helpKey = "Randomizer " + title;
        item.sliders = sliders;
        item.sub = sub;
        item.info = info;
        return item;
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

    private static void inline(SettingsEntry entry) {
        entry.inline = true;
        entry.arrow = 38f;
        entry.valueAlign = TextAlignmentOptions.MidlineLeft;
    }

    private static SettingsEntry gated(SettingsEntry entry, Func<bool> enabled) {
        entry.enabled = enabled;
        entry.reason = "Overwritten by randomizer";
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
        return entry;
    }

    private static SettingsEntry rangeOf(string[] names, int[] marks, ConfigEntry<int> low, ConfigEntry<int> high, Scale scale) {
        var entry = range(names, marks, () => low.Value, value => low.Value = Numbers.whole(value), () => high.Value, value => high.Value = Numbers.whole(value));
        linear(entry, scale);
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
        var entry = track("Black hole uses", useNames(), 0, () => Features.holeUses.Value, value => Features.holeUses.Value = Numbers.whole(value));
        uses(entry);
        return entry;
    }

    private static SettingsEntry holeScale() {
        return dial("Black hole initial scale", scaleNames(), 5, holeScaleSteps, () => Features.holeScale.Value, value => Features.holeScale.Value = Numbers.whole(value));
    }

    private static SettingsEntry playerScale() {
        return dial("Player scale", playerScaleNames(), 20, playerScaleTenths, () => Features.playerScale.Value, value => Features.playerScale.Value = value);
    }

    public static SettingsEntry[] super() {
        return new SettingsEntry[] {
            toggle("Overwrite settings menu", 0.68f, () => Features.overwriteSettings.Value, value => Features.overwriteSettings.Value = value),
            toggle("Overwrite pause menu", 0.68f, () => Features.overwritePause.Value, value => Features.overwritePause.Value = value),
            toggle("Sudden death timer", 0.68f, () => Features.suddenTimer.Value, value => Features.suddenTimer.Value = value),
            toggle("Auto continue", 0.68f, () => Features.autoContinue.Value, value => Features.autoContinue.Value = value),
            toggle("Fix held leave button", 0.68f, () => Features.fixHeldLeave.Value, value => Features.fixHeldLeave.Value = value),
            toggle("Player memory", 0.68f, () => Features.playerMemory.Value, value => Features.playerMemory.Value = value),
            toggle("Auto random", 0.68f, () => Features.autoRandom.Value, value => Features.autoRandom.Value = value),
            toggle("Prevent ability swap", 0.68f, () => Features.preventSwap.Value, value => Features.preventSwap.Value = value),
            toggle("8-directional keyboard aiming", 0.68f, () => Features.keyboardAim.Value, value => Features.keyboardAim.Value = value),
            toggle("Ability bans", 0.68f, () => Features.bans.Value, value => Features.bans.Value = value),
            toggle("Fair draw", 0.68f, () => Features.fairDraw.Value, value => Features.fairDraw.Value = value),
            toggle("Display timers", 0.68f, () => Features.displayTimers.Value, value => Features.displayTimers.Value = value)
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
        return dial("Cooldown multiplier", instantNames(), 10, instantScale, () => Features.cooldownTenths.Value, value => Features.cooldownTenths.Value = value);
    }

    private static SettingsEntry castTime() {
        return dial("Cast time multiplier", instantNames(), 10, instantScale, () => Features.castTenths.Value, value => Features.castTenths.Value = value);
    }

    private static SettingsEntry choice(string label, bool wide, string[] names, Func<int> get, Action<int> set) {
        return make(label, EntryKind.Choice, wide, names, names.Length - 1, get, set, null);
    }

    private static SettingsEntry stepper(string label, string[] names, Func<int> get, Action<int> set) {
        return make(label, EntryKind.Stepper, false, names, names.Length - 1, get, set, null);
    }
}
