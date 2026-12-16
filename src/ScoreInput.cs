using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SuperBoplBattle;

public static class ScoreInput {
    public static bool active;

    private const float pressGap = 1f;

    private static readonly FieldInfo loadingField = AccessTools.Field(typeof(CharacterStatsList), "isLoading");
    private static readonly AccessTools.FieldRef<CharacterStatsList, float> shownTime = AccessTools.FieldRefAccess<CharacterStatsList, float>("timeSinceDisabled");
    private static readonly AccessTools.FieldRef<CharacterStatsList, float> inputDelay = AccessTools.FieldRefAccess<CharacterStatsList, float>("TimeBeforeInputsAreAllowed");
    private static int showing;
    private static bool forceStart;
    private static int shownScene = -1;
    private static int shownRolls = -1;
    private static float pressed = -pressGap;

    private static readonly Dictionary<int, bool> leaveArmed = new Dictionary<int, bool>();
    private static readonly Dictionary<int, bool> startArmed = new Dictionary<int, bool>();

    public static bool local {
        get {
            return !GameLobby.isOnlineGame && !GameLobby.isPlayingAReplay;
        }
    }

    public static bool loading {
        get {
            return loadingField != null && (bool)loadingField.GetValue(null);
        }
    }

    public static bool stale {
        get {
            if (shownRolls >= 0 && shownRolls != Round.rollCount) return true;
            return shownScene >= 0 && SceneManager.GetActiveScene().handle != shownScene;
        }
    }

    private static bool continuing {
        get {
            return Features.autoContinue.Value && !GameLobby.isPlayingAReplay;
        }
    }

    public static bool menuOn {
        get {
            return Features.overwritePause.Value && local;
        }
    }

    public static bool leaveDown(Player player) {
        return (player.AbilityButton_2_IsDown_RAW() && !player.UsesKeyboardAndMouse) || player.SelectButton_isDown_RAW();
    }

    public static bool startDown(Player player) {
        return player.StartButton_isDown_RAW() || player.JumpButton_isDown_RAW();
    }

    public static void reset() {
        leaveArmed.Clear();
        startArmed.Clear();
    }

    public static void disarm() {
        foreach (var player in PlayerHandler.Get().PlayerList()) {
            leaveArmed[player.Id] = false;
            startArmed[player.Id] = false;
        }
    }

    private static bool armed(Dictionary<int, bool> map, int id, bool fallback) {
        bool value;
        return map.TryGetValue(id, out value) ? value : fallback;
    }

    public static void filter(Player player, bool leave, ref bool result) {
        if (!active) return;
        if (!leave && forceStart) {
            result = true;
            return;
        }
        if (!result) return;
        if (PauseMenu.open || SettingsMenu.blocking) {
            result = false;
            return;
        }
        if (leave) {
            if (menuOn || (Features.fixHeldLeave.Value && !armed(leaveArmed, player.Id, false))) result = false;
        }
        else if (menuOn && !armed(startArmed, player.Id, true)) result = false;
    }

    public static void update() {
        var players = PlayerHandler.Get().PlayerList();
        foreach (var player in players) {
            if (!leaveDown(player)) leaveArmed[player.Id] = true;
            if (!startDown(player)) startArmed[player.Id] = true;
        }
        if (menuOn && !stale && !PauseMenu.open && !PauseMenu.closedNow && !SettingsMenu.blocking && GameSession.IsInitialized()) {
            foreach (var player in players) {
                if (leaveDown(player) && armed(leaveArmed, player.Id, !Features.fixHeldLeave.Value)) {
                    PauseMenu.show(PauseMode.score);
                    break;
                }
            }
        }
        if (waiting(players)) {
            foreach (var player in players) {
                if (player.IsLocalPlayer && PauseMenu.scorePausePressed(player)) {
                    PauseMenu.show(PauseMode.score);
                    break;
                }
            }
        }
        forceStart = ready(players);
        if (forceStart && GameLobby.isOnlineGame) pressed = Time.unscaledTime;
        active = true;
    }

    private static bool ready(List<Player> players) {
        if (!continuing || loading || stale || showing > 0) return false;
        if (PauseMenu.open || PauseMenu.closedNow || SettingsMenu.blocking) return false;
        var online = GameLobby.isOnlineGame;
        if (online && PublicLobby.currentModded && !SteamManager.LocalPlayerIsLobbyOwner) return false;
        foreach (var player in players) {
            if ((!online || player.IsLocalPlayer) && player.HasAbilitySelectOpenend) return false;
        }
        return !online || Time.unscaledTime - pressed >= pressGap && othersReady(players);
    }

    private static bool waiting(List<Player> players) {
        if (!GameLobby.isOnlineGame || !PauseMenu.onlineOn || loading || stale || PauseMenu.open || PauseMenu.closedNow || SettingsMenu.blocking || !GameSession.IsInitialized()) return false;
        foreach (var player in players) {
            if (player.IsLocalPlayer && player.HasAbilitySelectOpenend) return false;
        }
        return !othersReady(players);
    }

    private static bool othersReady(List<Player> players) {
        var manager = SteamManager.instance;
        if (manager == null || manager.connectedPlayers == null) return false;
        foreach (var connection in manager.connectedPlayers) {
            if (connection.lobby_isReady) continue;
            var won = false;
            foreach (var player in players) {
                if (player.steamId.Value == connection.id.Value) won = player.WonThisRound;
            }
            if (!won) return false;
        }
        return true;
    }

    [HarmonyPatch(typeof(CharacterStatsList), "LateUpdate")]
    public static class Frame {
        [HarmonyPrefix]
        private static void prefix(CharacterStatsList __instance, GameObject ___nextLevelRef, GameObject ___changeAbilitiesRef) {
            update();
            if (!continuing) return;
            if (forceStart) shownTime(__instance) = Mathf.Max(shownTime(__instance), inputDelay(__instance));
            if (___nextLevelRef != null && ___nextLevelRef.activeSelf) ___nextLevelRef.SetActive(false);
            if (___changeAbilitiesRef != null && ___changeAbilitiesRef.activeSelf) ___changeAbilitiesRef.SetActive(false);
        }

        [HarmonyFinalizer]
        private static void finalizer() {
            active = false;
        }
    }

    [HarmonyPatch(typeof(CharacterStatsList), "OnEnable")]
    public static class Enable {
        [HarmonyPrefix]
        private static void prefix() {
            showing = 0;
        }

        [HarmonyPostfix]
        private static void postfix() {
            reset();
            shownScene = SceneManager.GetActiveScene().handle;
            shownRolls = Round.rollCount;
        }
    }

    [HarmonyPatch(typeof(CharacterStatsList), "DelayedActivate")]
    public static class HideButtons {
        [HarmonyPrefix]
        private static bool prefix(float __1, ref IEnumerator __result) {
            if (!continuing) return true;
            showing++;
            __result = wait(__1);
            return false;
        }

        private static IEnumerator wait(float delay) {
            yield return new WaitForSeconds(delay);
            showing--;
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.StartButton_isDown_RAW))]
    public static class Start {
        [HarmonyPostfix]
        private static void postfix(Player __instance, ref bool __result) {
            filter(__instance, false, ref __result);
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.JumpButton_isDown_RAW))]
    public static class Jump {
        [HarmonyPostfix]
        private static void postfix(Player __instance, ref bool __result) {
            filter(__instance, false, ref __result);
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.SelectButton_isDown_RAW))]
    public static class Select {
        [HarmonyPostfix]
        private static void postfix(Player __instance, ref bool __result) {
            filter(__instance, true, ref __result);
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.AbilityButton_2_IsDown_RAW))]
    public static class AbilityTwo {
        [HarmonyPostfix]
        private static void postfix(Player __instance, ref bool __result) {
            filter(__instance, true, ref __result);
        }
    }
}
