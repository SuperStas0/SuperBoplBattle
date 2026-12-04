using UnityEngine;

namespace SuperBoplBattle;

public static class ScoreFreeze {
    private static bool frozen;

    public static void set(bool value) {
        if (frozen == value) return;
        frozen = value;
        Time.timeScale = value ? 0f : 1f;
    }
}
