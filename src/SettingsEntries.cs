using System;
using System.Collections.Generic;
using UnityEngine;

namespace SuperBoplBattle;

public enum EntryKind {
    Bars,
    Toggle,
    Choice,
    Stepper
}

public class SettingsEntry {
    public string label;
    public EntryKind kind;
    public bool wide;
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
            toggle("Screen shake", false, () => settings.AllowScreenShake, value => settings.AllowScreenShake = value),
            choice("Rumble", false, new string[] { "OFF", "ON", "STRONG" }, () => settings.Rumble, value => settings.Rumble = value),
            toggle("Vsync", false, () => settings.Vsync, value => settings.Vsync = value),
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
            choice("Abilities", false, new string[] { "1", "2", "3" }, () => settings.NumberOfAbilities - 1, value => settings.NumberOfAbilities = value + 1)
        };
    }

    public static SettingsEntry[] super() {
        return new SettingsEntry[] {
            toggle("Ability bans", false, () => Features.bans.Value, value => Features.bans.Value = value),
            toggle("Auto random", false, () => Features.autoRandom.Value, value => Features.autoRandom.Value = value),
            toggle("Overwrite vanilla settings", true, () => Features.overwriteSettings.Value, value => Features.overwriteSettings.Value = value)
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
        };
        return entry;
    }

    private static SettingsEntry bars(string label, int count, Func<int> get, Action<int> set, Action apply) {
        return make(label, EntryKind.Bars, false, null, count, get, set, apply);
    }

    private static SettingsEntry toggle(string label, bool wide, Func<bool> get, Action<bool> set) {
        return make(label, EntryKind.Toggle, wide, offOn, 1, () => get() ? 1 : 0, value => set(value == 1), null);
    }

    private static SettingsEntry choice(string label, bool wide, string[] names, Func<int> get, Action<int> set) {
        return make(label, EntryKind.Choice, wide, names, names.Length - 1, get, set, null);
    }

    private static SettingsEntry stepper(string label, string[] names, Func<int> get, Action<int> set) {
        return make(label, EntryKind.Stepper, false, names, names.Length - 1, get, set, null);
    }
}
