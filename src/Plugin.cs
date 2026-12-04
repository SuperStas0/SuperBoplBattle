using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

[BepInPlugin(Plugin.guid, Plugin.pluginName, Plugin.version)]
public class Plugin : BaseUnityPlugin {
    public const string guid = "com.superstas0.superboplbattle";
    public const string pluginName = "SuperBoplBattle";
    public const string version = "1.10.0";

    public static ManualLogSource log;
    public static ConfigFile config;

    private void Awake() {
        log = Logger;
        config = Config;
        BannedAbilities.init(Config);
        Features.init(Config);
        Rando.init(Config);
        SuddenDeath.init(Config);
        new Harmony(guid).PatchAll();
        var menu = new GameObject("SuperBoplBattleMenu");
        menu.hideFlags = HideFlags.HideAndDontSave;
        DontDestroyOnLoad(menu);
        menu.AddComponent<SettingsMenu>();
        menu.AddComponent<PauseMenu>();
    }
}
