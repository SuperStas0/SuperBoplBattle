using BepInEx.Configuration;

namespace SuperBoplBattle;

public static class Features {
    public static ConfigEntry<bool> bans;
    public static ConfigEntry<bool> autoRandom;
    public static ConfigEntry<bool> overwriteSettings;
    public static ConfigEntry<bool> overwritePause;
    public static ConfigEntry<bool> fixHeldLeave;
    public static ConfigEntry<bool> suddenTimer;
    public static ConfigEntry<bool> preventSwap;
    public static ConfigEntry<bool> autoContinue;
    public static ConfigEntry<bool> playerMemory;
    public static ConfigEntry<bool> keyboardAim;
    public static ConfigEntry<bool> fairDraw;
    public static ConfigEntry<bool> displayTimers;
    public static ConfigEntry<bool> naturalSpawns;
    public static ConfigEntry<bool> randomMirror;
    public static ConfigEntry<bool> help;
    public static ConfigEntry<bool> hideAbilities;
    public static ConfigEntry<bool> guaranteeOffense;
    public static ConfigEntry<bool> rerollAfterUse;
    public static ConfigEntry<double> cooldownTenths;
    public static ConfigEntry<double> castTenths;
    public static ConfigEntry<double> playerScale;
    public static ConfigEntry<double> jumpTenths;
    public static ConfigEntry<double> jumps;
    public static ConfigEntry<double> projScaleTenths;
    public static ConfigEntry<double> projSpeedTenths;

    public static void init(ConfigFile config) {
        bans = config.Bind("Features", "AbilityBans", true, "Ability bans: right click bans in the ability grid, banned abilities are skipped by random rolls and bubbles. Off hides the ban interface and ignores bans, the banned list is kept.");
        autoRandom = config.Bind("Features", "AutoRandom", true, "New players join with every ability slot set to the random ability.");
        overwriteSettings = config.Bind("Features", "OverwriteVanillaSettings", true, "The Settings button in the main menu opens the SuperBoplBattle settings instead of the vanilla settings screen.");
        overwritePause = config.Bind("Features", "OverwritePauseMenu", true, "Local games: the leave menu pauses the game and every player confirms leaving. Used during a match and on the score screen.");
        fixHeldLeave = config.Bind("Features", "FixHeldLeaveButton", true, "Score screen: a leave button (Esc, B, Select) that was already held before the screen accepted input does not trigger until it is released.");
        suddenTimer = config.Bind("Features", "SuddenDeathTimer", true, "Shows the time left before sudden death at the top of the screen during a match. It turns red for the last 10 seconds and fades out after sudden death starts.");
        autoContinue = config.Bind("Features", "AutoContinue", false, "Local games: the score screen continues to the next level as soon as its animations end. It waits while the settings or the leave menu are open.");
        playerMemory = config.Bind("Features", "PlayerMemory", true, "Local games: remembers the color, team and loadout of every input device on match start and applies them when the device joins character select. The loadout is not applied while Auto random is on.");
        keyboardAim = config.Bind("Features", "KeyboardEightDirectionAim", true, "Local games: pressing movement keys while holding an ability button aims in one of 8 directions, like a gamepad. Moving the mouse with no movement key held aims at the cursor again.");
        fairDraw = config.Bind("Features", "FairDraw", false, "Local games: if the winning team dies before the score screen appears, the round is a draw. Every team eliminated within the win sequence length (2 seconds by default) before the last death also wins.");
        displayTimers = config.Bind("Features", "DisplayTimers", true, "Shows bars below players that shrink to the middle while a timed ability runs: rock duration, time stop wind-up, time stop duration and beam duration. Red at the start, cyan at the end.");
        help = config.Bind("Features", "HelpPopups", true, "Settings menu: shows a popup with an explanation next to the hovered or selected setting.");
        preventSwap = config.Bind("Match", "PreventAbilitySwap", false, "Local games: removes the option to edit the ability loadout when dead and on the score screen.");
        hideAbilities = config.Bind("Match", "HideAbilities", false, "Shows the random ability icon above players instead of their abilities. Cooldown display and fading still work.");
        guaranteeOffense = config.Bind("Match", "GuaranteeOffensiveWeapon", false, "Local games: if a player starts with at least one random slot and none of the starting abilities is offensive, the last random slot is rerolled until it is offensive. Uses the game's offensive ability flag. Banned abilities are not rolled.");
        naturalSpawns = config.Bind("Match", "NaturalAbilitySpawning", true, "Local games: abilities drop from the sky during a match. Off removes them.");
        randomMirror = config.Bind("Match", "RandomMirroring", false, "Local games: random ability slots are rolled once per slot position at round start, so every player with a random slot in that position gets the same ability. Randomize abilities after use rolls from a shared seed, so mirrored players get the same abilities after use.");
        rerollAfterUse = config.Bind("Match", "RerollAfterUse", false, "Local games: a used ability turns into another random ability and starts its cooldown. Teleport and Tesla coil change after 2 uses. Banned abilities are not rolled.");
        cooldownTenths = config.Bind("Match", "AbilityCooldownTenths", 10.0, new ConfigDescription("Cooldown multiplier in tenths in local games. 10 is 1x, 0 is no cooldown.", new AtLeast<double>(0.0)));
        castTenths = config.Bind("Match", "CastTimeTenths", 10.0, new ConfigDescription("Ability cast time multiplier in tenths in local games. 10 is 1x, 0 is instant.", new AtLeast<double>(0.0)));
        playerScale = config.Bind("Match", "PlayerScaleTenths", 0.0, "Local games: initial player size in tenths of growth ray hits (positive) or shrink ray hits (negative). 0 is the default size.");
        jumpTenths = config.Bind("Match", "JumpHeightTenths", 10.0, new ConfigDescription("Jump height multiplier in tenths in local games. 10 is 1x.", new AtLeast<double>(0.0)));
        jumps = config.Bind("Match", "JumpsAmount", 1.0, new ConfigDescription("Jumps before landing in local games. 1 is the normal jump, 2 adds one jump in the air.", new AcceptableValueRange<double>(1.0, 3.0)));
        projScaleTenths = config.Bind("Match", "ProjectileScaleTenths", 10.0, new ConfigDescription("Projectile scale multiplier in tenths in local games. 10 is 1x.", new AtLeast<double>(0.0)));
        projSpeedTenths = config.Bind("Match", "ProjectileSpeedTenths", 10.0, new ConfigDescription("Projectile speed multiplier in tenths in local games. 10 is 1x.", new AtLeast<double>(0.0)));
    }

    public static ConfigEntryBase[] matchEntries() {
        return new ConfigEntryBase[] { hideAbilities, guaranteeOffense, naturalSpawns, randomMirror, rerollAfterUse, cooldownTenths, castTenths, jumpTenths, jumps, playerScale, projScaleTenths, projSpeedTenths, SuddenDeath.timeEntry };
    }

    public static void resetMatch() {
        foreach (var entry in matchEntries()) {
            entry.BoxedValue = entry.DefaultValue;
        }
        Settings.Get().NumberOfAbilities = 3;
        Persist.dirty = true;
    }
}
