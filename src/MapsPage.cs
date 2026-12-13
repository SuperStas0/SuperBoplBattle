using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class MapsPage {
    private const float strip = 64f;
    private const float gap = 10f;
    private const float aspect = 16f / 9f;
    private const float tileWidth = 320f;
    private const float barWidth = 8f;
    private const float buttonWidth = 180f;
    private const float buttonHeight = 52f;
    private const float tabWidth = 240f;
    private const float tabHeight = 60f;
    private const float tabFont = 30f;
    private const int customGroup = 3;
    private const string hint = "Left click or {A} to ban";
    private static readonly Color bannedBorder = new Color(0.85f, 0.27f, 0.27f, 1f);
    private static readonly Color bannedImage = new Color(0.45f, 0.45f, 0.45f, 0.6f);
    private static readonly string[] groupNames = new string[] { "Grass", "Snow", "Space", "Custom" };
    private static readonly string[] groupTypes = new string[] { "grass", "snow", "space" };
    private static readonly int[][] groupRanges = new int[][] {
        new int[] { 1, 21, 40, 52, 65, 94 },
        new int[] { 22, 33, 53, 58, 95, 114 },
        new int[] { 34, 39, 59, 64, 115, 124 }
    };

    private class Tile {
        public RectTransform rect;
        public Image border;
        public Image picture;
        public TextMeshProUGUI number;
        public TextMeshProUGUI source;
        public int map;
        public int group;
        public CustomMap custom;
        public Sprite own;
        public int state = -1;
    }

    private readonly RectTransform page;
    private readonly RectTransform grid;
    private readonly RectTransform content;
    private readonly RectTransform bar;
    private readonly RectTransform handle;
    private readonly PadNav nav;
    private readonly List<Tile> tiles = new List<Tile>();
    private readonly GameObject hintRow;
    private readonly List<Button> groupButtons = new List<Button>();
    private readonly List<Tile> shown = new List<Tile>();
    private readonly Queue<Tile> unloaded = new Queue<Tile>();
    private int group = -1;
    private Vector2 laidOut;
    private float scroll;
    private float maxScroll;
    private float rowStep;
    private Focus lastFocus;

    public MapsPage(RectTransform parent, PadNav nav, Cards cards) {
        this.nav = nav;
        page = UiKit.rect("Maps", parent);
        UiKit.stretch(page, Vector2.zero, Vector2.one);
        page.offsetMin = new Vector2(40f, 66f);
        page.offsetMax = new Vector2(-40f, -96f);
        grid = UiKit.rect("Grid", page);
        UiKit.stretch(grid, Vector2.zero, Vector2.one);
        grid.offsetMin = new Vector2(0f, strip);
        grid.offsetMax = new Vector2(0f, -tabHeight - gap);
        grid.gameObject.AddComponent<RectMask2D>();
        content = UiKit.rect("Content", grid);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = Vector2.one;
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;
        bar = UiKit.rect("Scroll bar", grid);
        bar.anchorMin = new Vector2(1f, 0f);
        bar.anchorMax = Vector2.one;
        bar.pivot = new Vector2(1f, 0.5f);
        bar.anchoredPosition = Vector2.zero;
        bar.sizeDelta = new Vector2(barWidth, 0f);
        UiKit.fill(bar, UiKit.track, 4).raycastTarget = false;
        handle = UiKit.rect("Handle", bar);
        handle.anchorMin = new Vector2(0f, 1f);
        handle.anchorMax = Vector2.one;
        handle.pivot = new Vector2(0.5f, 1f);
        UiKit.fill(handle, Color.white, 4).raycastTarget = false;
        for (var i = 0; i < groupNames.Length; i++) {
            groupTab(i);
        }
        var area = UiKit.rect("Hint area", page);
        area.anchorMin = Vector2.zero;
        area.anchorMax = new Vector2(1f, 0f);
        area.offsetMin = new Vector2(8f, 4f);
        area.offsetMax = new Vector2(-2f * buttonWidth - 28f, 4f + buttonHeight);
        Badges.line(area, hint, 26f, Color.white, 0f);
        hintRow = area.gameObject;
        corner(cards, "Unban all", UiKit.green, buttonWidth + 12f, false);
        corner(cards, "Ban all", bannedBorder, 0f, true);
        for (var i = 1; i <= BannedMaps.count; i++) {
            create(i, null);
        }
        foreach (var custom in CustomMaps.load()) {
            create(0, custom);
        }
        var hasCustom = tiles.Exists(tile => tile.group == customGroup);
        groupButtons[customGroup].gameObject.SetActive(hasCustom);
        layoutTabs();
        select(0);
    }

    public RectTransform area {
        get {
            return page;
        }
    }

    public void setActive(bool value) {
        page.gameObject.SetActive(value);
    }

    private void corner(Cards cards, string label, Color color, float right, bool banned) {
        var item = UiKit.colorButton(page, label, label, 24f, color, () => banGroup(banned));
        item.anchorMin = item.anchorMax = item.pivot = new Vector2(1f, 0f);
        item.anchoredPosition = new Vector2(-right, 4f);
        item.sizeDelta = new Vector2(buttonWidth, buttonHeight);
        nav.addButton(item, () => banGroup(banned), null, null, () => !OnlineSync.following, () => OnlineSync.hostReason);
        cards.gate(item, () => !OnlineSync.following, UiKit.panelFill);
    }

    private void banGroup(bool banned) {
        var maps = new List<int>();
        var customs = new List<string>();
        foreach (var tile in shown) {
            if (tile.custom == null) maps.Add(tile.map);
            else customs.Add(tile.custom.id);
        }
        BannedMaps.set(maps, customs, banned);
    }

    private static void toggle(Tile tile) {
        if (tile.custom == null) BannedMaps.toggle(tile.map);
        else BannedMaps.toggleCustom(tile.custom.id);
    }

    private static bool banned(Tile tile) {
        return tile.custom == null ? BannedMaps.contains(tile.map) : BannedMaps.containsCustom(tile.custom.id);
    }

    private void groupTab(int index) {
        var name = groupNames[index];
        var item = UiKit.button(page, name, name, tabFont, () => select(index));
        item.anchorMin = item.anchorMax = item.pivot = new Vector2(0.5f, 1f);
        item.sizeDelta = new Vector2(tabWidth, tabHeight);
        groupButtons.Add(item.GetComponent<Button>());
        nav.addButton(item, () => select(index), name + " maps", null, null);
    }

    private void layoutTabs() {
        var active = groupButtons.FindAll(button => button.gameObject.activeSelf);
        var left = -(active.Count * tabWidth + (active.Count - 1) * gap) * 0.5f + tabWidth * 0.5f;
        for (var i = 0; i < active.Count; i++) {
            ((RectTransform)active[i].transform).anchoredPosition = new Vector2(left + i * (tabWidth + gap), 0f);
        }
    }

    public int current {
        get {
            return group;
        }
    }

    public void show(int index) {
        if (index >= 0 && index < groupButtons.Count && groupButtons[index].gameObject.activeSelf) select(index);
    }

    private void select(int index) {
        if (index == group) return;
        group = index;
        shown.Clear();
        foreach (var tile in tiles) {
            tile.rect.gameObject.SetActive(tile.group == group);
            if (tile.group == group) shown.Add(tile);
        }
        for (var i = 0; i < groupButtons.Count; i++) {
            UiKit.tint(groupButtons[i], i == group ? UiKit.yellow : UiKit.pillFill);
        }
        scroll = 0f;
        laidOut = Vector2.zero;
    }

    private static int groupOf(int map) {
        for (var index = 0; index < groupRanges.Length; index++) {
            var ranges = groupRanges[index];
            for (var i = 0; i < ranges.Length; i += 2) {
                if (map >= ranges[i] && map <= ranges[i + 1]) return index;
            }
        }
        return customGroup;
    }

    private static int groupOf(string type) {
        var index = System.Array.IndexOf(groupTypes, type);
        return index < 0 ? customGroup : index;
    }

    private void create(int map, CustomMap custom) {
        Image fill;
        var rect = UiKit.frame(content, custom == null ? "Map " + map : "Custom map " + custom.id, Color.white, 3f, out fill, 16, 13);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        var tile = new Tile();
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = fill;
        UiKit.tint(button, UiKit.cardFill);
        button.onClick.AddListener(() => {
            toggle(tile);
            UiKit.deselect();
        });
        rect.gameObject.AddComponent<PressEffect>();
        tile.rect = rect;
        tile.border = rect.GetComponent<Image>();
        tile.map = map;
        tile.custom = custom;
        tile.group = custom == null ? groupOf(map) : groupOf(custom.type);
        var pictureRect = UiKit.rect("Picture", fill.transform);
        UiKit.stretch(pictureRect, Vector2.zero, Vector2.one);
        tile.picture = pictureRect.gameObject.AddComponent<Image>();
        tile.picture.raycastTarget = false;
        tile.number = UiKit.label(fill.transform, map.ToString(), 40f, Color.white, TextAlignmentOptions.Center);
        UiKit.stretch(tile.number.rectTransform, Vector2.zero, Vector2.one);
        tile.number.margin = new Vector4(6f, 2f, 8f, 2f);
        tile.number.outlineColor = Color.black;
        if (custom == null) unloaded.Enqueue(tile);
        else {
            tile.source = UiKit.label(fill.transform, custom.mod, 18f, Color.white, TextAlignmentOptions.BottomLeft);
            UiKit.stretch(tile.source.rectTransform, Vector2.zero, new Vector2(0.6f, 1f));
            tile.source.margin = new Vector4(8f, 2f, 4f, 2f);
            tile.source.outlineColor = Color.black;
            tile.source.outlineWidth = 0.2f;
            UiKit.fit(tile.source, 8f, 18f);
        }
        show(tile, tile.own);
        tiles.Add(tile);
        nav.addButton(rect, () => toggle(tile), "Map", null, () => !OnlineSync.following, () => OnlineSync.hostReason).title = "Map " + map;
    }

    private static void show(Tile tile, Sprite sprite) {
        tile.picture.sprite = sprite;
        tile.picture.enabled = sprite != null;
        if (tile.custom != null) tile.number.text = "No preview\nID " + tile.custom.id;
        tile.number.enabled = tile.custom != null || sprite == null;
        tile.number.alignment = sprite == null ? TextAlignmentOptions.Center : TextAlignmentOptions.BottomRight;
        tile.number.outlineWidth = sprite == null ? 0f : 0.2f;
        var size = tile.custom == null ? 40f : 24f;
        UiKit.fit(tile.number, 10f, sprite == null ? size : size * 0.65f);
    }

    public void stream(int count) {
        for (var i = 0; i < count && unloaded.Count > 0; i++) {
            var tile = unloaded.Dequeue();
            var texture = load(tile.map);
            if (texture == null) continue;
            tile.own = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            show(tile, tile.own);
        }
    }

    private static Texture2D load(int map) {
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("maps/" + map + ".jpg")) {
            if (stream == null) return null;
            using (var memory = new MemoryStream()) {
                stream.CopyTo(memory);
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                texture.LoadImage(memory.ToArray());
                texture.filterMode = FilterMode.Bilinear;
                texture.wrapMode = TextureWrapMode.Clamp;
                return texture;
            }
        }
    }

    private void layout(Vector2 area) {
        laidOut = area;
        var count = shown.Count;
        var width = Mathf.Min(tileWidth, area.x - 2f * barWidth);
        var tall = width / aspect;
        var columns = Mathf.Max(1, Mathf.FloorToInt((area.x - 2f * barWidth + gap) / (width + gap)));
        var rows = (count + columns - 1) / columns;
        var used = Mathf.Min(count, columns);
        var height = rows * tall + Mathf.Max(0, rows - 1) * gap;
        var left = (area.x - (used * width + (used - 1) * gap)) / 2f;
        var top = Mathf.Max(0f, (area.y - height) / 2f);
        for (var i = 0; i < count; i++) {
            var rect = shown[i].rect;
            rect.sizeDelta = new Vector2(width, tall);
            rect.anchoredPosition = new Vector2(left + i % columns * (width + gap), -(top + i / columns * (tall + gap)));
        }
        content.sizeDelta = new Vector2(0f, Mathf.Max(area.y, height));
        maxScroll = Mathf.Max(0f, height - area.y);
        rowStep = tall + gap;
        bar.gameObject.SetActive(maxScroll > 0f);
        scrollTo(scroll);
    }

    private void scrollTo(float value) {
        scroll = Mathf.Clamp(value, 0f, maxScroll);
        content.anchoredPosition = new Vector2(0f, scroll);
        if (maxScroll <= 0f) return;
        var view = grid.rect.height;
        var size = view * view / (view + maxScroll);
        handle.sizeDelta = new Vector2(0f, size);
        handle.anchoredPosition = new Vector2(0f, -(view - size) * scroll / maxScroll);
    }

    private void follow() {
        var focus = nav.focus;
        if (focus == lastFocus) return;
        lastFocus = focus;
        if (focus == null || focus.rect.parent != content) return;
        scrollTo(-focus.rect.anchoredPosition.y + focus.rect.rect.height / 2f - grid.rect.height / 2f);
    }

    private void wheel() {
        var mouse = Mouse.current;
        if (mouse == null || maxScroll <= 0f) return;
        var delta = mouse.scroll.ReadValue().y;
        if (delta == 0f || !RectTransformUtility.RectangleContainsScreenPoint(grid, mouse.position.ReadValue(), null)) return;
        scrollTo(scroll - Mathf.Sign(delta) * rowStep);
    }

    public void update() {
        var size = grid.rect.size;
        if (size.x > 1f && size != laidOut) layout(size);
        follow();
        wheel();
        foreach (var tile in tiles) {
            var state = banned(tile) ? 1 : 0;
            if (state == tile.state) continue;
            tile.state = state;
            tile.border.color = state == 1 ? bannedBorder : UiKit.border;
            tile.number.color = state == 1 ? AbilitiesPage.bannedText : Color.white;
            if (tile.source != null) tile.source.color = tile.number.color;
            if (tile.picture != null) tile.picture.color = state == 1 ? bannedImage : Color.white;
        }
        if (hintRow.activeSelf != !OnlineSync.following) hintRow.SetActive(!OnlineSync.following);
    }
}
