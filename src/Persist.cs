using UnityEngine;

namespace SuperBoplBattle;

public static class Persist {
    public static bool dirty;

    public static void write() {
        dirty = false;
        var settings = Settings.Get();
        if (settings == null) return;
        PlayerPrefs.SetInt("NumberOfAbilities", settings.NumberOfAbilities);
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
        if (Plugin.config != null) Plugin.config.Save();
    }
}
