using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(CharacterSelectHandler), "TryStartGame_inner")]
public static class StartBlockPatch {
    private static float lastSound = -10f;

    [HarmonyPrefix]
    private static bool prefix() {
        if (!Features.bans.Value || !BannedAbilities.allBanned(SteamManager.instance.abilityIcons)) return true;
        if (Time.unscaledTime - lastSound > 0.5f) {
            lastSound = Time.unscaledTime;
            AudioManager.Get()?.Play("decline");
        }
        return false;
    }
}
