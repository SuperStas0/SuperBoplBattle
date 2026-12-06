using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class HelpEntry {
    public string text;
    public string image;
}

public static class Help {
    private const string missing = "Help text for this setting is not written yet.";

    private static readonly Dictionary<string, HelpEntry> entries = new Dictionary<string, HelpEntry>();
    private static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();

    static Help() {
        add("Ability cooldown multiplier", "Scales every ability cooldown from 0.1x to 2x. 1x is the default. Local games only.", null);
        add("Cast time multiplier", "Scales the wind-up between pressing the ability button and the ability firing from 0.1x to 2x. 1x is the default. Local games only.", null);
        add("Guarantee offensive weapon", "If a player starts with at least one random ability slot and none of the starting abilities is offensive, the last random slot is rolled again until it is offensive.", null);
        add("Player scale", "Initial size of the players in ray hits from -2 to +2 in 0.1 steps. Positive values are growth ray hits, negative values shrink ray hits. 0 is the default size. Local games only.", null);
        add("Unique scales", "Off: one size is rolled per round for all players. On: every player rolls their own size.", null);
        add("Presets", "Opens the presets popup. Presets save and load the Match options, the randomizer and the ability bans.", null);
        add("Preset slot", "Selects this preset slot. The name field and the contents line show the selected slot.", null);
        add("Include Match", "Save stores the Match options and Load applies them.", null);
        add("Include Randomizer", "Save stores the randomizer and Load applies it.", null);
        add("Include Ability bans", "Save stores the ability bans and Load applies them.", null);
        add("Load preset", "Applies the included parts that the selected preset contains.", null);
        add("Save preset", "Saves the included parts into the selected slot under the typed name. An occupied slot asks for a second press.", null);
        add("Delete preset", "Clears the selected slot. Asks for a second press.", null);
    }

    private static void add(string key, string text, string image) {
        var entry = new HelpEntry();
        entry.text = text;
        entry.image = image;
        entries[key] = entry;
    }

    public static HelpEntry find(string key) {
        HelpEntry entry;
        if (entries.TryGetValue(key, out entry)) return entry;
        entry = new HelpEntry();
        entry.text = missing;
        return entry;
    }

    public static Texture2D texture(string name) {
        if (name == null) return null;
        Texture2D cached;
        if (textures.TryGetValue(name, out cached)) return cached;
        Texture2D result = null;
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("help/" + name)) {
            if (stream != null) {
                using (var memory = new MemoryStream()) {
                    stream.CopyTo(memory);
                    result = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    result.LoadImage(memory.ToArray());
                    result.filterMode = FilterMode.Bilinear;
                    result.wrapMode = TextureWrapMode.Clamp;
                }
            }
        }
        textures[name] = result;
        return result;
    }
}

public class HelpPopup {
    private const float width = 520f;
    private const float margin = 28f;
    private const float gap = 24f;
    private const float pad = 20f;
    private const float fadeSeconds = 0.15f;
    private const float dwellSeconds = 0.3f;
    private const float maxPicture = 300f;

    private readonly RectTransform root;
    private readonly RectTransform box;
    private readonly CanvasGroup group;
    private readonly TextMeshProUGUI title;
    private readonly TextMeshProUGUI body;
    private readonly RawImage picture;
    private readonly Vector3[] corners = new Vector3[4];
    private Focus pending;
    private Focus shown;
    private float hovered;
    private float alpha;

    public HelpPopup(RectTransform parent) {
        root = parent;
        Image fill;
        box = UiKit.frame(parent, "Help", UiKit.cardFill, 4f, out fill, 22, 19);
        box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 0.5f);
        group = box.gameObject.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
        group.alpha = 0f;
        title = UiKit.label(fill.transform, "", 26f, UiKit.yellow, TextAlignmentOptions.TopLeft);
        top(title.rectTransform, 14f, 34f);
        body = UiKit.label(fill.transform, "", 22f, Color.white, TextAlignmentOptions.TopLeft);
        body.enableWordWrapping = true;
        var frame = UiKit.rect("Picture", fill.transform);
        picture = frame.gameObject.AddComponent<RawImage>();
        picture.raycastTarget = false;
        box.gameObject.SetActive(false);
    }

    private static void top(RectTransform item, float offset, float height) {
        item.anchorMin = new Vector2(0f, 1f);
        item.anchorMax = new Vector2(1f, 1f);
        item.pivot = new Vector2(0.5f, 1f);
        item.anchoredPosition = new Vector2(0f, -offset);
        item.sizeDelta = new Vector2(-2f * pad, height);
    }

    public void hide() {
        pending = null;
        shown = null;
        hovered = 0f;
        alpha = 0f;
        group.alpha = 0f;
        box.gameObject.SetActive(false);
    }

    public void update(Focus target, bool allowed, bool delayed) {
        if (!allowed || target == null || target.key == null) target = null;
        if (target != pending) {
            pending = target;
            hovered = 0f;
        }
        else hovered += Time.unscaledDeltaTime;
        var visible = pending != null && hovered >= (delayed ? dwellSeconds : 0f);
        if (visible && shown != pending) {
            shown = pending;
            show(shown);
        }
        alpha = Mathf.MoveTowards(alpha, visible ? 1f : 0f, Time.unscaledDeltaTime / fadeSeconds);
        group.alpha = alpha;
        var active = alpha > 0f || visible;
        if (box.gameObject.activeSelf != active) box.gameObject.SetActive(active);
        if (!active) shown = null;
    }

    private void show(Focus target) {
        var entry = Help.find(target.key);
        var inner = width - 2f * pad - 8f;
        title.text = target.key;
        body.text = entry.text;
        var bodyHeight = body.GetPreferredValues(entry.text, inner, 0f).y;
        top(body.rectTransform, 14f + 34f + 6f, bodyHeight);
        var height = 14f + 34f + 6f + bodyHeight + pad;
        var image = Help.texture(entry.image);
        picture.gameObject.SetActive(image != null);
        if (image != null) {
            var pictureHeight = Mathf.Min(maxPicture, inner * image.height / image.width);
            picture.texture = image;
            top(picture.rectTransform, height - pad + 12f, pictureHeight);
            height += 12f + pictureHeight;
        }
        box.sizeDelta = new Vector2(width, height);
        place(target, height);
    }

    private void place(Focus target, float height) {
        var anchor = target.hover != null ? target.hover : target.rect;
        anchor.GetWorldCorners(corners);
        var low = root.InverseTransformPoint(corners[0]);
        var high = root.InverseTransformPoint(corners[2]);
        var bounds = root.rect;
        var half = width * 0.5f;
        var x = high.x + gap + half;
        if (x + half > bounds.xMax - margin) x = low.x - gap - half;
        x = Mathf.Clamp(x, bounds.xMin + margin + half, bounds.xMax - margin - half);
        var y = Mathf.Clamp((low.y + high.y) * 0.5f, bounds.yMin + margin + height * 0.5f, bounds.yMax - margin - height * 0.5f);
        box.anchoredPosition = new Vector2(x, y);
    }
}
