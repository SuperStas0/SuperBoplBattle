using BoplFixedMath;
using HarmonyLib;

namespace SuperBoplBattle;

public static class Cooldown {
    public static Fix scale(Fix value) {
        var tenths = Features.cooldownTenths.Value;
        if (tenths == 10 || GameLobby.isOnlineGame || GameLobby.isPlayingAReplay) return value;
        if (value <= Fix.Zero || value >= (Fix)1000L) return value;
        var result = value * (Fix)(long)tenths / (Fix)10L;
        if (result <= Fix.Zero) return (Fix)0.001;
        return result;
    }
}

[HarmonyPatch(typeof(Ability), nameof(Ability.GetCooldown))]
public static class AbilityCooldownPatch {
    [HarmonyPostfix]
    private static void postfix(ref Fix __result) {
        __result = Cooldown.scale(__result);
    }
}

[HarmonyPatch(typeof(InstantAbility), nameof(InstantAbility.GetCooldown))]
public static class InstantCooldownPatch {
    [HarmonyPostfix]
    private static void postfix(ref Fix __result) {
        __result = Cooldown.scale(__result);
    }
}
