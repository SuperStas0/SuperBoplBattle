using System.Reflection;
using System.Runtime.CompilerServices;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

public static class KeyboardAim {
    private class State {
        public bool keys;
        public int held;
        public int fresh;
        public bool aiming;
        public Vector2 mouse;
        public Vector2 direction = Vector2.right;
        public float released = -1f;
    }

    private const float mouseMoved = 0.25f;
    private const float releaseGrace = 0.1f;

    private static readonly ConditionalWeakTable<InputUpdater, State> states = new ConditionalWeakTable<InputUpdater, State>();
    private static readonly AccessTools.FieldRef<InputUpdater, Vector2> mousePos = AccessTools.FieldRefAccess<InputUpdater, Vector2>("mousePos");
    private static readonly AccessTools.FieldRef<InputUpdater, Player> linkedPlayer = AccessTools.FieldRefAccess<InputUpdater, Player>("linkedPlayer");
    private static readonly MethodInfo angleByte = AccessTools.Method(AccessTools.Inner(typeof(Player), "InputProfile"), "JoyStickAngleByteFromVector");

    public static InputUpdater updating;

    public static bool apply(InputUpdater updater, bool ability0, bool ability1, bool ability2, bool up, bool left, bool down, bool right, ref byte angle) {
        var player = linkedPlayer(updater);
        if (!Features.keyboardAim.Value || player == null || !player.UsesKeyboardAndMouse) return false;
        var state = states.GetOrCreateValue(updater);
        var mouse = mousePos(updater);
        var moved = (mouse - state.mouse).sqrMagnitude > mouseMoved;
        state.mouse = mouse;
        var mask = (up ? 1 : 0) | (left ? 2 : 0) | (down ? 4 : 0) | (right ? 8 : 0);
        var anyAbility = ability0 || ability1 || ability2;
        var pressed = mask & ~state.held;
        var started = anyAbility && !state.aiming;
        if (started) state.fresh = 0;
        if (anyAbility) state.fresh |= pressed;
        var before = state.fresh;
        state.fresh &= mask;
        if (pressed != 0 || started) state.released = -1f;
        else if (state.fresh != before) state.released = Time.unscaledTime;
        state.held = mask;
        state.aiming = anyAbility;
        if (pressed != 0 && anyAbility) state.keys = true;
        else if (state.keys && state.fresh == 0 && (moved || started)) state.keys = false;
        if (!state.keys) return false;
        var x = ((state.fresh & 8) != 0 ? 1f : 0f) - ((state.fresh & 2) != 0 ? 1f : 0f);
        var y = ((state.fresh & 1) != 0 ? 1f : 0f) - ((state.fresh & 4) != 0 ? 1f : 0f);
        var settled = state.released < 0f || Time.unscaledTime - state.released >= releaseGrace;
        if ((x != 0f || y != 0f) && settled) state.direction = new Vector2(x, y).normalized;
        angle = (byte)angleByte.Invoke(null, new object[] { (Vec2)state.direction });
        return true;
    }
}

[HarmonyPatch(typeof(InputUpdater), "Update")]
public static class KeyboardAimUpdatePatch {
    [HarmonyPrefix]
    private static void prefix(InputUpdater __instance) {
        KeyboardAim.updating = __instance;
    }

    [HarmonyFinalizer]
    private static void finalizer() {
        KeyboardAim.updating = null;
    }
}

[HarmonyPatch(typeof(Player), nameof(Player.ForceSetInputProfile))]
public static class KeyboardAimProfilePatch {
    [HarmonyPrefix]
    private static void prefix(bool __3, bool __4, bool __5, ref byte __6, bool __7, bool __8, bool __9, bool __10) {
        if (KeyboardAim.updating == null) return;
        var keys = KeyboardAim.apply(KeyboardAim.updating, __3, __4, __5, __7, __8, __9, __10, ref __6);
        AimAssist.apply(KeyboardAim.updating, keys, __3, __4, __5, ref __6);
    }
}
