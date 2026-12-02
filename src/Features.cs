using BepInEx.Configuration;

namespace SuperBoplBattle;

public static class Features {
    public static ConfigEntry<bool> bans;
    public static ConfigEntry<bool> autoRandom;
    public static ConfigEntry<bool> overwriteSettings;
    public static ConfigEntry<bool> overwritePause;
    public static ConfigEntry<bool> fixHeldLeave;
    public static ConfigEntry<bool> suddenTimer;
    public static ConfigEntry<bool> midroundSwap;
    public static ConfigEntry<bool> unlimitedHoles;
    public static ConfigEntry<bool> whiteHoles;
    public static ConfigEntry<int> cooldownTenths;

    public static void init(ConfigFile config) {
        bans = config.Bind("Features", "AbilityBans", true, "Ability bans: right click bans in the ability grid, banned abilities are skipped by random rolls and bubbles. Off hides the ban interface and ignores bans, the banned list is kept.");
        autoRandom = config.Bind("Features", "AutoRandom", true, "New players join with every ability slot set to the random ability.");
        overwriteSettings = config.Bind("Features", "OverwriteVanillaSettings", true, "The Settings button in the main menu opens the SuperBoplBattle settings instead of the vanilla settings screen.");
        overwritePause = config.Bind("Features", "OverwritePauseMenu", true, "Local games: the leave menu pauses the game and every player confirms leaving. Used during a match and on the score screen.");
        fixHeldLeave = config.Bind("Features", "FixHeldLeaveButton", true, "Score screen: a leave button (Esc, B, Select) that was already held before the screen accepted input does not trigger until it is released.");
        suddenTimer = config.Bind("Features", "SuddenDeathTimer", true, "Shows the time left before sudden death at the top of the screen during a match. It turns red for the last 10 seconds and fades out after sudden death starts.");
        midroundSwap = config.Bind("Match", "AllowMidroundAbilitySwap", true, "Local games: dead players and the score screen can edit the ability loadout. Off removes that option.");
        unlimitedHoles = config.Bind("Match", "UnlimitedBlackHoles", false, "Local games: the Black Hole ability can be cast again after its cooldown instead of once per round.");
        whiteHoles = config.Bind("Match", "WhiteHoles", false, "Local games: black holes spawn as white holes. They push objects away, never eat anything and never grow.");
        cooldownTenths = config.Bind("Match", "AbilityCooldownTenths", 10, new ConfigDescription("Ability cooldown multiplier in tenths in local games. 10 is 1x.", new AcceptableValueRange<int>(1, 20)));
    }
}
