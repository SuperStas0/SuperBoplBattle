using HarmonyLib;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(OptionsButton), nameof(OptionsButton.Click))]
public static class SettingsButtonPatch {
    [HarmonyPrefix]
    private static bool prefix(OptionsButton __instance) {
        if (!Features.overwriteSettings.Value || __instance.reverse || __instance.optionsMenu == null || !hasSelectors(__instance.optionsMenu)) return true;
        if (__instance.InputActive && __instance.isActiveAndEnabled) SettingsMenu.show();
        return false;
    }

    private static bool hasSelectors(MainMenu menu) {
        return menu.ConfiguredMenuItems.Exists(item => item != null && item.GetComponentInChildren<SettingSelector>(true) != null);
    }
}
