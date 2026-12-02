using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

public static class MidroundSwap {
    public static bool blocked {
        get {
            return !Features.midroundSwap.Value && !GameLobby.isOnlineGame && !GameLobby.isPlayingAReplay;
        }
    }

    [HarmonyPatch(typeof(AbilitySelectController), "openCloseMenu")]
    public static class Open {
        [HarmonyPrefix]
        private static bool prefix(bool ___isOpen) {
            return ___isOpen || !blocked;
        }
    }

    [HarmonyPatch(typeof(AbilitySelectController), nameof(AbilitySelectController.SetPlayer))]
    public static class Set {
        [HarmonyPostfix]
        private static void postfix(RectTransform ___arrow) {
            if (blocked) ___arrow.gameObject.SetActive(false);
        }
    }

    [HarmonyPatch(typeof(AbilitySelectController), nameof(AbilitySelectController.Init))]
    public static class Init {
        [HarmonyPostfix]
        private static void postfix(RectTransform ___arrow) {
            if (blocked) ___arrow.gameObject.SetActive(false);
        }
    }
}
