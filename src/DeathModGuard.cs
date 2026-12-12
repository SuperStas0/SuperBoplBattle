using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace SuperBoplBattle;

public static class DeathModGuard {
    private const string guid = "lofen.dumbWaysToDie";
    private const string patchType = "DumbWaysToDie.Patch";

    private static readonly HashSet<string> reported = new HashSet<string>();

    public static void apply(Harmony harmony) {
        if (!Chainloader.PluginInfos.TryGetValue(guid, out var info) || info.Instance == null) return;
        var type = info.Instance.GetType().Assembly.GetType(patchType, false);
        if (type == null) return;
        var guard = new HarmonyMethod(AccessTools.Method(typeof(DeathModGuard), nameof(swallow)));
        foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly)) {
            if (method.IsGenericMethodDefinition) continue;
            try {
                harmony.Patch(method, finalizer: guard);
            }
            catch (Exception error) {
                Plugin.log.LogWarning("DumbWaysToDie guard: " + method.Name + ": " + error.Message);
            }
        }
    }

    private static Exception swallow(Exception __exception, MethodBase __originalMethod) {
        if (__exception != null && reported.Add(__originalMethod.Name)) Plugin.log.LogWarning("DumbWaysToDie error caught in " + __originalMethod.Name + ": " + __exception);
        return null;
    }
}
