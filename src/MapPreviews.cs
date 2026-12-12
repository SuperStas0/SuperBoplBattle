using System;
using System.Reflection;
using UnityEngine;

namespace SuperBoplBattle;

public static class MapPreviews {
    private const string typeName = "PMod.MapPreviewGenerator.PreviewLibrary";

    private static bool resolved;
    private static MethodInfo ensure;
    private static MethodInfo fetch;
    private static MethodInfo check;
    private static MethodInfo ensureCustom;
    private static MethodInfo fetchCustom;

    private static bool ready() {
        if (!resolved) {
            resolved = true;
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies()) {
                var type = assembly.GetType(typeName, false);
                if (type == null) continue;
                ensure = type.GetMethod("EnsurePrepared", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(int) }, null);
                fetch = type.GetMethod("TryGetSprite", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(int), typeof(Sprite).MakeByRefType() }, null);
                check = type.GetMethod("HasRealPreview", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(int) }, null);
                ensureCustom = type.GetMethod("EnsureCustomPrepared", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(int) }, null);
                fetchCustom = type.GetMethod("TryGetCustomSprite", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(int), typeof(Sprite).MakeByRefType() }, null);
                break;
            }
            if (ensure == null || fetch == null || check == null) ensure = null;
        }
        return ensure != null;
    }

    private static object call(MethodInfo method, object[] arguments) {
        try {
            return method.Invoke(null, arguments);
        }
        catch (Exception error) {
            ensure = null;
            Plugin.log.LogWarning("MapPreviewGenerator: " + error.Message);
            return null;
        }
    }

    public static void prepare(int level) {
        if (ready()) call(ensure, new object[] { level });
    }

    public static Sprite sprite(int level) {
        if (!ready()) return null;
        var arguments = new object[] { level, null };
        return call(fetch, arguments) is bool found && found ? arguments[1] as Sprite : null;
    }

    public static Sprite customSprite(int index) {
        if (!ready() || ensureCustom == null || fetchCustom == null) return null;
        call(ensureCustom, new object[] { index });
        var arguments = new object[] { index, null };
        return ready() && call(fetchCustom, arguments) is bool found && found ? arguments[1] as Sprite : null;
    }

    public static bool real(int level) {
        if (!ready()) return false;
        return call(check, new object[] { level }) is bool found && found;
    }
}
