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
        add("Vanilla", "Vanilla game settings", null);
        add("Mod", "Mod settings", null);
        add("Abilities amount", "Number of abilities you start with and their maximum amount", null);
        add("Hide abilities", "Masks the ability icons of players with a question mark", "hide.png", 300f);
        add("Guarantee offensive weapon", "Guarantees every player at least 1 offensive ability at the start of a round", null);
        add("Sudden death", "Time before sudden death", null);
        add("Randomize abilities after use", "Turns an ability into another random ability after it is used", null);
        add("Cooldown multiplier", "Multiplies the cooldowns of abilities", null);
        add("Cast time multiplier", "Multiplies the wind-up time of abilities and the recovery after the cast", null);
        add("Jump height", "Multiplies the jump height of players", null);
        add("Jumps amount", "Number of jumps before landing. More than 1 allows jumping mid air", null);
        add("Player scale", "Initial scale of players at the start of a round, in ray hits", null);
        add("Projectile scale", "Multiplies the size of projectiles", null);
        add("Projectile speed", "Multiplies the launch speed of projectiles", null);
        add("Random Abilities amount", "Rolls the number of abilities every round with the set chances", null);
        add("Random Sudden death", "Rolls the time before sudden death every round", null);
        add("Random Hide abilities", "Rolls whether ability icons are masked every round", null);
        add("Random Randomize abilities after use", "Rolls whether abilities turn into other random abilities after use every round", null);
        add("Random Cooldown multiplier", "Rolls the cooldown multiplier every round", null);
        add("Random Cast time multiplier", "Rolls the wind-up and recovery time multiplier every round", null);
        add("Random Jump height", "Rolls the jump height multiplier every round", null);
        add("Random Jumps amount", "Rolls the jumps amount every round", null);
        add("Random Player scale", "Rolls the initial scale of players every round", null);
        add("Random Projectile scale", "Rolls the size of projectiles every round", null);
        add("Random Projectile speed", "Rolls the launch speed of projectiles every round", null);
        add("Expose time", "Shows the time left before sudden death. Off shows the time passed instead", "expose.png");
        add("Unique cooldowns", "Rolls a separate cooldown multiplier for each ability slot", null);
        add("Unique blackholes", "Rolls a separate scale for each black hole", null);
        add("Unique hide", "Rolls hiding separately for each ability slot", "uniquehide.png", 300f);
        add("Unique scales", "Rolls a separate scale for each player", "scales.png", 470f);
        add("Display randomizations", "Displays randomized values on round start", "display.png", 480f);
        add("Natural ability spawning", "Abilities drop from the sky during a match", null);
        add("Random mirroring", "Random ability slots in the same position get the same ability for every player", "mirror.png", 340f);
        add("Help", "Shows help popups for all settings on hover", null);
        add("Presets", "Opens the settings presets menu", null);
        add("Reset match", "Resets match settings to default values", null);
        add("Reset abilities", "Resets ability properties to default values. Bans are kept", null);
        add("General page", "Opens the general page", null);
        add("Match page", "Opens the match page", null);
        add("Abilities page", "Opens the abilities page", null);
        add("Maps page", "Opens the maps page", null);
        add("Grass maps", "Shows the grass maps", null);
        add("Snow maps", "Shows the snow maps", null);
        add("Space maps", "Shows the space maps", null);
        add("Custom maps", "Shows maps without a known type", null);
        add("Map", "Banned maps are skipped when the next map is picked, unless every map is banned", null);
        add("Auto random", "Joined characters get the random ability in every slot", "random.png");
        add("Overwrite settings menu", "Redirects the \"Settings\" option of the main menu to this menu", null);
        add("Overwrite pause menu", "Replaces the in-game pause menu with an extended custom one", "pause.png");
        add("Fix held leave button", "Prevents held-over inputs from exiting the match", null);
        add("Display sudden death timer", "Adds a visual sudden death timer", "timer.png");
        add("Prevent ability swap", "Removes the option to change the ability loadout between rounds", "swap.png", 500f);
        add("Auto continue", "Automatically advances the score screen", null);
        add("Display timers", "Shows shrinking bars for some duration based abilities", "bars.png", 260f);
        add("Optimize game", "Runs parts of the game more efficiently without changing gameplay or visuals, which removes stutters and lowers CPU load", null);
        add("Display ping and FPS", "Shows FPS and the highest ping in the corner, and the ping of other players below their character online", "fps.png", 200f);
        add("Fair draw", "Winners dying before the score screen appears make the round a draw with every player who died shortly before", null);
        add("8-directional keyboard aiming", "Movement keys pressed while aiming snap the aim to 8 directions, like on a gamepad", null);
        add("Aim assist", "Growth ray, Shrink ray, Blink gun and Grappling hook aim at a player near the cursor or within 75 degrees of the stick direction", null);
        add("Display trajectories", "Shows the path of Bow, Grenade and Smoke throws while charging and the line ahead of missiles, up to where they touch a platform", null);
        add("Mouse coloring", "Colors the cursor with the color of the player on keyboard, and keeps the last color in menus without players", null);
        add("Player memory", "Remembers the color, team and loadout of each controller and keyboard", null);
        add("Banned", "Banned abilities do not appear in random rolls and bubbles", null);
        add("Black hole uses", "Number of times a black hole can be used before it becomes inactive", null);
        add("Black hole initial scale", "Initial scale of a black hole when it is cast, in ray hits. -1 and below make a white hole", null);
        add("Random Black hole uses", "Rolls how many times a black hole can be used every round", null);
        add("Random Black hole initial scale", "Rolls the initial scale of black holes every round", null);
        add("Gust power", "Push strength of gust", null);
        add("Dash length", "Length of dash", null);
        add("Dash speed", "Speed kept after dash", null);
        add("Engine power", "Peak push strength of engine", null);
        add("Engine duration", "How long engine runs, in seconds", null);
        add("Blink gun duration", "How long objects hit by blink gun stay gone, in seconds", null);
        add("Rock duration", "How long rock lasts, in seconds", null);
        add("Rock scale", "Radius of rock", null);
        add("Rock bounciness", "How strongly rock bounces off surfaces. A bouncier surface uses its own bounciness instead", null);
        add("Meteor power", "Pushback of the meteor landing", null);
        add("Beam rotation speed", "Rotation speed of beam", null);
        add("Beam duration", "How long beam lasts on the ground, in seconds. The duration in the air scales with it", null);
        add("Grenade blow time", "Time before grenade explodes, in seconds", null);
        add("Smoke clouds", "Number of smoke clouds spawned", null);
        add("Roll wind-up time", "How long roll has to charge before release, in seconds", null);
        add("Roll duration", "How long roll lasts after release, in seconds", null);
        add("Mine activation time", "Time after placing before mine becomes active, in seconds", null);
        add("Mine blow up time", "How long a triggered mine chases before it explodes on its own, in seconds", null);
        add("Mine trigger area", "Radius around mine that triggers it", null);
        add("Teleport area", "Radius of the area around the marker that gets swapped. The area around the player scales with it", null);
        add("Grappling hook length", "Length of the rope", null);
        add("Magnet gun hold duration", "How long magnet gun holds an object before releasing it, in seconds", null);
        add("Spike size", "Length of spike. Its width scales with it", null);
        add("Recharge while invisible", "Lets the cooldown of invisibility recharge while the player is invisible", null);
        add("Cancellable", "Jump cancels the meteor before it drops. With an air jump left, the player jumps and spends it, otherwise falls", null);
        add("Ability cooldown", "Cooldown of this ability in seconds. The cooldown multiplier of the match page applies on top", null);
        add("Pushable", "Lets gust and meteor shockwaves push it back", null);
        add("Ability cast time", "Wind-up time of this ability in seconds. Its wind-up and recovery animations play faster or slower by the same multiplier. The cast time multiplier of the match page applies on top", null);
        add("Random ability property", "Rolls the value in the set range every round", null);
        add("Unique properties", "Rolls randomized ability properties again on every use instead of once per round. Cooldowns and cast times are rolled once per round", null);
        add("Preset slot", "Selects this preset slot", null);
        add("Contact", "Shows contact links of the author", null);
        add("Contact link", "Opens this link in the browser", null);
        add("Preset Competitive", "Skill-focused gameplay in equal conditions", null);
        add("Preset Relaxed", "Laid-back gameplay with mild randomization", null);
        add("Preset Mayhem", "Fast gameplay built around explosions and projectiles", null);
        add("Preset Secrets", "Slow gameplay where nothing is known in advance", null);
        add("Preset Chaos", "Maximum randomization in every round", null);
        add("Include Match", "Includes match settings when saving and loading", null);
        add("Include Abilities", "Includes ability bans and properties when saving and loading", null);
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
    private const float sameDistance = 60f;
    private const float largeShare = 0.5f;

    private readonly RectTransform root;
    private readonly RectTransform box;
    private readonly CanvasGroup group;
    private readonly TextMeshProUGUI title;
    private readonly TextMeshProUGUI reason;
    private readonly TextMeshProUGUI body;
    private readonly RawImage picture;
    private readonly Vector3[] corners = new Vector3[4];
    private readonly List<Rect> obstacles = new List<Rect>();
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
        reason = UiKit.label(fill.transform, "", 26f, AbilitiesPage.bannedText, TextAlignmentOptions.Top);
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
        var card = anchor.GetComponentInParent<CardFrame>();
        var avoid = card != null ? (RectTransform)card.transform : anchor;
        Vector2 low;
        Vector2 high;
        extent(avoid, out low, out high);
        Vector2 anchorLow;
        Vector2 anchorHigh;
        extent(anchor, out anchorLow, out anchorHigh);
        var bounds = root.rect;
        var half = new Vector2(boxWidth * 0.5f, height * 0.5f);
        var middle = (anchorLow + anchorHigh) * 0.5f;
        var spots = new Vector2[] {
            new Vector2(high.x + gap + half.x, middle.y),
            new Vector2(low.x - gap - half.x, middle.y),
            new Vector2(middle.x, low.y - gap - half.y),
            new Vector2(middle.x, high.y + gap + half.y)
        };
        var places = new List<Vector2>();
        var distances = new List<float>();
        var closest = float.MaxValue;
        foreach (var spot in spots) {
            var clamped = clamp(spot, bounds, half);
            if (clamped.x - half.x < high.x && clamped.x + half.x > low.x && clamped.y - half.y < high.y && clamped.y + half.y > low.y) continue;
            var dx = Mathf.Max(0f, Mathf.Max(clamped.x - half.x - anchorHigh.x, anchorLow.x - clamped.x - half.x));
            var dy = Mathf.Max(0f, Mathf.Max(clamped.y - half.y - anchorHigh.y, anchorLow.y - clamped.y - half.y));
            var distance = Mathf.Sqrt(dx * dx + dy * dy);
            places.Add(clamped);
            distances.Add(distance);
            closest = Mathf.Min(closest, distance);
        }
        if (places.Count == 0) {
            box.anchoredPosition = clamp(spots[0], bounds, half);
            return;
        }
        collect(avoid);
        var best = 0;
        var bestCover = float.MaxValue;
        for (var i = 0; i < places.Count; i++) {
            if (distances[i] > closest + sameDistance) continue;
            var cover = covered(new Rect(places[i] - half, half * 2f));
            if (cover > bestCover - 1f && (cover > bestCover + 1f || distances[i] >= distances[best])) continue;
            best = i;
            bestCover = cover;
        }
        box.anchoredPosition = places[best];
    }

    private void collect(RectTransform avoid) {
        obstacles.Clear();
        var limit = root.rect.width * root.rect.height * largeShare;
        var items = new List<Component>();
        items.AddRange(root.GetComponentsInChildren<Selectable>());
        items.AddRange(root.GetComponentsInChildren<CardFrame>());
        foreach (var text in root.GetComponentsInChildren<TMP_Text>()) {
            if (!string.IsNullOrEmpty(text.text)) items.Add(text);
        }
        foreach (var item in items) {
            var rect = (RectTransform)item.transform;
            if (rect.IsChildOf(box) || rect.IsChildOf(avoid)) continue;
            var shape = area(rect);
            var mask = rect.GetComponentInParent<RectMask2D>();
            if (mask != null && mask.transform != rect) {
                var clip = area((RectTransform)mask.transform);
                shape = Rect.MinMaxRect(Mathf.Max(shape.xMin, clip.xMin), Mathf.Max(shape.yMin, clip.yMin), Mathf.Min(shape.xMax, clip.xMax), Mathf.Min(shape.yMax, clip.yMax));
            }
            if (shape.width <= 0f || shape.height <= 0f || shape.width * shape.height > limit) continue;
            obstacles.Add(shape);
        }
    }

    private Rect area(RectTransform item) {
        Vector2 low;
        Vector2 high;
        extent(item, out low, out high);
        return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
    }

    private float covered(Rect spot) {
        var total = 0f;
        foreach (var obstacle in obstacles) {
            var width = Mathf.Min(spot.xMax, obstacle.xMax) - Mathf.Max(spot.xMin, obstacle.xMin);
            var height = Mathf.Min(spot.yMax, obstacle.yMax) - Mathf.Max(spot.yMin, obstacle.yMin);
            if (width > 0f && height > 0f) total += width * height;
        }
        return total;
    }

    private void extent(RectTransform item, out Vector2 low, out Vector2 high) {
        item.GetWorldCorners(corners);
        low = root.InverseTransformPoint(corners[0]);
        high = root.InverseTransformPoint(corners[2]);
    }

    private static Vector2 clamp(Vector2 spot, Rect bounds, Vector2 half) {
        var x = Mathf.Clamp(spot.x, bounds.xMin + margin + half.x, bounds.xMax - margin - half.x);
        var y = Mathf.Clamp(spot.y, bounds.yMin + margin + half.y, bounds.yMax - margin - half.y);
        return new Vector2(x, y);
    }
}
