using HarmonyLib;

namespace SuperBoplBattle;

public static class MenuInputBlock {
    [HarmonyPatch(typeof(CharacterSelectHandler), "Update")]
    public static class Handler {
        [HarmonyPrefix]
        private static bool prefix() {
            return !SettingsMenu.blocking;
        }
    }

    [HarmonyPatch(typeof(CharacterSelectBox), "LateUpdate")]
    public static class Box {
        [HarmonyPrefix]
        private static bool prefix() {
            return !SettingsMenu.blocking;
        }
    }

    [HarmonyPatch(typeof(CharSelectClickToJoin), "LateUpdate")]
    public static class Join {
        [HarmonyPrefix]
        private static bool prefix() {
            return !SettingsMenu.blocking;
        }
    }

    [HarmonyPatch(typeof(SelectAbility), nameof(SelectAbility.Move))]
    public static class Slot {
        [HarmonyPrefix]
        private static bool prefix() {
            return !SettingsMenu.blocking;
        }
    }

    [HarmonyPatch(typeof(AbilityGrid), "Update")]
    public static class Grid {
        [HarmonyPrefix]
        private static bool prefix() {
            return !SettingsMenu.blocking;
        }
    }
}
