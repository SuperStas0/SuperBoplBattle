using System.Collections.Generic;
using HarmonyLib;
using Steamworks;
using UnityEngine;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(GameSessionHandler), nameof(GameSessionHandler.UpdateSim))]
public static class Desync {
    private const string key = "SuperBoplBattle.sync";
    private const int every = 60;
    private const int kept = 32;
    private const float interval = 0.5f;
    private const long seed = -3750763034362895579L;
    private const long prime = 1099511628211L;

    private static GameSessionHandler round;
    private static int steps;
    private static int latest;
    private static string tag;
    private static string published = "";
    private static bool found;
    private static float clock;
    private static readonly Dictionary<int, long> hashes = new Dictionary<int, long>();
    private static readonly Dictionary<int, string> details = new Dictionary<int, string>();
    private static readonly Queue<int> order = new Queue<int>();
    private static readonly List<Player> sorted = new List<Player>();

    private static bool active {
        get {
            return OnlineSync.active && GameLobby.isOnlineGame && !GameLobby.isPlayingAReplay && SteamManager.instance != null && SteamClient.IsValid;
        }
    }

    [HarmonyPostfix]
    private static void postfix(GameSessionHandler __instance) {
        if (!active) return;
        if (__instance != round) {
            round = __instance;
            steps = 0;
            tag = null;
            found = false;
            hashes.Clear();
            details.Clear();
            order.Clear();
        }
        steps++;
        if (tag == null) tag = GameSession.CurrentLevel() + "-" + wins();
        if (steps % every != 0) return;
        hashes[steps] = hash();
        details[steps] = describe();
        order.Enqueue(steps);
        latest = steps;
        while (order.Count > kept) {
            var old = order.Dequeue();
            hashes.Remove(old);
            details.Remove(old);
        }
    }

    public static void tick() {
        if (Time.unscaledTime - clock < interval) return;
        clock = Time.unscaledTime;
        var manager = SteamManager.instance;
        if (manager == null || !SteamClient.IsValid || !manager.currentLobby.Id.IsValid) return;
        var lobby = manager.currentLobby;
        var live = active && round != null && tag != null && order.Count > 0;
        var own = live ? tag + ":" + latest + ":" + hashes[latest] : "";
        if (own != published) {
            published = own;
            lobby.SetMemberData(key, own);
        }
        if (!live || found) return;
        foreach (var member in lobby.Members) {
            if (member.Id.Value == SteamClient.SteamId.Value) continue;
            var text = lobby.GetMemberData(member, key);
            var step = differs(text);
            if (step < 0) continue;
            Plugin.log.LogWarning("Desync with " + member.Name + " in " + tag + " at step " + step + ": own " + hashes[step] + " " + details[step] + ", theirs " + text);
            detected();
            return;
        }
    }

    private static int differs(string text) {
        if (string.IsNullOrEmpty(text)) return -1;
        var parts = text.Split(':');
        int step;
        long value;
        if (parts.Length != 3 || parts[0] != tag || !int.TryParse(parts[1], out step) || !long.TryParse(parts[2], out value)) return -1;
        long own;
        return hashes.TryGetValue(step, out own) && own != value ? step : -1;
    }

    private static void detected() {
        found = true;
        Chat.notice("Desync detected, returning to the lobby");
        if (!SteamManager.LocalPlayerIsLobbyOwner || GameSession.inMenus) return;
        SteamManager.instance.BroadcastBacktoAbilityCommand_instant();
        SteamManager.ForceBacktoAbilitySelect_instant();
    }

    private static int wins() {
        var total = 0;
        foreach (var player in PlayerHandler.Get().PlayerList()) {
            total += player.GamesWon;
        }
        return total;
    }

    private static long hash() {
        sorted.Clear();
        sorted.AddRange(PlayerHandler.Get().PlayerList());
        sorted.Sort((first, second) => first.Id.CompareTo(second.Id));
        var value = seed;
        foreach (var player in sorted) {
            value = mix(value, player.Id);
            value = mix(value, player.Position.x.m_rawValue);
            value = mix(value, player.Position.y.m_rawValue);
            value = mix(value, player.Scale.m_rawValue);
            value = mix(value, player.IsAlive ? 1L : 0L);
            value = mix(value, player.Kills);
        }
        return value;
    }

    private static string describe() {
        var parts = new List<string>();
        foreach (var player in sorted) {
            parts.Add(player.Id + " " + player.Position.x.m_rawValue + " " + player.Position.y.m_rawValue + " " + player.Scale.m_rawValue + " " + (player.IsAlive ? 1 : 0) + " " + player.Kills);
        }
        return "[" + string.Join(", ", parts) + "]";
    }

    private static long mix(long value, long item) {
        unchecked {
            return (value ^ item) * prime;
        }
    }
}
