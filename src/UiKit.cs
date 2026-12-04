using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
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
    public static readonly Color green = new Color(0.25f, 0.78f, 0.33f, 1f);
    public static readonly Color track = new Color(0.07f, 0.38f, 0.68f, 1f);
    public static readonly Color cardFill = new Color(0.1f, 0.49f, 0.86f, 1f);

    public static TMP_FontAsset font;
    private static readonly Dictionary<int, Sprite> sprites = new Dictionary<int, Sprite>();
    private static readonly Dictionary<int, Sprite> rings = new Dictionary<int, Sprite>();

    private static Sprite rounded(int radius) {
        Sprite cached;
        if (sprites.TryGetValue(radius, out cached) && cached != null) return cached;
        var size = radius * 2 + 16;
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
        var sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        sprites[radius] = sprite;
        return sprite;
    }

    private static float shape(float x, float y, float width, float radius) {
        var dx = Mathf.Max(radius - x, x - (width - radius), 0f);
        var dy = Mathf.Max(radius - y, y - (width - radius), 0f);
        return Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
    }

    private static Sprite ring(int radius, int thickness) {
        var key = radius * 100 + thickness;
        Sprite cached;
        if (rings.TryGetValue(key, out cached) && cached != null) return cached;
        var size = radius * 2 + 16;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color32[size * size];
        for (var y = 0; y < size; y++) {
            for (var x = 0; x < size; x++) {
                var outer = shape(x + 0.5f, y + 0.5f, size, radius);
                var inner = shape(x + 0.5f - thickness, y + 0.5f - thickness, size - 2f * thickness, radius - thickness);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(outer * (1f - inner) * 255f));
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        var sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        rings[key] = sprite;
        return sprite;
    }

    public static Image outline(Transform parent, string name, Color color, int radius, int thickness) {
        var item = rect(name, parent);
        var image = item.gameObject.AddComponent<Image>();
        image.sprite = ring(radius, thickness);
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static string infinity() {
        return font != null && font.HasCharacter('\u221E', true) ? "\u221E" : "INF";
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
        return frame(parent, name, fill, inset, out inner, 24, 24);
    }

    public static RectTransform frame(Transform parent, string name, Color fill, float inset, out Image inner, int outerRadius, int innerRadius) {
        var outer = rect(name, parent);
        var outline = outer.gameObject.AddComponent<Image>();
        outline.sprite = rounded(outerRadius);
        outline.type = Image.Type.Sliced;
        outline.color = border;
        var fillRect = rect("Fill", outer);
        stretch(fillRect, Vector2.zero, Vector2.one);
        fillRect.offsetMin = new Vector2(inset, inset);
        fillRect.offsetMax = new Vector2(-inset, -inset);
        inner = fillRect.gameObject.AddComponent<Image>();
        inner.sprite = rounded(innerRadius);
        inner.type = Image.Type.Sliced;
        inner.color = fill;
        inner.raycastTarget = false;
        return outer;
    }

    public static Image fill(RectTransform item, Color color) {
        return fill(item, color, 24);
    }

    public static Image fill(RectTransform item, Color color, int radius) {
        var image = item.gameObject.AddComponent<Image>();
        image.sprite = rounded(radius);
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static void fit(TextMeshProUGUI text, float min, float max) {
        text.enableAutoSizing = true;
        text.fontSizeMin = min;
        text.fontSizeMax = max;
    }

    public static void tint(Button button, Color normal) {
        var colors = button.colors;
        colors.normalColor = normal;
        colors.highlightedColor = hover;
        colors.selectedColor = normal;
        colors.pressedColor = pressed;
        colors.colorMultiplier = 1f;
        button.colors = colors;
    }

    public static RectTransform colorButton(Transform parent, string name, string value, float size, Color color, UnityEngine.Events.UnityAction action) {
        Image inner;
        var outer = frame(parent, name, Color.white, 4f, out inner);
        var button = outer.gameObject.AddComponent<Button>();
        button.targetGraphic = inner;
        var colors = button.colors;
        colors.normalColor = color;
        colors.highlightedColor = Color.Lerp(color, Color.white, 0.3f);
        colors.selectedColor = color;
        colors.pressedColor = Color.Lerp(color, Color.black, 0.25f);
        colors.colorMultiplier = 1f;
        button.colors = colors;
        button.onClick.AddListener(() => {
            action();
            deselect();
        });
        outer.gameObject.AddComponent<PressEffect>();
        var text = label(inner.transform, value, size, Color.white, TextAlignmentOptions.Center);
        stretch(text.rectTransform, Vector2.zero, Vector2.one);
        text.margin = new Vector4(8f, 0f, 8f, 0f);
        fit(text, 8f, size);
        return outer;
    }

    public static void deselect() {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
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

    public static RectTransform repeatButton(Transform parent, string name, string value, float size, System.Action action) {
        var outer = button(parent, name, value, size, () => { });
        outer.gameObject.AddComponent<RepeatInput>().action = action;
        return outer;
    }

    public static RectTransform button(Transform parent, string name, string value, float size, UnityEngine.Events.UnityAction action) {
        Image inner;
        var outer = frame(parent, name, Color.white, 5f, out inner);
        var button = outer.gameObject.AddComponent<Button>();
        button.targetGraphic = inner;
        tint(button, pillFill);
        button.onClick.AddListener(() => {
            action();
            deselect();
        });
        outer.gameObject.AddComponent<PressEffect>();
        var text = label(inner.transform, value, size, dark, TextAlignmentOptions.Center);
        stretch(text.rectTransform, Vector2.zero, Vector2.one);
        return outer;
    }
}
