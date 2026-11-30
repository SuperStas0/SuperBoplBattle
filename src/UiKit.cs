using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SuperBoplBattle;

public static class UiKit {
    public static readonly Color panelFill = new Color(0.12f, 0.55f, 0.95f, 1f);
    public static readonly Color border = new Color(0.06f, 0.33f, 0.58f, 1f);
    public static readonly Color pillFill = new Color(0.22f, 0.66f, 0.98f, 1f);
    public static readonly Color hover = new Color(1f, 0.62f, 0.13f, 1f);
    public static readonly Color pressed = new Color(0.85f, 0.48f, 0.08f, 1f);
    public static readonly Color dark = new Color(0.05f, 0.28f, 0.5f, 1f);
    public static readonly Color yellow = new Color(1f, 0.86f, 0.25f, 1f);

    public static TMP_FontAsset font;
    private static Sprite roundedSprite;

    private static Sprite rounded() {
        if (roundedSprite != null) return roundedSprite;
        const int size = 64;
        const int radius = 24;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color32[size * size];
        for (var y = 0; y < size; y++) {
            for (var x = 0; x < size; x++) {
                var dx = Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius), 0f);
                var dy = Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius), 0f);
                var alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        roundedSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        return roundedSprite;
    }

    public static RectTransform rect(string name, Transform parent) {
        var item = new GameObject(name, typeof(RectTransform));
        item.transform.SetParent(parent, false);
        return item.GetComponent<RectTransform>();
    }

    public static void stretch(RectTransform item, Vector2 min, Vector2 max) {
        item.anchorMin = min;
        item.anchorMax = max;
        item.offsetMin = Vector2.zero;
        item.offsetMax = Vector2.zero;
    }

    public static RectTransform frame(Transform parent, string name, Color fill, float inset, out Image inner) {
        var outer = rect(name, parent);
        var outline = outer.gameObject.AddComponent<Image>();
        outline.sprite = rounded();
        outline.type = Image.Type.Sliced;
        outline.color = border;
        var fillRect = rect("Fill", outer);
        stretch(fillRect, Vector2.zero, Vector2.one);
        fillRect.offsetMin = new Vector2(inset, inset);
        fillRect.offsetMax = new Vector2(-inset, -inset);
        inner = fillRect.gameObject.AddComponent<Image>();
        inner.sprite = rounded();
        inner.type = Image.Type.Sliced;
        inner.color = fill;
        inner.raycastTarget = false;
        return outer;
    }

    public static TextMeshProUGUI label(Transform parent, string value, float size, Color color, TextAlignmentOptions alignment) {
        var item = rect("Text", parent);
        var text = item.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.richText = false;
        text.enableWordWrapping = false;
        text.fontStyle = FontStyles.Bold;
        text.text = value;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    public static RectTransform button(Transform parent, string name, string value, float size, UnityEngine.Events.UnityAction action) {
        Image inner;
        var outer = frame(parent, name, Color.white, 5f, out inner);
        var button = outer.gameObject.AddComponent<Button>();
        button.targetGraphic = inner;
        var colors = button.colors;
        colors.normalColor = pillFill;
        colors.highlightedColor = hover;
        colors.selectedColor = hover;
        colors.pressedColor = pressed;
        colors.colorMultiplier = 1f;
        button.colors = colors;
        button.onClick.AddListener(action);
        var text = label(inner.transform, value, size, dark, TextAlignmentOptions.Center);
        stretch(text.rectTransform, Vector2.zero, Vector2.one);
        return outer;
    }
}
