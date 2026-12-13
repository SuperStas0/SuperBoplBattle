using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

[BepInPlugin(Plugin.guid, Plugin.pluginName, Plugin.version)]
public partial class Plugin : BaseUnityPlugin {
    public const string guid = "com.superstas0.superboplbattle";
    public const string pluginName = "SuperBoplBattle";

    public static ManualLogSource log;
    public static ConfigFile config;

    private Harmony harmony;

    private void Awake() {
        log = Logger;
        config = Config;
        Persist.init(Config);
        OnlineSync.init(Config);
        FrozenSettings.init(Config);
        BannedAbilities.init(Config);
        BannedMaps.init(Config);
        Features.init(Config);
        Rando.init(Config);
        AbilitySettings.init(Config);
        SuddenDeath.init(Config);
        OldKeys.migrate(Config);
        Presets.init(Config);
        PlayerMemory.init(Config);
        CursorColor.init(Config);
        GameOptimizations.init();
        Foreground.init();
        harmony = new Harmony(guid);
        harmony.PatchAll();
        var menu = new GameObject("SuperBoplBattleMenu");
        menu.hideFlags = HideFlags.HideAndDontSave;
        DontDestroyOnLoad(menu);
        menu.AddComponent<SettingsMenu>();
        menu.AddComponent<PauseMenu>();
        menu.AddComponent<OnlineScreen>();
        menu.AddComponent<Chat>();
        menu.AddComponent<NetStats>();
    }

    private void Start() {
        CloneDeathFix.apply(harmony);
        CustomMaps.apply(harmony);
        OnlineScreen.countMod();
    }
}
