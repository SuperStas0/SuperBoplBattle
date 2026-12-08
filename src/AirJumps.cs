using System.Collections.Generic;
using HarmonyLib;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(SlimeController), "OldUpdate")]
public static class AirJumps {
    private static readonly Dictionary<int, int> used = new Dictionary<int, int>();

    [HarmonyPrefix]
    private static void prefix(SlimeController __instance, PlayerPhysics ___playerPhysics, bool ___suppressInput) {
        var id = __instance.GetPlayerId();
        if (___playerPhysics.IsGrounded()) {
            used[id] = 0;
            return;
        }
        var extra = Round.jumpCount - 1;
        if (extra <= 0 || ___suppressInput) return;
        var player = PlayerHandler.Get().GetPlayer(id);
        if (player == null || !player.jumpButton_PressedThisFrame()) return;
        int count;
        used.TryGetValue(id, out count);
        if (count >= extra) return;
        used[id] = count + 1;
        ___playerPhysics.Jump();
    }
}
