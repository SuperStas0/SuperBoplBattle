using System.Collections.Generic;
using BoplFixedMath;
using HarmonyLib;

namespace SuperBoplBattle;

public static class FairDraw {
    private const int none = -1;

    private static readonly Dictionary<Player, Fix> deaths = new Dictionary<Player, Fix>();
    private static readonly Dictionary<Player, int> bodies = new Dictionary<Player, int>();
    private static readonly HashSet<Player> spawned = new HashSet<Player>();
    private static int winner = none;
    private static Fix window;

    private static bool active {
        get {
            return Features.fairDraw.Value && Round.modded && PlayerHandler.Get().NumberOfPlayers() > 1;
        }
    }

    private static void record() {
        foreach (var player in PlayerHandler.Get().PlayerList()) {
            if (player.IsAlive) spawned.Add(player);
            else if (spawned.Contains(player) && !deaths.ContainsKey(player)) died(player);
        }
    }

    private static void died(Player player) {
        deaths[player] = Updater.SimTimeSinceLevelLoaded;
    }

    private static void check() {
        if (winner == none) return;
        record();
        var players = PlayerHandler.Get().PlayerList();
        foreach (var player in players) {
            if (player.Team == winner && !deaths.ContainsKey(player)) return;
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
            bodies.Clear();
            spawned.Clear();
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
            bodies.Clear();
            foreach (var player in PlayerHandler.Get().PlayerList()) {
                if (player.Team == winner && player.IsAlive) bodies[player] = player.playersAndClonesStillAlive;
            }
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.Kill))]
    public static class WinnerDeath {
        [HarmonyPrefix]
        private static void prefix(Player __instance) {
            int left;
            if (winner == none || !__instance.WonThisRound || !bodies.TryGetValue(__instance, out left)) return;
            left--;
            bodies[__instance] = left;
            if (left <= 0 && !deaths.ContainsKey(__instance)) died(__instance);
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
