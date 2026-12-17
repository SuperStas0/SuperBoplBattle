using System.Collections.Generic;
using System.Reflection;
using BoplFixedMath;
using HarmonyLib;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(MeteorSmash), nameof(MeteorSmash.UpdateSim))]
public static class MeteorCancel {
    private const int rising = 1;
    private const int holding = 2;
    private static readonly FieldInfo state = AccessTools.Field(typeof(MeteorSmash), "state");
    private static readonly Dictionary<int, Ability> held = new Dictionary<int, Ability>();

    [HarmonyPrefix]
    private static bool prefix(MeteorSmash __instance, Player ___player, PlayerBody ___body, PlayerPhysics ___physics, FixTransform ___fixTrans, ref Vec2 ___prevOffset, bool ___hasEnteredAbility, Fix ___timePassed, Ability ___ability) {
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
        if (___ability != null) held[___player.Id] = ___ability;
        __instance.ExitAbility(info);
        return false;
    }

    public static bool blocked(SlimeController controller, int index) {
        Ability ability;
        if (!held.TryGetValue(controller.playerNumber, out ability)) return false;
        if (index >= controller.abilities.Count || controller.abilities[index] != ability) return false;
        var player = PlayerHandler.Get().GetPlayer(controller.playerNumber);
        if (player != null && player.AbilityButtonIsDown(index)) return true;
        held.Remove(controller.playerNumber);
        return false;
    }
}

[HarmonyPatch(typeof(SlimeController), "isAbilityCastable")]
public static class MeteorRecastPatch {
    [HarmonyPostfix]
    private static void postfix(SlimeController __instance, int abilityIndex, ref bool __result) {
        if (__result && MeteorCancel.blocked(__instance, abilityIndex)) __result = false;
    }
}
