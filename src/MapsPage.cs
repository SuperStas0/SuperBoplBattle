using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class MapsPage {
    private const float strip = 64f;
    private const float gap = 10f;
    private const float aspect = 16f / 9f;
    private const float maxWidth = 260f;
    private const float minWidth = 40f;
    private const float buttonWidth = 180f;
    private const float buttonHeight = 52f;
    private const string hint = "Click or {A} to ban";
    private static readonly Color bannedBorder = new Color(0.85f, 0.27f, 0.27f, 1f);
    private static readonly Color bannedImage = new Color(0.45f, 0.45f, 0.45f, 0.6f);

    private class Tile {
        public RectTransform rect;
        public Image border;
        public Image picture;
        public TextMeshProUGUI number;
        public int map;
        public Sprite own;
        public bool real;
        public int state = -1;
    }

    private readonly RectTransform page;
    private readonly RectTransform grid;
    private readonly PadNav nav;
    private readonly List<Tile> tiles = new List<Tile>();
    private readonly GameObject hintRow;
    private Vector2 laidOut;

    public MapsPage(RectTransform parent, PadNav nav, Cards cards) {
        this.nav = nav;
        page = UiKit.rect("Maps", parent);
        UiKit.stretch(page, Vector2.zero, Vector2.one);
        page.offsetMin = new Vector2(40f, 66f);
        page.offsetMax = new Vector2(-40f, -96f);
        grid = UiKit.rect("Grid", page);
        UiKit.stretch(grid, Vector2.zero, Vector2.one);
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
            create(i);
        }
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
        var item = UiKit.colorButton(page, label, label, 24f, color, () => BannedMaps.setAll(banned));
        item.anchorMin = item.anchorMax = item.pivot = new Vector2(1f, 0f);
        item.anchoredPosition = new Vector2(-right, 4f);
        item.sizeDelta = new Vector2(buttonWidth, buttonHeight);
        nav.addButton(item, () => BannedMaps.setAll(banned), null, null, () => !OnlineSync.following, () => OnlineSync.hostReason);
        cards.gate(item, () => !OnlineSync.following, UiKit.panelFill);
    }

    private void create(int map) {
        Image fill;
        var rect = UiKit.frame(grid, "Map " + map, Color.white, 3f, out fill, 16, 13);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = fill;
        UiKit.tint(button, UiKit.cardFill);
        button.onClick.AddListener(() => {
            BannedMaps.toggle(map);
            UiKit.deselect();
        });
        rect.gameObject.AddComponent<PressEffect>();
        var tile = new Tile();
        tile.rect = rect;
        tile.border = rect.GetComponent<Image>();
        tile.map = map;
        var pictureRect = UiKit.rect("Picture", fill.transform);
        UiKit.stretch(pictureRect, Vector2.zero, Vector2.one);
        tile.picture = pictureRect.gameObject.AddComponent<Image>();
        tile.picture.raycastTarget = false;
        tile.number = UiKit.label(fill.transform, map.ToString(), 40f, Color.white, TextAlignmentOptions.Center);
        UiKit.stretch(tile.number.rectTransform, Vector2.zero, Vector2.one);
        tile.number.margin = new Vector4(6f, 2f, 8f, 2f);
        tile.number.outlineColor = Color.black;
        var texture = load(map);
        if (texture != null) tile.own = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        show(tile, tile.own);
        tiles.Add(tile);
        nav.addButton(rect, () => BannedMaps.toggle(map), "Map", null, () => !OnlineSync.following, () => OnlineSync.hostReason);
    }

    private static void show(Tile tile, Sprite sprite) {
        tile.picture.sprite = sprite;
        tile.picture.enabled = sprite != null;
        tile.number.alignment = sprite == null ? TextAlignmentOptions.Center : TextAlignmentOptions.BottomRight;
        tile.number.outlineWidth = sprite == null ? 0f : 0.2f;
        UiKit.fit(tile.number, 10f, sprite == null ? 40f : 26f);
    }

    private static void preview(Tile tile) {
        if (tile.real) return;
        var level = tile.map - 1;
        MapPreviews.prepare(level);
        tile.real = MapPreviews.real(level);
        var sprite = tile.real || tile.own == null ? MapPreviews.sprite(level) : tile.own;
        if (sprite != tile.picture.sprite) show(tile, sprite);
    }

    private static Texture2D load(int map) {
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("maps/" + map + ".png")) {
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
        var count = tiles.Count;
        var height = area.y - strip;
        var best = 0f;
        var bestColumns = 1;
        for (var columns = 1; columns <= count; columns++) {
            var rows = (count + columns - 1) / columns;
            var width = Mathf.Min((area.x - (columns - 1) * gap) / columns, (height - (rows - 1) * gap) / rows * aspect);
            if (width <= best) continue;
            best = width;
            bestColumns = columns;
        }
        best = Mathf.Clamp(best, minWidth, maxWidth);
        var tall = best / aspect;
        var used = (count + bestColumns - 1) / bestColumns;
        var left = (area.x - (bestColumns * best + (bestColumns - 1) * gap)) / 2f;
        var top = Mathf.Max(0f, (height - (used * tall + (used - 1) * gap)) / 2f);
        for (var i = 0; i < count; i++) {
            var rect = tiles[i].rect;
            rect.sizeDelta = new Vector2(best, tall);
            rect.anchoredPosition = new Vector2(left + i % bestColumns * (best + gap), -(top + i / bestColumns * (tall + gap)));
        }
    }

    public void update() {
        var size = grid.rect.size;
        if (size.x > 1f && size != laidOut) layout(size);
        foreach (var tile in tiles) {
            preview(tile);
            var state = BannedMaps.contains(tile.map) ? 1 : 0;
            if (state == tile.state) continue;
            tile.state = state;
            tile.border.color = state == 1 ? bannedBorder : UiKit.border;
            tile.number.color = state == 1 ? AbilitiesPage.bannedText : Color.white;
            if (tile.picture != null) tile.picture.color = state == 1 ? bannedImage : Color.white;
        }
        if (hintRow.activeSelf != !OnlineSync.following) hintRow.SetActive(!OnlineSync.following);
    }
}
