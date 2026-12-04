using System;
using UnityEngine;

namespace SuperBoplBattle;

public static class RollColors {
    private static readonly Color best = new Color(0f, 0.95f, 1f, 1f);
    private static readonly Color normal = new Color(0.25f, 1f, 0.3f, 1f);
    private static readonly Color caution = new Color(1f, 0.9f, 0.1f, 1f);
    private static readonly Color worst = new Color(1f, 0.3f, 0.25f, 1f);

    public static string hex(double value, double low, double high, bool higherBetter) {
        return ColorUtility.ToHtmlStringRGB(color(value, low, high, higherBetter));
    }

    public static Color color(double value, double low, double high, bool higherBetter) {
        var t = (float)position(value, low, high, higherBetter);
        if (t < 0.5f) return Color.Lerp(best, normal, t * 2f);
        return t < 0.75f ? Color.Lerp(normal, caution, (t - 0.5f) * 4f) : Color.Lerp(caution, worst, (t - 0.75f) * 4f);
    }

    private static double position(double value, double low, double high, bool higherBetter) {
        var x = Math.Log(value);
        var xl = Math.Log(Math.Min(low, high));
        var xh = Math.Log(Math.Max(low, high));
        var sign = higherBetter ? 1.0 : -1.0;
        var bestX = higherBetter ? xh : xl;
        var worstX = higherBetter ? xl : xh;
        var middle = xl <= 0.0 && xh >= 0.0 ? 0.0 : (xl + xh) / 2.0;
        var side = (x - middle) * sign;
        if (side > 0.0) {
            var span = (bestX - middle) * sign;
            return span > 1e-9 ? clamp(0.5 * (1.0 - side / span)) : 0.5;
        }
        if (side < 0.0) {
            var span = (middle - worstX) * sign;
            return span > 1e-9 ? clamp(0.5 + 0.5 * -side / span) : 0.5;
        }
        return 0.5;
    }

    private static double clamp(double value) {
        return Math.Max(0.0, Math.Min(1.0, value));
    }
}
