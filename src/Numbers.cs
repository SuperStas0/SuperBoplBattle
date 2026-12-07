using System;
using System.Globalization;
using BepInEx.Configuration;

namespace SuperBoplBattle;

public static class Numbers {
    private const string pattern = "0.############################";

    public static string text(double value, double unit) {
        try {
            return ((decimal)value / (decimal)unit).ToString(pattern, CultureInfo.InvariantCulture);
        }
        catch (OverflowException) {
            return (value / unit).ToString(CultureInfo.InvariantCulture);
        }
    }

    public static string signed(double value, double unit) {
        var text = Numbers.text(value, unit);
        return value > 0.0 ? "+" + text : text;
    }

    public static bool read(string text, double unit, out double value) {
        value = 0.0;
        if (text == null) return false;
        var clean = text.Trim().Replace(',', '.').TrimEnd('x', 'X', 's', 'S', '%').Trim();
        decimal number;
        if (!decimal.TryParse(clean, NumberStyles.Float, CultureInfo.InvariantCulture, out number)) return false;
        try {
            value = (double)(number * (decimal)unit);
        }
        catch (OverflowException) {
            return false;
        }
        return true;
    }

    public static int whole(double value) {
        if (double.IsNaN(value)) return 0;
        return (int)Math.Round(Math.Max(int.MinValue, Math.Min(int.MaxValue, value)), MidpointRounding.AwayFromZero);
    }
}

public class AtLeast<T> : AcceptableValueBase where T : IComparable {
    private readonly T minimum;

    public AtLeast(T minimum) : base(typeof(T)) {
        this.minimum = minimum;
    }

    public override object Clamp(object value) {
        return IsValid(value) ? value : minimum;
    }

    public override bool IsValid(object value) {
        return value is T && ((T)value).CompareTo(minimum) >= 0;
    }

    public override string ToDescriptionString() {
        return "# Acceptable value range: From " + Convert.ToString(minimum, CultureInfo.InvariantCulture);
    }
}
