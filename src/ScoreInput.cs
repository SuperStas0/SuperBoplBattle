using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace SuperBoplBattle;

public static class ScoreInput {
    public static bool active;

    private static readonly Dictionary<int, bool> leaveArmed = new Dictionary<int, bool>();
    private static readonly Dictionary<int, bool> startArmed = new Dictionary<int, bool>();
    private static readonly FieldInfo loading = typeof(CharacterStatsList).GetField("isLoading", BindingFlags.NonPublic | BindingFlags.Static);

    public static bool local {
        get {
            return !GameLobby.isOnlineGame && !GameLobby.isPlayingAReplay;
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
        if (!active || !result) return;
        if (PauseMenu.open) {
            result = false;
            return;
        }
        if (!local) return;
        if (leave) {
            if (menuOn || (Features.fixHeldLeave.Value && !armed(leaveArmed, player.Id, false))) result = false;
        }
        else if (menuOn && !armed(startArmed, player.Id, true)) result = false;
    }

    public static void update(CharacterStatsList list, float idle) {
        var players = PlayerHandler.Get().PlayerList();
        foreach (var player in players) {
            if (!leaveDown(player)) leaveArmed[player.Id] = true;
            if (!startDown(player)) startArmed[player.Id] = true;
        }
        if (menuOn && !PauseMenu.open && !PauseMenu.closedNow && !(bool)loading.GetValue(null) && idle > list.TimeBeforeInputsAreAllowed && GameSession.IsInitialized()) {
            foreach (var player in players) {
                if (leaveDown(player) && armed(leaveArmed, player.Id, !Features.fixHeldLeave.Value)) {
                    PauseMenu.show(PauseMode.score);
                    break;
                }
            }
        }
        active = true;
    }

    [HarmonyPatch(typeof(CharacterStatsList), "LateUpdate")]
    public static class Frame {
        [HarmonyPrefix]
        private static void prefix(CharacterStatsList __instance, float ___timeSinceDisabled) {
            update(__instance, ___timeSinceDisabled);
        }

        [HarmonyFinalizer]
        private static void finalizer() {
            active = false;
        }
    }

    [HarmonyPatch(typeof(CharacterStatsList), "OnEnable")]
    public static class Enable {
        [HarmonyPostfix]
        private static void postfix() {
            reset();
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
