using System;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace SuperBoplBattle;

public static class CloneDeathFix {
    private const string guid = "com.AbilityAPITeam.AbilityAPI";
    private const string patchType = "AbilityApi.Internal.Plugin+PlayerCollisionPatchOnKill";

    public static void apply(Harmony harmony) {
        if (!Chainloader.PluginInfos.TryGetValue(guid, out var info) || info.Instance == null) return;
        try {
            var type = info.Instance.GetType().Assembly.GetType(patchType, false);
            var prefix = type == null ? null : AccessTools.Method(type, "Prefix");
            var original = AccessTools.Method(typeof(PlayerCollision), nameof(PlayerCollision.killPlayer));
            if (prefix == null || original == null) {
                Plugin.log.LogWarning("Ability Api clone death fix: kill patch not found");
                return;
            }
            harmony.Unpatch(original, prefix);
        }
        catch (Exception error) {
            Plugin.log.LogWarning("Ability Api clone death fix: " + error.Message);
        }
    }
}
