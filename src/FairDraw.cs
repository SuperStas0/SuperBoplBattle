using System.Collections.Generic;
using BoplFixedMath;
using HarmonyLib;

namespace SuperBoplBattle;

public static class FairDraw {
    private const int none = -1;

    private static readonly Dictionary<Player, Fix> deaths = new Dictionary<Player, Fix>();
    private static int winner = none;
    private static Fix window;

    private static bool active {
        get {
            return Features.fairDraw.Value && Round.local && PlayerHandler.Get().NumberOfPlayers() > 1;
        }
    }

    private static void record() {
        foreach (var player in PlayerHandler.Get().PlayerList()) {
            if (!player.IsAlive && !deaths.ContainsKey(player)) deaths[player] = Updater.SimTimeSinceLevelLoaded;
        }
    }

    private static void check() {
        if (winner == none) return;
        record();
        var players = PlayerHandler.Get().PlayerList();
        foreach (var player in players) {
            if (player.Team == winner && player.IsAlive) return;
        }
        var last = Fix.Zero;
        foreach (var pair in deaths) {
            if (pair.Value > last) last = pair.Value;
        }
        var teams = new HashSet<int>();
        foreach (var pair in deaths) {
            if (pair.Value >= last - window) teams.Add(pair.Key.Team);
        }
        foreach (var player in players) {
            if (player.Team != winner && teams.Contains(player.Team)) player.WinAGame();
        }
        winner = none;
    }

    [HarmonyPatch(typeof(GameSessionHandler), "Awake")]
    public static class Start {
        [HarmonyPrefix]
        private static void prefix() {
            deaths.Clear();
            winner = none;
        }
    }

    [HarmonyPatch(typeof(GameSessionHandler), "UpdateSim")]
    public static class Watch {
        [HarmonyPrefix]
        private static void prefix() {
            record();
        }

        [HarmonyPostfix]
        private static void postfix() {
            check();
        }
    }

    [HarmonyPatch(typeof(GameSessionHandler), "WinGame")]
    public static class Win {
        [HarmonyPrefix]
        private static void prefix(int __0, Fix ___DelayBeforeNextLevelInput) {
            winner = none;
            if (!active) return;
            record();
            winner = __0;
            window = ___DelayBeforeNextLevelInput - (Fix)2L;
        }
    }

    [HarmonyPatch(typeof(GameSessionHandler), "ActivateWinnerTriangle")]
    public static class ScoreScreen {
        [HarmonyPrefix]
        private static void prefix() {
            check();
            winner = none;
        }
    }
}
