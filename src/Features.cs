using BepInEx.Configuration;

namespace SuperBoplBattle;

public static class Features {
    public static ConfigEntry<bool> bans;
    public static ConfigEntry<bool> autoRandom;
    public static ConfigEntry<bool> overwriteSettings;

    public static void init(ConfigFile config) {
        bans = config.Bind("Features", "AbilityBans", true, "Ability bans: right click bans in the ability grid, banned abilities are skipped by random rolls and bubbles. Off hides the ban interface and ignores bans, the banned list is kept.");
        autoRandom = config.Bind("Features", "AutoRandom", true, "New players join with every ability slot set to the random ability.");
        overwriteSettings = config.Bind("Features", "OverwriteVanillaSettings", true, "The Settings button in the main menu opens the SuperBoplBattle settings instead of the vanilla settings screen.");
    }
}
