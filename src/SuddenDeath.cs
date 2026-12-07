using System.Collections.Generic;
using BepInEx.Configuration;
using BoplFixedMath;
using HarmonyLib;

namespace SuperBoplBattle;

public static class SuddenDeath {
    public const double off = -1.0;
    public const double normal = -2.0;
    private const double longest = 100000.0;

    private static ConfigEntry<double> time;
    private static ConfigEntry<int> detected;

    public static double selected {
        get {
            return time.Value;
        }
        set {
            time.Value = value;
        }
    }

    public static ConfigEntryBase timeEntry {
        get {
            return time;
        }
    }

    public static int normalSeconds {
        get {
            return detected.Value;
        }
        set {
            detected.Value = value;
        }
    }

    public static void init(ConfigFile config) {
        time = config.Bind("Match", "SuddenDeathSeconds", normal, "Seconds before sudden death in local games. -1 turns it off, -2 keeps the game default.");
        detected = config.Bind("Match", "DetectedDefaultSeconds", 120, "Default sudden death time of the game, detected when a level loads. Used for the settings slider.");
    }

    public static Fix seconds(double value) {
        return (Fix)System.Math.Min(value, longest);
    }

    public static int[] stops() {
        var list = new List<int>();
        for (var seconds = 0; seconds <= normalSeconds * 2; seconds += 5) {
            list.Add(seconds);
        }
        if (!list.Contains(normalSeconds)) {
            list.Add(normalSeconds);
            list.Sort();
        }
        return list.ToArray();
    }
}

[HarmonyPatch(typeof(GameSessionHandler), "Awake")]
public static class SuddenDeathPatch {
    [HarmonyPostfix]
    private static void postfix(GameSessionHandler __instance) {
        var game = (int)(long)__instance.TimeBeforeSuddenDeath;
        if (game > 0 && game != SuddenDeath.normalSeconds) SuddenDeath.normalSeconds = game;
        Round.roll(__instance);
        if (GameLobby.isOnlineGame) return;
        if (Round.local && Rando.suddenOn.Value) {
            __instance.TimeBeforeSuddenDeath = SuddenDeath.seconds(Round.roll(Rando.suddenMin.Value, Rando.suddenMax.Value));
            return;
        }
        var selected = SuddenDeath.selected;
        if (selected == SuddenDeath.off) __instance.TimeBeforeSuddenDeath = SuddenDeath.seconds(double.PositiveInfinity);
        else if (selected >= 0.0) __instance.TimeBeforeSuddenDeath = SuddenDeath.seconds(selected);
    }
}
