using BepInEx.Configuration;

namespace SuperBoplBattle;

public static class Features {
    public static ConfigEntry<bool> autoRandom;
    public static ConfigEntry<bool> overwriteSettings;
    public static ConfigEntry<bool> overwritePause;
    public static ConfigEntry<bool> fixHeldLeave;
    public static ConfigEntry<bool> suddenTimer;
    public static ConfigEntry<bool> preventSwap;
    public static ConfigEntry<bool> autoContinue;
    public static ConfigEntry<bool> playerMemory;
    public static ConfigEntry<bool> keyboardAim;
    public static ConfigEntry<bool> aimAssist;
    public static ConfigEntry<bool> displayTrajectories;
    public static ConfigEntry<bool> mouseColoring;
    public static ConfigEntry<bool> fairDraw;
    public static ConfigEntry<bool> displayTimers;
    public static ConfigEntry<bool> displayStats;
    public static ConfigEntry<bool> displayRandomizations;
    public static ConfigEntry<bool> optimizeGame;
    public static ConfigEntry<double> spawnInterval;
    public static ConfigEntry<double> spawnAmount;
    public static ConfigEntry<bool> bypassScaleCap;
    public static ConfigEntry<bool> bypassCloneCap;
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
        autoRandom = config.Bind("Features", "AutoRandom", true, "New players join with every ability slot set to the random ability.");
        overwriteSettings = config.Bind("Features", "OverwriteVanillaSettings", true, "The Settings button in the main menu opens the SuperBoplBattle settings instead of the vanilla settings screen.");
        overwritePause = config.Bind("Features", "OverwritePauseMenu", true, "The leave menu replaces the pause menu during a match and on the score screen. Local games pause and every player confirms leaving. Online it shows only the local player and does not pause.");
        fixHeldLeave = config.Bind("Features", "FixHeldLeaveButton", true, "Score screen: a leave button (Esc, B, Select) that was already held before the screen accepted input does not trigger until it is released.");
        suddenTimer = config.Bind("Features", "SuddenDeathTimer", true, "Shows the time left before sudden death at the top of the screen during a match. It turns red for the last 10 seconds and fades out after sudden death starts.");
        autoContinue = config.Bind("Features", "AutoContinue", true, "The score screen continues to the next level as soon as its animations end. Online it presses continue for this player once every player is ready. It waits while the settings or the leave menu are open.");
        playerMemory = config.Bind("Features", "PlayerMemory", true, "Local games: remembers the color, team and loadout of every input device on match start and applies them when the device joins character select. Online: remembers the own color and loadout when ready and applies them when joining a lobby. The loadout is not applied while Auto random is on.");
        keyboardAim = config.Bind("Features", "KeyboardEightDirectionAim", true, "Pressing movement keys while holding an ability button aims in one of 8 directions, like a gamepad. Moving the mouse with no movement key held aims at the cursor again.");
        aimAssist = config.Bind("Features", "AimAssist", true, "Growth ray, Shrink ray, Blink gun and Grappling hook aim at a player when the cursor is near them, or when the stick or keyboard aim points within 75 degrees of them. Includes teammates.");
        displayTrajectories = config.Bind("Features", "DisplayTrajectories", true, "Shows the path of Bow, Grenade and Smoke throws while they are charged and a straight line ahead of flying missiles, for every player, up to where the projectile touches a platform.");
        mouseColoring = config.Bind("Features", "MouseColoring", true, "The mouse cursor takes the color of the player on keyboard and mouse in character select and during matches. Without a player, for example in the main menu, it keeps the last color it had.");
        fairDraw = config.Bind("Match", "FairDraw", false, "If the winning team dies before the score screen appears, the round is a draw. Every team eliminated within the win sequence length (2 seconds by default) before the last death also wins. Online only in modded lobbies.");
        displayRandomizations = config.Bind("Features", "DisplayRandomizations", true, "Shows the rolled multipliers in the bottom left corner at the start of every round, and the rolled ability values next to the players.");
        displayStats = config.Bind("Features", "DisplayPingAndFps", true, "Shows FPS in the bottom right corner, online also the highest ping to the other players. Online matches show the ping of other players below their character on the score screen and after they die.");
        optimizeGame = config.Bind("Features", "OptimizeGame", true, "Runs parts of the game more efficiently without changing the simulation: rope physics and rope meshes run on the main thread instead of the thread pool, which stalls on CPUs with few cores, platform slime trail cameras skip frames where they have nothing to draw, and online the hidden debug text and unused packet log strings are no longer built every frame. Safe in every online lobby.");
        displayTimers = config.Bind("Features", "DisplayTimers", true, "Shows bars below players that shrink to the middle while a timed ability runs: rock duration, time stop wind-up, time stop duration, beam duration and magnet duration. Red at the start, cyan at the end.");
        help = config.Bind("Features", "HelpPopups", true, "Settings menu: shows a popup with an explanation next to the hovered or selected setting.");
        preventSwap = config.Bind("Match", "PreventAbilitySwap", true, "Removes the option to edit the ability loadout when dead and on the score screen.");
        hideAbilities = config.Bind("Match", "HideAbilities", false, "Shows the random ability icon above players instead of their abilities. Cooldown display and fading still work.");
        guaranteeOffense = config.Bind("Match", "GuaranteeOffensiveWeapon", false, "If a player starts with at least one random slot and none of the starting abilities is offensive, the last random slot is rerolled until it is offensive. Uses the game's offensive ability flag. Banned abilities are not rolled.");
        spawnInterval = config.Bind("Match", "NaturalSpawnInterval", 40.0, new ConfigDescription("Seconds between abilities dropping from the sky. 0 removes them.", new AcceptableValueRange<double>(0.0, 120.0)));
        spawnAmount = config.Bind("Match", "NaturalSpawnAmount", 3.0, new ConfigDescription("Number of abilities dropping from the sky per round. 0 removes them.", new AcceptableValueRange<double>(0.0, 20.0)));
        bypassScaleCap = config.Bind("Match", "BypassScaleCap", false, "Removes the smallest and largest scale of players, and of platforms and objects hit by rays. Below the vanilla smallest scale, ray hits change the scale relatively: a shrink hit halves the size, growth reverses it.");
        bypassCloneCap = config.Bind("Match", "BypassCloneCap", false, "Removes the limit of 16 clones.");
        randomMirror = config.Bind("Match", "RandomMirroring", false, "Random ability slots are rolled once per slot position at round start, so every player with a random slot in that position gets the same ability. Randomize abilities after use rolls from a shared seed, so mirrored players get the same abilities after use.");
        rerollAfterUse = config.Bind("Match", "RerollAfterUse", false, "A used ability turns into another random ability and starts its cooldown. Teleport and Tesla coil change after 2 uses. Banned abilities are not rolled.");
        cooldownTenths = config.Bind("Match", "AbilityCooldownTenths", 10.0, new ConfigDescription("Cooldown multiplier in tenths. 10 is 1x, 0 is no cooldown.", new AtLeast<double>(0.0)));
        castTenths = config.Bind("Match", "CastTimeTenths", 10.0, new ConfigDescription("Ability cast time multiplier in tenths. 10 is 1x, 0 is instant.", new AtLeast<double>(0.0)));
        playerScale = config.Bind("Match", "PlayerScaleTenths", 0.0, "Initial player size in tenths of growth ray hits (positive) or shrink ray hits (negative). 0 is the default size.");
        jumpTenths = config.Bind("Match", "JumpHeightTenths", 10.0, new ConfigDescription("Jump height multiplier in tenths. 10 is 1x.", new AtLeast<double>(0.0)));
        jumps = config.Bind("Match", "JumpsAmount", 1.0, new ConfigDescription("Jumps before landing. 1 is the normal jump, 2 adds one jump in the air.", new AcceptableValueRange<double>(1.0, 3.0)));
        projScaleTenths = config.Bind("Match", "ProjectileScaleTenths", 10.0, new ConfigDescription("Projectile scale multiplier in tenths. 10 is 1x.", new AtLeast<double>(0.0)));
        projSpeedTenths = config.Bind("Match", "ProjectileSpeedTenths", 10.0, new ConfigDescription("Projectile speed multiplier in tenths. 10 is 1x.", new AtLeast<double>(0.0)));
    }

    public static ConfigEntryBase[] matchEntries() {
        return new ConfigEntryBase[] { fairDraw, hideAbilities, guaranteeOffense, spawnInterval, spawnAmount, bypassScaleCap, bypassCloneCap, randomMirror, rerollAfterUse, cooldownTenths, castTenths, jumpTenths, jumps, playerScale, projScaleTenths, projSpeedTenths, SuddenDeath.timeEntry };
    }

    public static void resetMatch() {
        foreach (var entry in matchEntries()) {
            entry.BoxedValue = entry.DefaultValue;
        }
        Settings.Get().NumberOfAbilities = 3;
        Persist.dirty = true;
    }
}
