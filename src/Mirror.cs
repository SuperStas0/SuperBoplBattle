using System.Collections.Generic;
using UnityEngine;

namespace SuperBoplBattle;

public static class Mirror {
    private const int attempts = 50;

    private static readonly Dictionary<int, System.Random> streams = new Dictionary<int, System.Random>();
    private static bool on;
    private static int seed;

    public static bool active {
        get {
            return on && Round.rerollActive;
        }
    }

    public static void reset(bool enabled) {
        on = enabled;
        streams.Clear();
        if (enabled) seed = Updater.RandomInt(0, int.MaxValue);
    }

    public static NamedSprite pick(int player, int slot, NamedSpriteList list, Sprite excluded) {
        var key = player * 8 + slot;
        System.Random stream;
        if (!streams.TryGetValue(key, out stream)) {
            stream = new System.Random(seed + slot * 7919);
            streams[key] = stream;
        }
        var picked = AbilityRoll.pick(list, stream);
        for (var i = 0; i < attempts && excluded != null && picked.sprite == excluded; i++) {
            picked = AbilityRoll.pick(list, stream);
        }
        return picked;
    }
}
