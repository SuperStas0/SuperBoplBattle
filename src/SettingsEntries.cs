using System;
using System.Collections.Generic;
using UnityEngine;

namespace SuperBoplBattle;

public class SettingsEntry {
    public string label;
    public Func<string> value;
    public Action<int> step;
}

public static class SettingsEntries {
    public static SettingsEntry[] general() {
        var settings = Settings.Get();
        var resolutions = new List<Resolution>();
        foreach (var resolution in Screen.resolutions) {
            if (!resolutions.Exists(item => item.width == resolution.width && item.height == resolution.height)) resolutions.Add(resolution);
        }
        return new SettingsEntry[] {
            cycle("SFX volume", 11, () => settings.SfxVolume, value => settings.SfxVolume = value, index => index.ToString(), () => {
                AudioManager.Get().ReInitializeSfx();
                AudioManager.Get().Play("arrowShoot");
            }),
            cycle("Music volume", 11, () => settings.MusicVolume, value => settings.MusicVolume = value, index => index.ToString(), () => AudioManager.Get().UpdateMusicMasterVolume()),
            cycle("Screen shake", 2, () => settings.AllowScreenShake ? 1 : 0, value => settings.AllowScreenShake = value == 1, index => index == 1 ? "ON" : "OFF", null),
            cycle("Rumble", 3, () => settings.Rumble, value => settings.Rumble = value, index => new string[] { "OFF", "ON", "STRONG" }[index], null),
            cycle("Vsync", 2, () => settings.Vsync ? 1 : 0, value => settings.Vsync = value == 1, index => index == 1 ? "ON" : "OFF", null),
            cycle("Resolution", resolutions.Count, () => Mathf.Max(0, resolutions.FindIndex(item => item.width == settings.ResolutionWidth && item.height == settings.ResolutionHeight)), value => {
                settings.ResolutionWidth = resolutions[value].width;
                settings.ResolutionHeight = resolutions[value].height;
            }, index => resolutions[index].width + "x" + resolutions[index].height, null),
            cycle("Screen", 3, () => settings.FullScreen, value => settings.FullScreen = value, index => new string[] { "WINDOWED", "BORDERLESS", "FULLSCREEN" }[index], null),
            cycle("Hide", 3, () => settings.Hide, value => settings.Hide = value, index => new string[] { "NOTHING", "NAMES", "ALL" }[index], null)
        };
    }

    public static SettingsEntry[] match() {
        var settings = Settings.Get();
        return new SettingsEntry[] {
            cycle("Abilities", 3, () => settings.NumberOfAbilities - 1, value => settings.NumberOfAbilities = value + 1, index => (index + 1).ToString(), null)
        };
    }

    public static SettingsEntry[] super() {
        return new SettingsEntry[0];
    }

    private static SettingsEntry cycle(string label, int count, Func<int> get, Action<int> set, Func<int, string> name, Action apply) {
        var entry = new SettingsEntry();
        entry.label = label;
        entry.value = () => name(Mathf.Clamp(get(), 0, count - 1));
        entry.step = delta => {
            set((Mathf.Clamp(get(), 0, count - 1) + delta + count) % count);
            if (apply != null) apply();
        };
        return entry;
    }
}
