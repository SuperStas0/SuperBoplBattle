using BepInEx;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

[BepInPlugin(Plugin.guid, Plugin.pluginName, Plugin.version)]
public class Plugin : BaseUnityPlugin {
    public const string guid = "com.superstas0.superboplbattle";
    public const string pluginName = "SuperBoplBattle";
    public const string version = "1.0.5";

    private void Awake() {
        BannedAbilities.init(Config);
        new Harmony(guid).PatchAll();
        var menu = new GameObject("SuperBoplBattleMenu");
        DontDestroyOnLoad(menu);
        menu.AddComponent<SettingsMenu>();
    }
}
