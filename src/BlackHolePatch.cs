using BoplFixedMath;
using HarmonyLib;

namespace SuperBoplBattle;

public static class BlackHoles {
    private static bool local {
        get {
            return !GameLobby.isOnlineGame && !GameLobby.isPlayingAReplay;
        }
    }

    [HarmonyPatch(typeof(BlackHoleClap), "FireCommon")]
    public static class Unlimited {
        [HarmonyPostfix]
        private static void postfix(Ability ___ability) {
            if (Features.unlimitedHoles.Value && local) ___ability.isCastable = true;
        }
    }

    [HarmonyPatch(typeof(BlackHole), "Awake")]
    public static class White {
        [HarmonyPostfix]
        private static void postfix(BlackHole __instance, ref Fix ___mass) {
            if (Features.whiteHoles.Value && local) ___mass = -__instance.startingMass;
        }
    }
}
