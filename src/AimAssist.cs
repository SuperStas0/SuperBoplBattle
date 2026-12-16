using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

public static class AimAssist {
    private class State {
        public int held;
    }

    private const float mouseRadius = 4f;
    private const float stickAngle = 75f;

    private static readonly ConditionalWeakTable<InputUpdater, State> states = new ConditionalWeakTable<InputUpdater, State>();
    private static readonly AccessTools.FieldRef<InputUpdater, Player> linkedPlayer = AccessTools.FieldRefAccess<InputUpdater, Player>("linkedPlayer");
    private static readonly Dictionary<GameObject, bool> assisted = new Dictionary<GameObject, bool>();

    public static void apply(InputUpdater updater, bool keys, bool ability0, bool ability1, bool ability2, ref byte angle) {
        var player = linkedPlayer(updater);
        if (!Features.aimAssist.Value || player == null) return;
        var state = states.GetOrCreateValue(updater);
        var held = (ability0 ? 1 : 0) | (ability1 ? 2 : 0) | (ability2 ? 4 : 0);
        var active = held | state.held;
        state.held = held;
        if (active == 0 || !player.IsAlive || !usesAssisted(player, active)) return;
        var origin = (Vector2)player.Position;
        Vector2 target;
        if (player.UsesKeyboardAndMouse && !keys) {
            if (!nearCursor(player, out target)) return;
        }
        else {
            if (angle == 0 || !nearDirection(player, origin, direction(angle), out target)) return;
        }
        var aim = target - origin;
        if (aim.sqrMagnitude < 0.0001f) return;
        angle = toByte(aim);
    }

    private static bool usesAssisted(Player player, int buttons) {
        var slots = player.CurrentAbilities;
        if (slots == null) return false;
        for (var i = 0; i < 3 && i < slots.Count; i++) {
            if ((buttons & (1 << i)) != 0 && isAssisted(slots[i])) return true;
        }
        return false;
    }

    private static bool isAssisted(GameObject prefab) {
        if (prefab == null) return false;
        bool value;
        if (assisted.TryGetValue(prefab, out value)) return value;
        var gun = prefab.GetComponentInChildren<GunTransform>(true) != null;
        var ray = prefab.GetComponentInChildren<ShootScaleChange>(true) != null || prefab.GetComponentInChildren<ShootQuantum>(true) != null;
        value = gun && ray || prefab.GetComponentInChildren<HookshotInstant>(true) != null;
        assisted[prefab] = value;
        return value;
    }

    private static bool valid(Player player, Player other) {
        if (other == null || other == player || other.Id == player.Id || !other.IsAlive) return false;
        return !other.isInvisible || GameLobby.isOnlineGame;
    }

    private static bool nearCursor(Player player, out Vector2 target) {
        target = Vector2.zero;
        var cursor = player.mouseWorldPos;
        var best = float.MaxValue;
        foreach (var other in PlayerHandler.Get().PlayerList()) {
            if (!valid(player, other)) continue;
            var position = (Vector2)other.Position;
            var distance = (position - cursor).magnitude;
            if (distance > mouseRadius + 2f * (float)other.Scale || distance >= best) continue;
            best = distance;
            target = position;
        }
        return best < float.MaxValue;
    }

    private static bool nearDirection(Player player, Vector2 origin, Vector2 aim, out Vector2 target) {
        target = Vector2.zero;
        var best = stickAngle;
        var found = false;
        foreach (var other in PlayerHandler.Get().PlayerList()) {
            if (!valid(player, other)) continue;
            var position = (Vector2)other.Position;
            var offset = position - origin;
            if (offset.sqrMagnitude < 0.0001f) continue;
            var difference = Vector2.Angle(aim, offset);
            if (difference > best) continue;
            best = difference;
            target = position;
            found = true;
        }
        return found;
    }

    private static Vector2 direction(byte angle) {
        var radians = Mathf.PI * 2f * (angle - 1) / 255f;
        return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
    }

    private static byte toByte(Vector2 aim) {
        var radians = Mathf.Atan2(aim.y, aim.x);
        if (radians < 0f) radians += Mathf.PI * 2f;
        var index = Mathf.RoundToInt(radians / (Mathf.PI * 2f) * 255f) % 255;
        return (byte)(index + 1);
    }
}
