using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class BansPage {
    private const float strip = 64f;
    private const float gap = 10f;
    private const float maxTile = 120f;
    private const float minTile = 24f;
    private const float buttonWidth = 200f;
    private const float buttonHeight = 52f;
    private const string hint = "Click or press A to ban or unban";

    private static readonly Color bannedBorder = new Color(0.85f, 0.27f, 0.27f, 1f);
    private static readonly Color bannedText = new Color(0.72f, 0.06f, 0.1f, 1f);
    private static readonly Color bannedIcon = new Color(0.45f, 0.45f, 0.45f, 0.6f);

    private class Tile {
        public RectTransform rect;
        public Image border;
        public Image icon;
        public string name;
        public int state = -1;
    }

    private readonly RectTransform page;
    private readonly PadNav nav;
    private readonly List<Tile> tiles = new List<Tile>();
    private readonly TextMeshProUGUI caption;
    private readonly TextMeshProUGUI notice;
    private Vector2 laidOut;
    private string shownCaption;

    public BansPage(RectTransform parent, PadNav nav) {
        this.nav = nav;
        page = UiKit.rect("Bans", parent);
        UiKit.stretch(page, Vector2.zero, Vector2.one);
        page.offsetMin = new Vector2(40f, 72f);
        page.offsetMax = new Vector2(-40f, -120f);
        caption = UiKit.label(page, hint, 28f, Color.white, TextAlignmentOptions.MidlineLeft);
        caption.rectTransform.anchorMin = new Vector2(0f, 0f);
        caption.rectTransform.anchorMax = new Vector2(1f, 0f);
        caption.rectTransform.offsetMin = new Vector2(8f, 4f);
        caption.rectTransform.offsetMax = new Vector2(-2f * buttonWidth - 40f, 4f + buttonHeight);
        UiKit.fit(caption, 14f, 28f);
        notice = UiKit.label(page, "The ability list is not available yet.", 30f, Color.white, TextAlignmentOptions.Center);
        UiKit.stretch(notice.rectTransform, Vector2.zero, Vector2.one);
        notice.gameObject.SetActive(false);
        corner("Unban all", UiKit.green, buttonWidth + 16f, false);
        corner("Ban all", bannedBorder, 0f, true);
    }

    public RectTransform area {
        get {
            return page;
        }
    }

    public void setActive(bool value) {
        page.gameObject.SetActive(value);
    }

    private void corner(string label, Color color, float right, bool banned) {
        var item = UiKit.colorButton(page, label, label, 26f, color, () => setAll(banned));
        item.anchorMin = item.anchorMax = item.pivot = new Vector2(1f, 0f);
        item.anchoredPosition = new Vector2(-right, 4f);
        item.sizeDelta = new Vector2(buttonWidth, buttonHeight);
        nav.addButton(item, () => setAll(banned), null, null, () => Features.bans.Value);
    }

    private static void setAll(bool banned) {
        var list = BannedAbilities.icons();
        if (list != null) BannedAbilities.setAllIn(list, banned);
    }

    private bool ensure() {
        if (tiles.Count > 0) return true;
        var list = BannedAbilities.icons();
        if (list == null) return false;
        for (var i = BannedAbilities.firstBannable; i < list.sprites.Count; i++) {
            var entry = list.sprites[i];
            if (entry.sprite == null) continue;
            create(entry.name, entry.sprite);
        }
        return tiles.Count > 0;
    }

    private void create(string name, Sprite sprite) {
        Image fill;
        var rect = UiKit.frame(page, name, Color.white, 3f, out fill, 16, 13);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = fill;
        UiKit.tint(button, UiKit.cardFill);
        button.onClick.AddListener(() => {
            BannedAbilities.toggle(name);
            UiKit.deselect();
        });
        rect.gameObject.AddComponent<PressEffect>();
        var iconRect = UiKit.rect("Icon", fill.transform);
        UiKit.stretch(iconRect, new Vector2(-0.07f, -0.07f), new Vector2(1.07f, 1.07f));
        var icon = iconRect.gameObject.AddComponent<Image>();
        icon.sprite = sprite;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        var tile = new Tile();
        tile.rect = rect;
        tile.border = rect.GetComponent<Image>();
        tile.icon = icon;
        tile.name = name;
        tiles.Add(tile);
        nav.addButton(rect, () => BannedAbilities.toggle(name), null, name, () => Features.bans.Value);
    }

    private void layout(Vector2 area) {
        laidOut = area;
        var count = tiles.Count;
        var height = area.y - strip;
        var best = 0f;
        var bestColumns = 1;
        for (var columns = 1; columns <= count; columns++) {
            var rows = (count + columns - 1) / columns;
            var size = Mathf.Min((area.x - (columns - 1) * gap) / columns, (height - (rows - 1) * gap) / rows);
            if (size <= best) continue;
            best = size;
            bestColumns = columns;
        }
        best = Mathf.Clamp(best, minTile, maxTile);
        var used = (count + bestColumns - 1) / bestColumns;
        var left = (area.x - (bestColumns * best + (bestColumns - 1) * gap)) / 2f;
        var top = Mathf.Max(0f, (height - (used * best + (used - 1) * gap)) / 2f);
        for (var i = 0; i < count; i++) {
            var rect = tiles[i].rect;
            rect.sizeDelta = new Vector2(best, best);
            rect.anchoredPosition = new Vector2(left + i % bestColumns * (best + gap), -(top + i / bestColumns * (best + gap)));
        }
    }

    public void update(Focus target) {
        var ready = ensure();
        notice.gameObject.SetActive(!ready);
        if (!ready) return;
        var size = page.rect.size;
        if (size.x > 1f && size != laidOut) layout(size);
        foreach (var tile in tiles) {
            var state = BannedAbilities.contains(tile.name) ? 1 : 0;
            if (state == tile.state) continue;
            tile.state = state;
            tile.border.color = state == 1 ? bannedBorder : UiKit.border;
            tile.icon.color = state == 1 ? bannedIcon : Color.white;
        }
        var text = hint;
        var banned = false;
        if (target != null && target.caption != null) {
            text = target.caption;
            banned = BannedAbilities.contains(target.caption);
        }
        caption.color = banned ? bannedText : Color.white;
        if (text == shownCaption) return;
        shownCaption = text;
        caption.text = text;
    }
}
