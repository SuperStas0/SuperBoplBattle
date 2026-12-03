using System.Collections.Generic;
using HarmonyLib;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(GameSessionHandler), "SpawnPlayers")]
public static class OffensiveStart {
    private class Slot {
        public int player;
        public bool last;
        public bool allRandom;
    }

    private static readonly List<Slot> slots = new List<Slot>();
    private static readonly List<bool> covered = new List<bool>();
    private static readonly List<bool> offensive = new List<bool>();
    private static int cursor;
    private static bool extra;
    private static bool active;

    public static NamedSprite? next(NamedSpriteList full, NamedSpriteList demo) {
        if (!active) return null;
        if (extra) {
            extra = false;
            return null;
        }
        if (cursor >= slots.Count) return null;
        var slot = slots[cursor++];
        NamedSprite? picked = null;
        if (slot.last && !covered[slot.player] && !offensive[slot.player]) picked = AbilityRoll.pickOffensive(full, demo);
        if (!picked.HasValue) picked = AbilityRoll.pick(full, demo, null);
        if (picked.Value.isOffensiveAbility) offensive[slot.player] = true;
        if (slot.last && slot.allRandom && !offensive[slot.player]) extra = true;
        return picked;
    }

    [HarmonyPriority(Priority.Low)]
    [HarmonyPrefix]
    private static void prefix() {
        slots.Clear();
        covered.Clear();
        offensive.Clear();
        cursor = 0;
        extra = false;
        active = Round.local && Features.guaranteeOffense.Value;
        if (!active) return;
        var players = PlayerHandler.Get().PlayerList();
        for (var i = 0; i < players.Count; i++) {
            var abilities = players[i].Abilities;
            var lastRandom = -1;
            var fixedOffensive = false;
            var allRandom = true;
            for (var k = 0; k < abilities.Count; k++) {
                if (abilities[k].GetComponent<RandomAbility>() != null) lastRandom = k;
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
                slot.last = k == lastRandom;
                slot.allRandom = allRandom;
                slots.Add(slot);
            }
        }
    }

    [HarmonyFinalizer]
    private static void finalizer() {
        active = false;
        slots.Clear();
    }
}
