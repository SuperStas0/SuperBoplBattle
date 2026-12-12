using System.Reflection;
using BoplFixedMath;
using HarmonyLib;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(MeteorSmash), nameof(MeteorSmash.UpdateSim))]
public static class MeteorCancel {
    private const int rising = 1;
    private const int holding = 2;
    private static readonly FieldInfo state = AccessTools.Field(typeof(MeteorSmash), "state");

    [HarmonyPrefix]
    private static bool prefix(MeteorSmash __instance, Player ___player, PlayerBody ___body, PlayerPhysics ___physics, FixTransform ___fixTrans, ref Vec2 ___prevOffset, bool ___hasEnteredAbility, Fix ___timePassed) {
        if (!Round.modded || !AbilitySettings.meteorCancel.Value || !___hasEnteredAbility || ___player == null || ___timePassed <= Fix.Zero) return true;
        var current = System.Convert.ToInt32(state.GetValue(__instance));
        if (current != rising && current != holding) return true;
        if (!___player.jumpButton_PressedThisFrame()) return true;
        ___fixTrans.position = ___fixTrans.position - ___prevOffset;
        ___prevOffset = Vec2.zero;
        var info = new AbilityExitInfo();
        info.groundedSpeed = Fix.Zero;
        info.isFacingRight = true;
        info.selfImposedVelocity = Vec2.zero;
        info.externalVelocity = ___body.externalVelocity;
        info.isGrounded = false;
        info.justlanded = false;
        info.currentlyAttachedGround = null;
        info.position = ___body.position;
        info.radius = ___physics.radius;
        AirJumps.queue(___player.Id);
        __instance.ExitAbility(info);
        return false;
    }
}
