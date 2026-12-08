using System.Collections.Generic;
using HarmonyLib;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(GameSessionHandler), "SpawnPlayers")]
public static class OffensiveStart {
    private class Slot {
        public int player;
        public int index;
        public bool last;
        public bool allRandom;
    }

    private static readonly List<Slot> slots = new List<Slot>();
    private static readonly List<bool> covered = new List<bool>();
    private static readonly List<bool> offensive = new List<bool>();
    private static readonly NamedSprite?[] shared = new NamedSprite?[3];
    private static int cursor;
    private static int extraIndex = -1;
    private static bool active;
    private static bool guarantee;
    private static bool mirror;

    public static NamedSprite? next(NamedSpriteList full, NamedSpriteList demo) {
        if (!active) return null;
        if (extraIndex >= 0) {
            var index = extraIndex;
            extraIndex = -1;
            return mirror && index < shared.Length ? shared[index] : null;
        }
        if (cursor >= slots.Count) return null;
        var slot = slots[cursor++];
        NamedSprite? picked = null;
        if (mirror && slot.index < shared.Length) picked = shared[slot.index];
        else if (guarantee && slot.last && !covered[slot.player] && !offensive[slot.player]) picked = AbilityRoll.pickOffensive(full, demo);
        if (!picked.HasValue) picked = AbilityRoll.pick(full, demo, null);
        if (picked.Value.isOffensiveAbility) offensive[slot.player] = true;
        if (slot.last && slot.allRandom && !offensive[slot.player]) extraIndex = slot.index;
        return picked;
    }

    [HarmonyPriority(Priority.Low)]
    [HarmonyPrefix]
    private static void prefix() {
        slots.Clear();
        covered.Clear();
        offensive.Clear();
        cursor = 0;
        extraIndex = -1;
        guarantee = Round.modded && Features.guaranteeOffense.Value;
        mirror = Round.modded && Features.randomMirror.Value;
        active = guarantee || mirror;
        Mirror.reset(mirror);
        if (!active) return;
        RandomAbility source = null;
        var players = PlayerHandler.Get().PlayerList();
        for (var i = 0; i < players.Count; i++) {
            var abilities = players[i].Abilities;
            var lastRandom = -1;
            var fixedOffensive = false;
            var allRandom = true;
            for (var k = 0; k < abilities.Count; k++) {
                var random = abilities[k].GetComponent<RandomAbility>();
                if (random != null) {
                    lastRandom = k;
                    if (source == null) source = random;
                }
                else {
                    allRandom = false;
                    if (AbilityRoll.isOffensive(abilities[k])) fixedOffensive = true;
                }
            }
            covered.Add(fixedOffensive);
            offensive.Add(false);
            for (var k = 0; k < abilities.Count; k++) {
                if (abilities[k].GetComponent<RandomAbility>() == null) continue;
                var slot = new Slot();
                slot.player = i;
                slot.index = k;
                slot.last = k == lastRandom;
                slot.allRandom = allRandom;
                slots.Add(slot);
            }
        }
        if (mirror && source != null) rollShared(source.abilityIcons, source.abilityIcons_demo);
    }

    private static void rollShared(NamedSpriteList full, NamedSpriteList demo) {
        for (var i = 0; i < shared.Length; i++) {
            shared[i] = null;
        }
        foreach (var slot in slots) {
            if (slot.index < shared.Length && !shared[slot.index].HasValue) shared[slot.index] = AbilityRoll.pick(full, demo, null);
        }
        if (!guarantee) return;
        for (var player = 0; player < covered.Count; player++) {
            if (covered[player]) continue;
            var last = -1;
            var found = false;
            foreach (var slot in slots) {
                if (slot.player != player || slot.index >= shared.Length) continue;
                if (shared[slot.index].Value.isOffensiveAbility) found = true;
                if (slot.last) last = slot.index;
            }
            if (found || last < 0) continue;
            var picked = AbilityRoll.pickOffensive(full, demo);
            if (picked.HasValue) shared[last] = picked;
        }
    }

    [HarmonyFinalizer]
    private static void finalizer() {
        active = false;
        slots.Clear();
    }
}
