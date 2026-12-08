using BepInEx.Configuration;
using UnityEngine;

namespace SuperBoplBattle;

public static class Persist {
    private const float interval = 1f;

    public static bool dirty;

    private static bool configDirty;
    private static float lastWrite = -interval;

    public static void init(ConfigFile config) {
        config.SaveOnConfigSet = false;
        config.SettingChanged += (sender, args) => configDirty = true;
    }

    public static void tick(bool held) {
        if (held || Time.unscaledTime - lastWrite < interval) return;
        flush();
    }

    public static void flush() {
        if (!dirty && !configDirty) return;
        lastWrite = Time.unscaledTime;
        if (dirty) writePrefs();
        if (configDirty) saveConfig();
    }

    public static void write() {
        lastWrite = Time.unscaledTime;
        writePrefs();
        saveConfig();
    }

    public static void saveConfig() {
        if (OnlineSync.following) return;
        configDirty = false;
        if (Plugin.config != null) Plugin.config.Save();
    }

    private static void writePrefs() {
        dirty = false;
        var settings = Settings.Get();
        if (settings == null) return;
        PlayerPrefs.SetInt("NumberOfAbilities", RandomAmountGetter.stored(settings));
        PlayerPrefs.SetInt("AllowScreenShake", settings.AllowScreenShake ? 1 : 0);
        PlayerPrefs.SetInt("MusicVolume", settings.MusicVolume);
        PlayerPrefs.SetInt("SfxVolume", settings.SfxVolume);
        PlayerPrefs.SetInt("Rumble", settings.Rumble);
        PlayerPrefs.SetInt("Vsync", settings.Vsync ? 1 : 0);
        PlayerPrefs.SetInt("ResolutionWidth", settings.ResolutionWidth);
        PlayerPrefs.SetInt("ResolutionHeight", settings.ResolutionHeight);
        PlayerPrefs.SetInt("FullScreen", settings.FullScreen);
        PlayerPrefs.SetInt("Hide", settings.Hide);
        PlayerPrefs.Save();
    }
}
