using System;
using System.Collections.Generic;
using UnityEngine;

namespace SuperBoplBattle;

public enum EntryKind {
    Bars,
    Toggle,
    Choice,
    Stepper,
    Track
}

public class SettingsEntry {
    public string label;
    public EntryKind kind;
    public bool wide;
    public float share = 0.4f;
    public int mark = -1;
    public string[] names;
    public int max;
    public Func<int> get;
    public Action<int> set;
}

public static class SettingsEntries {
    private static readonly string[] offOn = new string[] { "OFF", "ON" };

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
            toggle("Allow ability swap midrounds", 0.7f, () => Features.midroundSwap.Value, value => Features.midroundSwap.Value = value),
            toggle("Unlimited black holes", 0.7f, () => Features.unlimitedHoles.Value, value => Features.unlimitedHoles.Value = value),
            toggle("Black holes as white holes", 0.7f, () => Features.whiteHoles.Value, value => Features.whiteHoles.Value = value),
            choice("Abilities", false, new string[] { "1", "2", "3" }, () => settings.NumberOfAbilities - 1, value => settings.NumberOfAbilities = value + 1),
            suddenDeath(),
            cooldown()
        };
    }

    public static SettingsEntry[] super() {
        return new SettingsEntry[] {
            toggle("Ability bans", 0.68f, () => Features.bans.Value, value => Features.bans.Value = value),
            toggle("Auto random", 0.68f, () => Features.autoRandom.Value, value => Features.autoRandom.Value = value),
            toggle("Overwrite settings menu", 0.68f, () => Features.overwriteSettings.Value, value => Features.overwriteSettings.Value = value),
            toggle("Overwrite pause menu", 0.68f, () => Features.overwritePause.Value, value => Features.overwritePause.Value = value),
            toggle("Fix held leave button", 0.68f, () => Features.fixHeldLeave.Value, value => Features.fixHeldLeave.Value = value),
            toggle("Sudden death timer", 0.68f, () => Features.suddenTimer.Value, value => Features.suddenTimer.Value = value)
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

    private static SettingsEntry track(string label, string[] names, int mark, Func<int> get, Action<int> set) {
        var entry = make(label, EntryKind.Track, true, names, names.Length - 1, get, set, null);
        entry.mark = mark;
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
        return track("Sudden death", names, mark, () => {
            var selected = SuddenDeath.selected;
            if (selected == SuddenDeath.off) return 0;
            if (selected == SuddenDeath.normal) return mark;
            var best = 0;
            for (var i = 1; i < stops.Length; i++) {
                if (Mathf.Abs(stops[i] - selected) < Mathf.Abs(stops[best] - selected)) best = i;
            }
            return best + 1;
        }, index => SuddenDeath.selected = index == 0 ? SuddenDeath.off : index == mark ? SuddenDeath.normal : stops[index - 1]);
    }

    private static SettingsEntry cooldown() {
        var names = new string[20];
        for (var i = 0; i < names.Length; i++) {
            names[i] = (i + 1) / 10 + "." + (i + 1) % 10 + "x";
        }
        return track("Ability cooldown multiplier", names, 9, () => Features.cooldownTenths.Value - 1, index => Features.cooldownTenths.Value = index + 1);
    }

    private static SettingsEntry choice(string label, bool wide, string[] names, Func<int> get, Action<int> set) {
        return make(label, EntryKind.Choice, wide, names, names.Length - 1, get, set, null);
    }

    private static SettingsEntry stepper(string label, string[] names, Func<int> get, Action<int> set) {
        return make(label, EntryKind.Stepper, false, names, names.Length - 1, get, set, null);
    }
}
