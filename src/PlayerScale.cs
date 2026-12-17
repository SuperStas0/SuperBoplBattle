using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(GameSessionHandler), "SpawnPlayers")]
public static class PlayerScale {
    private static readonly Fix smallest = (Fix)0.1;
    private static Fix growHit = Fix.Zero;
    private static Fix shrinkHit = Fix.Zero;
    private static bool found;
    private static int attempts;

    private static Fix hit(ScaleChanger changer) {
        var duration = Tools.Duration(changer.scaleAnimation);
        var step = Updater.standardFixedDeltaTime;
        if (step <= Fix.Zero) return Fix.Zero;
        var total = Fix.Zero;
        for (var time = Fix.Zero; time <= duration; time += step) {
            total += changer.scaleAnimation.Evaluate(time) * changer.PlayerMultiplier;
        }
        return total;
    }

    private static void look() {
        attempts++;
        foreach (var ray in Resources.FindObjectsOfTypeAll<ShootScaleChange>()) {
            var changer = ray.ScaleChangerPrefab;
            if (changer == null || changer.scaleAnimation == null) continue;
            var change = hit(changer);
            if (change > Fix.Zero) growHit = change;
            else if (change < Fix.Zero) shrinkHit = change;
        }
        found = growHit > Fix.Zero && shrinkHit < Fix.Zero;
        if (found || attempts >= 3) Plugin.log.LogInfo("Player ray hits: grow " + (float)growHit + ", shrink " + (float)shrinkHit);
    }

    public static Fix shrinkSize(Fix fallback) {
        if (!found && attempts < 3) look();
        return shrinkHit < Fix.Zero ? -shrinkHit : fallback;
    }

    [HarmonyPostfix]
    private static void postfix() {
        if (!Round.modded) return;
        foreach (var player in PlayerHandler.Get().PlayerList()) {
            var tenths = Round.playerScale(player.Id);
            if (tenths == 0.0) continue;
            if (!found && attempts < 3) look();
            var change = tenths > 0.0 ? growHit : shrinkHit;
            var scale = Fix.One + change * (Fix)(System.Math.Abs(tenths) / 10.0);
            if (ScaleCap.active) player.Scale = ScaleCap.actual(scale);
            else player.Scale = scale < smallest ? smallest : scale;
        }
    }
}
