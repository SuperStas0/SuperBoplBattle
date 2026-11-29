using BepInEx;
using HarmonyLib;

namespace RandomizerBoplBattle;

[BepInPlugin(Plugin.guid, Plugin.pluginName, Plugin.version)]
public class Plugin : BaseUnityPlugin {
    public const string guid = "com.superstas0.randomizerboplbattle";
    public const string pluginName = "Randomizer-BoplBattle";
    public const string version = "1.0.0";

    private void Awake() {
        BannedAbilities.init(Config);
        new Harmony(guid).PatchAll();
    }
}
