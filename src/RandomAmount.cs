using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(Settings), nameof(Settings.NumberOfAbilities), MethodType.Getter)]
public static class RandomAmountGetter {
    private static bool reading;

    public static int stored(Settings settings) {
        reading = true;
        try {
            return settings.NumberOfAbilities;
        }
        finally {
            reading = false;
        }
    }

    [HarmonyPostfix]
    private static void postfix(ref int __result) {
        if (reading) return;
        var rolled = Round.abilityCount;
        if (rolled > 0) __result = rolled;
    }
}

[HarmonyPatch(typeof(GameSessionHandler), "SpawnPlayers")]
public static class RandomAmountSpawn {
    public class Saved {
        public Player player;
        public List<GameObject> abilities;
        public List<Sprite> icons;
        public List<Sprite> trimmed;
    }

    [HarmonyPrefix]
    private static void prefix(GameSessionHandler __instance, out List<Saved> __state) {
        __state = null;
        if (!Round.modded || Settings.Get() == null) return;
        var count = Mathf.Clamp(Settings.Get().NumberOfAbilities, 1, 3);
        var list = __instance.PlayerPrefab.abilityIcons;
        var index = JoinRandomizer.indexIn(list);
        __state = new List<Saved>();
        foreach (var player in PlayerHandler.Get().PlayerList()) {
            if (index >= 0) {
                var entry = list.sprites[index];
                while (player.Abilities.Count < count) {
                    player.Abilities.Add(entry.associatedGameObject);
                }
                while (player.AbilityIcons.Count < count) {
                    player.AbilityIcons.Add(entry.sprite);
                }
            }
            if (player.Abilities.Count <= count) continue;
            var saved = new Saved();
            saved.player = player;
            saved.abilities = player.Abilities;
            saved.icons = player.AbilityIcons;
            player.Abilities = saved.abilities.GetRange(0, count);
            saved.trimmed = saved.icons.GetRange(0, Mathf.Min(count, saved.icons.Count));
            player.AbilityIcons = saved.trimmed;
            __state.Add(saved);
        }
    }

    [HarmonyPostfix]
    private static void postfix(List<Saved> __state) {
        if (__state == null) return;
        foreach (var saved in __state) {
            for (var i = 0; i < saved.trimmed.Count; i++) {
                saved.icons[i] = saved.trimmed[i];
            }
            saved.player.Abilities = saved.abilities;
            saved.player.AbilityIcons = saved.icons;
        }
    }
}
