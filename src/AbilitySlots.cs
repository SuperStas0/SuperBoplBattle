using System.Runtime.CompilerServices;
using UnityEngine;

namespace SuperBoplBattle;

public static class AbilitySlots {
    private static readonly ConditionalWeakTable<SlimeController, object> arranged = new ConditionalWeakTable<SlimeController, object>();

    public static int cap(SlimeController slime) {
        if (slime.isAbilitylessClone) return 1;
        return Mathf.Clamp(Settings.Get().NumberOfAbilities, 1, 3);
    }

    private static int pressed(Player player, int limit, int index) {
        if (limit == 1 && index == 0) {
            for (var button = 0; button < 3; button++) {
                if (player.AbilityButtonIsDown(button)) return button;
            }
            return -1;
        }
        if (limit == 2 && index == 1) {
            if (player.AbilityButtonIsDown(2)) return 2;
            return player.AbilityButtonIsDown(1) ? 1 : -1;
        }
        return player.AbilityButtonIsDown(index) ? index : -1;
    }

    public static bool buttonDown(Player player, int index, SlimeController slime) {
        if (!Round.modded) return player.AbilityButtonIsDown(index);
        return pressed(player, cap(slime), index) >= 0;
    }

    public static int usedButton(SlimeController slime, int index) {
        if (!Round.modded) return index;
        var button = pressed(PlayerHandler.Get().GetPlayer(slime.playerNumber), cap(slime), index);
        return button >= 0 ? button : index;
    }

    public static void arrange(SlimeController slime) {
        if (slime == null || !Round.modded) return;
        object seen;
        if (arranged.TryGetValue(slime, out seen)) return;
        arranged.Add(slime, new object());
        var limit = cap(slime);
        var indicators = slime.AbilityReadyIndicators;
        if (limit >= 3 || indicators == null || indicators.Length != 3) return;
        swap(indicators, limit == 1 ? 0 : 1, 2);
    }

    private static void swap(AbilityReadyIndicator[] indicators, int first, int second) {
        var a = indicators[first];
        var b = indicators[second];
        if (a == null || b == null) return;
        var spriteA = a.GetPrimarySprite();
        var spriteB = b.GetPrimarySprite();
        var activeA = a.gameObject.activeSelf;
        var activeB = b.gameObject.activeSelf;
        indicators[first] = b;
        indicators[second] = a;
        b.gameObject.SetActive(activeA);
        a.gameObject.SetActive(activeB);
        if (spriteA != null) b.SetSprite(spriteA);
        if (spriteB != null) a.SetSprite(spriteB);
        if (activeA) b.InstantlySyncTransform();
        if (activeB) a.InstantlySyncTransform();
    }
}
