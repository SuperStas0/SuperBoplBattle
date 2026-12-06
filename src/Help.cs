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
    public float width;
}

public static class Help {
    private const string missing = "";

    private static readonly Dictionary<string, HelpEntry> entries = new Dictionary<string, HelpEntry>();
    private static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();

    static Help() {
        add("General", "Vanilla game settings", null);
        add("Match", "Gameplay match settings", null);
        add("Super", "Mod settings", null);
        add("Abilities", "Number of abilities you start with and their maximum amount", null);
        add("Hide abilities", "Masks the ability icons of players with a question mark", "hide.png", 300f);
        add("Guarantee offensive weapon", "Guarantees every player at least 1 offensive ability at the start of a round", null);
        add("Sudden death", "Time before sudden death", null);
        add("Cooldown multiplier", "Multiplies the cooldowns of abilities", null);
        add("Cast time multiplier", "Multiplies the wind-up time of abilities", null);
        add("Black hole uses", "Number of times a black hole can be used before it becomes inactive", null);
        add("Black hole initial scale", "Initial scale of a black hole when it is cast, in ray hits. -1 and below make a white hole", null);
        add("Player scale", "Initial scale of players at the start of a round, in ray hits", null);
        add("Display randomizations", "Displays randomized values on round start", "display.png", 480f);
        add("Help", "Shows help popups for all settings on hover", null);
        add("Presets", "Opens the settings presets menu", null);
        add("Reset match", "Resets match settings to default values", null);
        add("Reset randomizer", "Resets settings to default values", null);
        add("Ability bans page", "Opens the ability bans page", null);
        add("Randomizer page", "Opens the randomizer page", null);
        add("Ability bans", "Enables the ability bans feature, which prevents banned abilities from appearing", "bans.png");
        add("Auto random", "Joined characters get the random ability in every slot", "random.png");
        add("Overwrite settings menu", "Redirects the \"Settings\" option of the main menu to this menu", null);
        add("Overwrite pause menu", "Replaces the in-game pause menu with an extended custom one", "pause.png");
        add("Fix held leave button", "Prevents held-over inputs from exiting the match", null);
        add("Sudden death timer", "Adds a visual sudden death timer", "timer.png");
        add("Prevent ability swap", "Removes the option to change the ability loadout between rounds", "swap.png", 500f);
        add("Auto continue", "Automatically advances the score screen", null);
        add("8-directional keyboard aiming", "Movement keys pressed while aiming snap the aim to 8 directions, like on a gamepad", null);
        add("Natural ability spawning", "Abilities drop from the sky during a match", null);
        add("Random mirroring", "Random ability slots in the same position get the same ability for every player", null);
        add("Player memory", "Remembers the color, team and loadout of each controller and keyboard", null);
        add("Randomizer Sudden death timer", "Randomizes the time before sudden death every round", null);
        add("Randomizer Cooldown", "Randomizes the cooldown multiplier every round", null);
        add("Randomizer Abilities amount", "Randomizes the number of abilities every round", null);
        add("Randomizer Black hole uses", "Randomizes how many times a black hole can be used every round", null);
        add("Randomizer Black hole initial scale", "Randomizes the initial scale of black holes", null);
        add("Randomizer Hide abilities", "Randomly masks the ability icons of players every round", null);
        add("Randomizer Jump height", "Randomizes the jump height multiplier every round", null);
        add("Randomizer Cast time", "Randomizes the wind-up time multiplier every round", null);
        add("Randomizer Projectile scale", "Randomizes the size of projectiles every round", null);
        add("Randomizer Projectile speed", "Randomizes the launch speed of projectiles every round", null);
        add("Randomizer Player scale", "Randomizes the initial scale of players every round", null);
        add("Expose time", "Shows the time left before sudden death. Off shows the time passed instead", "expose.png");
        add("Unique cooldowns", "Rolls a separate cooldown multiplier for each ability slot", null);
        add("Unique blackholes", "Rolls a separate scale for each black hole", null);
        add("Unique hide", "Rolls hiding separately for each ability slot", "uniquehide.png", 300f);
        add("Unique scales", "Rolls a separate scale for each player", null);
        add("Randomizer Randomize abilities after use","Turns an ability into another random ability after it is used", null);
        add("Gust", "Randomizes the push strength of gust", null);
        add("Dash", "Randomizes the length of dash and the speed kept after it", null);
        add("Engine", "Randomizes the push strength and lifespan of engine", null);
        add("Blink gun", "Randomizes how long objects hit by blink gun stay gone", null);
        add("Rock", "Randomizes the duration and size of rock", null);
        add("Meteor", "Randomizes the pushback of the meteor landing", null);
        add("Beam", "Randomizes the rotation speed and duration of beam", null);
        add("Unique properties", "Rolls the ability properties again on every use instead of once per round", null);
        add("Preset slot", "Selects this preset slot", null);
        add("Preset Competitive", "Skill-focused rules: everyone gets the same random abilities, nothing drops from the sky, sudden death comes early and some abilities are banned", null);
        add("Preset Relaxed", "Casual rules: abilities drop from the sky, cooldowns and casts are faster, randomization is mild and nothing is banned", null);
        add("Preset Explosions", "Mostly explosive and projectile abilities with short cooldowns, large fast projectiles and abilities that change after every use", null);
        add("Preset Secrets", "Hidden abilities that change after every use, slow cooldowns and casts, and the rolled values stay hidden", null);
        add("Preset Chaos", "Every randomizer option is on at almost its full range", null);
        add("Include Match", "Includes match settings when saving and loading", null);
        add("Include Randomizer", "Includes randomizer settings when saving and loading", null);
        add("Include Ability bans", "Includes ability bans when saving and loading", null);
        add("Load preset", "Applies the selected preset", null);
        add("Save preset", "Saves the current settings into the selected slot", null);
        add("Delete preset", "Deletes the selected preset", null);
        add("Reset preset", "Restores the original values of the selected built-in preset", null);
    }

    private static void add(string key, string text, string image) {
        add(key, text, image, 0f);
    }

    private static void add(string key, string text, string image, float width) {
        var entry = new HelpEntry();
        entry.text = text;
        entry.image = image;
        entry.width = width;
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
    private const float maxPictureWidth = 812f;
    private const float maxPictureHeight = 525f;
    private const float titleHeight = 40f;
    private const float reasonHeight = 34f;

    private static readonly Color reasonColor = new Color32(92, 10, 27, 255);

    private readonly RectTransform root;
    private readonly RectTransform box;
    private readonly CanvasGroup group;
    private readonly TextMeshProUGUI title;
    private readonly TextMeshProUGUI reason;
    private readonly TextMeshProUGUI body;
    private readonly RawImage picture;
    private readonly Vector3[] corners = new Vector3[4];
    private Focus pending;
    private bool shownBlocked;
    private Focus shown;
    private float hovered;
    private float alpha;
    private float boxWidth = width;

    public HelpPopup(RectTransform parent) {
        root = parent;
        Image fill;
        box = UiKit.frame(parent, "Help", UiKit.cardFill, 4f, out fill, 22, 19);
        box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 0.5f);
        group = box.gameObject.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
        group.alpha = 0f;
        title = UiKit.label(fill.transform, "", 32f, UiKit.yellow, TextAlignmentOptions.Top);
        top(title.rectTransform, 14f, titleHeight);
        UiKit.fit(title, 18f, 32f);
        reason = UiKit.label(fill.transform, "", 26f, reasonColor, TextAlignmentOptions.Top);
        top(reason.rectTransform, 14f + titleHeight + 2f, reasonHeight - 2f);
        UiKit.fit(reason, 14f, 26f);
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
        if (visible && (shown != pending || blockedOf(pending) != shownBlocked)) {
            shown = pending;
            show(shown);
        }
        alpha = Mathf.MoveTowards(alpha, visible ? 1f : 0f, Time.unscaledDeltaTime / fadeSeconds);
        group.alpha = alpha;
        var active = alpha > 0f || visible;
        if (box.gameObject.activeSelf != active) box.gameObject.SetActive(active);
        if (!active) shown = null;
    }

    private static bool blockedOf(Focus target) {
        return target.reason != null && target.enabled != null && !target.enabled();
    }

    private void show(Focus target) {
        var entry = Help.find(target.key);
        var image = Help.texture(entry.image);
        var scale = image == null ? 0f : Mathf.Min(maxPictureWidth / image.width, maxPictureHeight / image.height);
        if (image != null && entry.width > 0f) scale = Mathf.Min(scale, entry.width / image.width);
        var pictureWidth = image == null ? 0f : image.width * scale;
        var pictureHeight = image == null ? 0f : image.height * scale;
        boxWidth = Mathf.Max(width, pictureWidth + 2f * pad + 8f);
        var inner = boxWidth - 2f * pad - 8f;
        title.text = target.title ?? target.key;
        var blocked = blockedOf(target);
        shownBlocked = blocked;
        reason.gameObject.SetActive(blocked);
        if (blocked) reason.text = target.reason();
        var shift = blocked ? reasonHeight : 0f;
        body.text = entry.text;
        var bodyHeight = body.GetPreferredValues(entry.text, inner, 0f).y;
        top(body.rectTransform, 14f + titleHeight + 6f + shift, bodyHeight);
        var height = 14f + titleHeight + 6f + shift + bodyHeight + pad;
        picture.gameObject.SetActive(image != null);
        if (image != null) {
            picture.texture = image;
            var frame = picture.rectTransform;
            frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0.5f, 1f);
            frame.anchoredPosition = new Vector2(0f, -(height - pad + 12f));
            frame.sizeDelta = new Vector2(pictureWidth, pictureHeight);
            height += 12f + pictureHeight;
        }
        box.sizeDelta = new Vector2(boxWidth, height);
        place(target, height);
    }

    private void place(Focus target, float height) {
        var anchor = target.hover != null ? target.hover : target.rect;
        anchor.GetWorldCorners(corners);
        var low = root.InverseTransformPoint(corners[0]);
        var high = root.InverseTransformPoint(corners[2]);
        var bounds = root.rect;
        var half = boxWidth * 0.5f;
        var x = high.x + gap + half;
        if (x + half > bounds.xMax - margin) x = low.x - gap - half;
        x = Mathf.Clamp(x, bounds.xMin + margin + half, bounds.xMax - margin - half);
        var y = Mathf.Clamp((low.y + high.y) * 0.5f, bounds.yMin + margin + height * 0.5f, bounds.yMax - margin - height * 0.5f);
        box.anchoredPosition = new Vector2(x, y);
    }
}
