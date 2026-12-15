using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using Steamworks;

namespace SuperBoplBattle;

public static class LeaveToLobby {
    private const string menuScene = "MainMenu";
    private const string lobbyScene = "ChSelect_online";

    private static string target() {
        var manager = SteamManager.instance;
        if (!GameLobby.isOnlineGame || GameLobby.isPlayingAReplay || manager == null || !SteamClient.IsValid) return menuScene;
        foreach (var player in manager.connectedPlayers) {
            player.Close();
            player.Connected = false;
        }
        manager.connectedPlayers.Clear();
        GameSession.inMenus = true;
        return lobbyScene;
    }

    [HarmonyPatch(typeof(GameSessionHandler), nameof(GameSessionHandler.LeaveGame))]
    public static class Leave {
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> transpiler(IEnumerable<CodeInstruction> instructions) {
            var method = AccessTools.Method(typeof(LeaveToLobby), nameof(target));
            foreach (var instruction in instructions) {
                if (instruction.opcode == OpCodes.Ldstr && instruction.operand as string == menuScene) {
                    yield return new CodeInstruction(OpCodes.Call, method).MoveLabelsFrom(instruction);
                    continue;
                }
                yield return instruction;
            }
        }
    }
}
