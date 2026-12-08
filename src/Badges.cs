using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class BadgeRow : MonoBehaviour {
    public RectTransform row;
    private float fitted = -1f;

    private void LateUpdate() {
        fit();
    }

    public void fit() {
        var area = ((RectTransform)transform).rect.width;
        if (area == fitted) return;
        fitted = area;
        LayoutRebuilder.ForceRebuildLayoutImmediate(row);
        var needed = LayoutUtility.GetPreferredWidth(row);
        var scale = area > 0f && needed > area ? area / needed : 1f;
        row.localScale = new Vector3(scale, scale, 1f);
    }
}

public static class Badges {
    private const float badgeShare = 1.25f;
    private const float letterShare = 0.62f;
    private const float wideShare = 1.8f;
    private const float spacing = 6f;
    private static readonly string[] names = new string[] { "A", "B", "X", "Y", "LB", "RB", "LT", "RT" };
    private static readonly Color gray = new Color(0.3f, 0.33f, 0.38f, 1f);
    private static readonly Color[] colors = new Color[] {
        new Color(0.27f, 0.7f, 0.3f, 1f),
        new Color(0.86f, 0.24f, 0.22f, 1f),
        new Color(0.2f, 0.48f, 0.93f, 1f),
        new Color(0.93f, 0.73f, 0.1f, 1f),
        gray,
        gray,
        gray,
        gray
    };
    private static readonly float[] roundness = new float[] { 0.5f, 0.5f, 0.5f, 0.5f, 0.22f, 0.22f, 0.4f, 0.4f };

    public static RectTransform line(RectTransform area, string text, float size, Color color, float side) {
        var fitter = area.gameObject.AddComponent<BadgeRow>();
        var row = UiKit.rect("Hint", area);
        row.anchorMin = row.anchorMax = row.pivot = new Vector2(side, 0.5f);
        row.anchoredPosition = Vector2.zero;
        var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = spacing;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;
        var content = row.gameObject.AddComponent<ContentSizeFitter>();
        content.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        content.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.row = row;
        var rest = text;
        while (rest.Length > 0) {
            var open = rest.IndexOf('{');
            var close = open < 0 ? -1 : rest.IndexOf('}', open);
            var index = close < 0 ? -1 : System.Array.IndexOf(names, rest.Substring(open + 1, close - open - 1));
            if (index < 0) {
                words(row, rest, size, color);
                break;
            }
            if (open > 0) words(row, rest.Substring(0, open), size, color);
            badge(row, index, size);
            rest = rest.Substring(close + 1);
        }
        fitter.fit();
        return row;
    }

    private static void words(RectTransform row, string text, float size, Color color) {
        var value = text.Trim();
        if (value.Length == 0) return;
        UiKit.label(row, value, size, color, TextAlignmentOptions.Center);
    }

    private static void badge(RectTransform row, int index, float size) {
        var tall = size * badgeShare;
        var wide = names[index].Length == 1 ? tall : tall * wideShare;
        var item = UiKit.rect(names[index], row);
        var element = item.gameObject.AddComponent<LayoutElement>();
        element.preferredWidth = element.minWidth = wide;
        element.preferredHeight = element.minHeight = tall;
        UiKit.fill(item, colors[index], Mathf.RoundToInt(tall * roundness[index]));
        var letter = UiKit.label(item, names[index], tall * letterShare, Color.white, TextAlignmentOptions.Center);
        UiKit.stretch(letter.rectTransform, Vector2.zero, Vector2.one);
    }
}
