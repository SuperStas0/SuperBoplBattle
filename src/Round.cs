using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

public static class Round {
    public const int unlimited = 6;

    private static readonly System.Random random = new System.Random();
    private static GameSessionHandler owner;
    private static bool ended;
    private static bool cooldownOn;
    private static bool amountOn;
    private static bool usesOn;
    private static bool scaleOn;
    private static bool scaleUnique;
    private static bool hideOn;
    private static readonly double[] cooldowns = new double[3];
    private static readonly bool[] hidden = new bool[3];
    private static int count;
    private static int uses;
    private static int scale;

    public static bool local {
        get {
            return !GameLobby.isOnlineGame && !GameLobby.isPlayingAReplay;
        }
    }

    private static bool live {
        get {
            return owner != null;
        }
    }

    public static bool exposeTime {
        get {
            return !(live && local && Rando.suddenOn.Value) || Rando.suddenExpose.Value;
        }
    }

    public static int next(int min, int max) {
        if (max < min) return next(max, min);
        return random.Next(min, max + 1);
    }

    private static bool chance(int percent) {
        return random.Next(100) < percent;
    }

    private static double nextDouble(double min, double max) {
        if (max < min) return nextDouble(max, min);
        return min + random.NextDouble() * (max - min);
    }

    public static void roll(GameSessionHandler handler) {
        owner = handler;
        ended = false;
        var enabled = local;
        cooldownOn = enabled && Rando.cooldownOn.Value;
        amountOn = enabled && Rando.amountOn.Value;
        usesOn = enabled && Rando.usesOn.Value;
        scaleOn = enabled && Rando.scaleOn.Value;
        scaleUnique = Rando.scaleUnique.Value;
        hideOn = enabled && Rando.hideOn.Value;
        if (cooldownOn) {
            var low = Rando.cooldownMin.Value / 10.0;
            var high = Rando.cooldownMax.Value / 10.0;
            var shared = nextDouble(low, high);
            for (var i = 0; i < cooldowns.Length; i++) {
                cooldowns[i] = Rando.cooldownUnique.Value ? nextDouble(low, high) : shared;
            }
        }
        if (amountOn) {
            var value = random.Next(100);
            count = value < Rando.amountOne.Value ? 1 : value < Rando.amountOne.Value + Rando.amountTwo.Value ? 2 : 3;
        }
        if (usesOn) uses = next(Rando.usesMin.Value, Rando.usesMax.Value);
        if (scaleOn) scale = next(Rando.scaleMin.Value, Rando.scaleMax.Value);
        if (hideOn) {
            var shared = chance(Rando.hideChance.Value);
            for (var i = 0; i < hidden.Length; i++) {
                hidden[i] = Rando.hideUnique.Value ? chance(Rando.hideChance.Value) : shared;
            }
        }
    }

    public static void end() {
        ended = true;
    }

    public static int abilityCount {
        get {
            return live && !ended && amountOn ? count : 0;
        }
    }

    public static bool cooldownRolled {
        get {
            return live && cooldownOn;
        }
    }

    public static GameSessionHandler current {
        get {
            return owner;
        }
    }

    public static double cooldownMultiplier(int slot) {
        if (!live || !cooldownOn) return 0.0;
        return cooldowns[Mathf.Clamp(slot, 0, 2)];
    }

    public static int holeUses {
        get {
            if (live && usesOn) return uses;
            return Features.holeUses.Value;
        }
    }

    public static int holeScale {
        get {
            if (!live || !scaleOn) return Features.holeScale.Value;
            return scaleUnique ? next(Rando.scaleMin.Value, Rando.scaleMax.Value) : scale;
        }
    }

    public static bool isHidden(int slot) {
        if (live && hideOn) return hidden[Mathf.Clamp(slot, 0, 2)];
        return Features.hideAbilities.Value;
    }

    public static bool anyHidden {
        get {
            if (live && hideOn) return hidden[0] || hidden[1] || hidden[2];
            return Features.hideAbilities.Value;
        }
    }
}

[HarmonyPatch(typeof(GameSessionHandler), "WinGame")]
public static class RoundWinPatch {
    [HarmonyPrefix]
    private static void prefix() {
        Round.end();
    }
}

[HarmonyPatch(typeof(GameSessionHandler), "DeclareGameUndecided")]
public static class RoundUndecidedPatch {
    [HarmonyPrefix]
    private static void prefix() {
        Round.end();
    }
}
