using System.Collections.Generic;
using BoplFixedMath;
using HarmonyLib;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(SlimeController), "OldUpdate")]
public static class AirJumps {
    private static readonly Dictionary<int, int> used = new Dictionary<int, int>();
    private static readonly HashSet<int> queued = new HashSet<int>();
    private static readonly AccessTools.FieldRef<PlayerBody, RopeBody> rope = AccessTools.FieldRefAccess<PlayerBody, RopeBody>("ropeBody");

    [HarmonyPrefix]
    private static void prefix(SlimeController __instance, PlayerPhysics ___playerPhysics, PlayerBody ___body, bool ___suppressInput) {
        var id = __instance.GetPlayerId();
        if (___playerPhysics.IsGrounded()) {
            used[id] = 0;
            queued.Remove(id);
            return;
        }
        var extra = Round.jumpCount - 1;
        if (extra <= 0 || ___suppressInput || rope(___body) != null) return;
        var player = PlayerHandler.Get().GetPlayer(id);
        var pressed = queued.Remove(id);
        if (player == null || !player.jumpButton_PressedThisFrame() && !pressed) return;
        int count;
        used.TryGetValue(id, out count);
        if (count >= extra) return;
        used[id] = count + 1;
        var lift = Fix.Min(Fix.One, (Fix)2L / ___playerPhysics.jumpNormalScaleFactor);
        var strength = ___playerPhysics.jumpStrength * (Fix)System.Math.Sqrt(Round.jumpMultiplier);
        ___body.selfImposedVelocity = new Vec2(___body.selfImposedVelocity.x, lift * strength);
        AudioManager.Get().Play("slimeJump" + id);
    }

    public static void queue(int id) {
        if (Round.jumpCount > 1) queued.Add(id);
    }
}
