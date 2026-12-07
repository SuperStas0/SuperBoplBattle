using System;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

namespace SuperBoplBattle;

public static class Badges {
    private const int height = 64;
    private const int roundWidth = 64;
    private const int wideWidth = 104;
    private const int edge = 2;
    private const int layer = 31;
    private const float letterSize = 42f;
    private const float wideSize = 30f;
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
    private static readonly float[] radii = new float[] { 30f, 30f, 30f, 30f, 14f, 14f, 24f, 24f };
    private static TMP_SpriteAsset asset;
    private static bool tried;

    public static string format(TextMeshProUGUI label, string text) {
        var sprites = ready();
        label.richText = true;
        if (sprites != null) label.spriteAsset = sprites;
        foreach (var name in names) {
            text = text.Replace("{" + name + "}", sprites != null ? "<sprite name=\"" + name + "\">" : name);
        }
        return text;
    }

    private static int widthOf(int index) {
        return names[index].Length == 1 ? roundWidth : wideWidth;
    }

    private static TMP_SpriteAsset ready() {
        if (tried) return asset;
        if (UiKit.font == null) return null;
        tried = true;
        try {
            var width = 0;
            for (var i = 0; i < names.Length; i++) {
                width += widthOf(i);
            }
            var letters = render(width);
            var lit = false;
            foreach (var pixel in letters) {
                if (pixel.r == 0) continue;
                lit = true;
                break;
            }
            if (!lit) return null;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[width * height];
            var start = 0;
            for (var i = 0; i < names.Length; i++) {
                var size = widthOf(i);
                for (var y = 0; y < height; y++) {
                    for (var x = 0; x < size; x++) {
                        var index = y * width + start + x;
                        var color = Color.Lerp(colors[i], Color.white, letters[index].r / 255f);
                        color.a = shape(x + 0.5f, y + 0.5f, size, radii[i]);
                        pixels[index] = color;
                    }
                }
                start += size;
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            asset = build(texture);
        }
        catch (Exception) {
            asset = null;
        }
        return asset;
    }

    private static float shape(float x, float y, int size, float radius) {
        var halfX = size * 0.5f - edge;
        var halfY = height * 0.5f - edge;
        var dx = Mathf.Max(Mathf.Abs(x - size * 0.5f) - (halfX - radius), 0f);
        var dy = Mathf.Max(Mathf.Abs(y - height * 0.5f) - (halfY - radius), 0f);
        var distance = Mathf.Sqrt(dx * dx + dy * dy) - radius;
        return Mathf.Clamp01(0.5f - distance);
    }

    private static Color32[] render(int width) {
        var root = new GameObject("SuperBoplBattleBadges", typeof(RectTransform), typeof(Canvas));
        root.layer = layer;
        root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var rect = root.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(width, height);
        rect.position = new Vector3(50000f, 50000f, 0f);
        var start = 0f;
        for (var i = 0; i < names.Length; i++) {
            var size = widthOf(i);
            var label = UiKit.label(root.transform, names[i], names[i].Length == 1 ? letterSize : wideSize, Color.white, TextAlignmentOptions.Center);
            label.gameObject.layer = layer;
            var item = label.rectTransform;
            item.anchorMin = item.anchorMax = new Vector2(0f, 0.5f);
            item.pivot = new Vector2(0.5f, 0.5f);
            item.anchoredPosition = new Vector2(start + size * 0.5f, 0f);
            item.sizeDelta = new Vector2(size, height);
            label.ForceMeshUpdate();
            start += size;
        }
        var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
        var holder = new GameObject("SuperBoplBattleBadgeCamera");
        var camera = holder.AddComponent<Camera>();
        camera.enabled = false;
        camera.orthographic = true;
        camera.orthographicSize = height * 0.5f;
        camera.aspect = width / (float)height;
        camera.cullingMask = 1 << layer;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 100f;
        camera.targetTexture = target;
        holder.transform.position = rect.position + new Vector3(0f, 0f, -10f);
        var previous = RenderTexture.active;
        var read = new Texture2D(width, height, TextureFormat.RGBA32, false);
        try {
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            read.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            read.Apply();
            return read.GetPixels32();
        }
        finally {
            RenderTexture.active = previous;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.DestroyImmediate(read);
            UnityEngine.Object.DestroyImmediate(holder);
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static TMP_SpriteAsset build(Texture2D texture) {
        var created = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
        created.name = "SuperBoplBattleButtons";
        created.spriteSheet = texture;
        var shader = Shader.Find("TextMeshPro/Sprite");
        created.material = new Material(shader != null ? shader : Shader.Find("UI/Default"));
        created.material.mainTexture = texture;
        var start = 0;
        for (var i = 0; i < names.Length; i++) {
            var size = widthOf(i);
            var metrics = new GlyphMetrics(size, height, 0f, height * 0.88f, size + 6f);
            var glyph = new TMP_SpriteGlyph((uint)i, metrics, new GlyphRect(start, 0, size, height), 1f, 0);
            created.spriteGlyphTable.Add(glyph);
            var character = new TMP_SpriteCharacter(0xFFFE, glyph);
            character.name = names[i];
            created.spriteCharacterTable.Add(character);
            start += size;
        }
        created.UpdateLookupTables();
        return created;
    }
}
