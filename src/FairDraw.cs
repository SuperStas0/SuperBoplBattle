using BoplFixedMath;
using HarmonyLib;

namespace SuperBoplBattle;

public static class FairDraw {
    private static readonly Fix window = (Fix)0.5f;

    public static bool checking;

    private static bool waiting;
    private static Fix since;

    public static void reset() {
        waiting = false;
    }

    public static int teamsLeft(int teams) {
        if (!checking || teams != 1 || !Features.fairDraw.Value || !Round.local || PlayerHandler.Get().NumberOfPlayers() <= 1) {
            if (teams != 1) waiting = false;
            return teams;
        }
        if (!waiting) {
            waiting = true;
            since = Updater.SimTimeSinceLevelLoaded;
        }
        return Updater.SimTimeSinceLevelLoaded - since < window ? 2 : teams;
    }

    [HarmonyPatch(typeof(GameSessionHandler), "Awake")]
    public static class Start {
        [HarmonyPrefix]
        private static void prefix() {
            reset();
        }
    }

    [HarmonyPatch(typeof(GameSessionHandler), "UpdateSim")]
    public static class Check {
        [HarmonyPrefix]
        private static void prefix() {
            checking = true;
        }

        [HarmonyFinalizer]
        private static void finalizer() {
            checking = false;
        }
    }

    [HarmonyPatch(typeof(PlayerHandler), nameof(PlayerHandler.TeamsLeft))]
    public static class Teams {
        [HarmonyPostfix]
        private static void postfix(ref int __result) {
            __result = teamsLeft(__result);
        }
    }
}
