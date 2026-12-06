using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(CharacterSelectHandler), "TryStartGame_inner")]
public static class StartBlockPatch {
    private static float lastSound = -10f;

    [HarmonyPrefix]
    private static bool prefix() {
        var manager = SteamManager.instance;
        if (!Features.bans.Value || manager == null || manager.abilityIcons == null || !BannedAbilities.allBanned(manager.abilityIcons)) return true;
        if (Time.unscaledTime - lastSound > 0.5f) {
            lastSound = Time.unscaledTime;
            var audio = AudioManager.Get();
            if (audio != null) audio.Play("decline");
        }
        return false;
    }
}
