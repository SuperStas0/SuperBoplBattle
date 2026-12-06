using System.Collections.Generic;
using UnityEngine;

namespace SuperBoplBattle;

public static class AbilityRoll {
    private const int firstRollable = 2;

    private static List<int> rollable(NamedSpriteList list, int limit, Sprite excluded) {
        var all = new List<int>();
        var allowed = new List<int>();
        for (var i = firstRollable; i < limit; i++) {
            if (excluded != null && list.sprites[i].sprite == excluded) continue;
            all.Add(i);
            if (!Features.bans.Value || !BannedAbilities.contains(list.sprites[i].name)) allowed.Add(i);
        }
        if (allowed.Count > 0) return allowed;
        if (all.Count > 0) return all;
        for (var i = firstRollable; i < limit; i++) {
            all.Add(i);
        }
        return all;
    }

    public static NamedSprite pick(NamedSpriteList full, NamedSpriteList demo, Sprite excluded) {
        var list = SteamManager.instance != null && SteamManager.instance.dlc.HasDLC() ? full : demo;
        var candidates = rollable(list, list.sprites.Count, excluded);
        return list.sprites[candidates[Updater.RandomInt(0, candidates.Count)]];
    }

    public static NamedSprite pick(NamedSpriteList list, System.Random source) {
        var candidates = rollable(list, list.sprites.Count, null);
        return list.sprites[candidates[source.Next(candidates.Count)]];
    }

    public static NamedSprite? pickOffensive(NamedSpriteList full, NamedSpriteList demo) {
        var list = SteamManager.instance != null && SteamManager.instance.dlc.HasDLC() ? full : demo;
        var candidates = new List<int>();
        for (var i = firstRollable; i < list.sprites.Count; i++) {
            if (!list.sprites[i].isOffensiveAbility) continue;
            if (Features.bans.Value && BannedAbilities.contains(list.sprites[i].name)) continue;
            candidates.Add(i);
        }
        if (candidates.Count == 0) return null;
        return list.sprites[candidates[Updater.RandomInt(0, candidates.Count)]];
    }

    public static bool isOffensive(GameObject prefab) {
        if (prefab == null || SteamManager.instance == null) return false;
        foreach (var entry in SteamManager.instance.abilityIcons.sprites) {
            if (entry.associatedGameObject != null && entry.associatedGameObject.name == prefab.name) return entry.isOffensiveAbility;
        }
        return false;
    }
}
