using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(Invisibility), nameof(Invisibility.SetAlphaBasedOnPlayerInvisibiltyTime))]
public static class SeeInvisible {
    private const float minimum = 0.2f;

    [HarmonyPostfix]
    private static void postfix(Player player, SpriteRenderer spriteRen) {
        if (!GameLobby.isOnlineGame || player == null || spriteRen == null || !player.isInvisible) return;
        var color = spriteRen.color;
        if (color.a >= minimum) return;
        color.a = minimum;
        spriteRen.color = color;
    }
}
