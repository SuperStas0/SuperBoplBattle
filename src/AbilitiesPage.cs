using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class RightClick : MonoBehaviour, IPointerClickHandler {
    public Action press;

    public void OnPointerClick(PointerEventData data) {
        if (data.button == PointerEventData.InputButton.Right) press();
    }
}

public class AbilitiesPage {
    private const float strip = 64f;
    private const float gap = 10f;
    private const float maxTile = 120f;
    private const float minTile = 24f;
    private const float buttonWidth = 180f;
    private const float buttonHeight = 52f;
    private const float panelGap = 24f;
    private const float headerHeight = 96f;
    private const float cardGap = 12f;
    private const string hint = "Left click or {A} to select, right click or {X} to ban";
    private const string selectHint = "Left click or {A} to select";
    private readonly GameObject hintRow;
    private readonly GameObject selectRow;

    private static readonly Color bannedBorder = new Color(0.85f, 0.27f, 0.27f, 1f);
    public static readonly Color bannedText = new Color(0.72f, 0.06f, 0.1f, 1f);
    private static readonly Color bannedIcon = new Color(0.45f, 0.45f, 0.45f, 0.6f);

    private class Tile {
        public RectTransform rect;
        public Image border;
        public Image icon;
        public string name;
        public Sprite sprite;
        public int state = -1;
    }

    private readonly RectTransform page;
    private readonly RectTransform grid;
    private readonly PadNav nav;
    private readonly List<Tile> tiles = new List<Tile>();
    private readonly Dictionary<string, RectTransform> panels = new Dictionary<string, RectTransform>();
    private readonly Dictionary<string, AbilityInfo> unbuilt = new Dictionary<string, AbilityInfo>();
    private readonly Cards cards;
    private readonly RectTransform properties;
    private readonly TextMeshProUGUI caption;
    private readonly TextMeshProUGUI notice;
    private readonly TextMeshProUGUI headerName;
    private readonly TextMeshProUGUI modded;
    private readonly Image headerIcon;
    private Vector2 laidOut;
    private string shownCaption;
    private string selected;

    public AbilitiesPage(RectTransform parent, PadNav nav, Cards cards) {
        this.nav = nav;
        page = UiKit.rect("Abilities", parent);
        UiKit.stretch(page, Vector2.zero, Vector2.one);
        page.offsetMin = new Vector2(40f, 66f);
        page.offsetMax = new Vector2(-40f, -96f);
        grid = UiKit.rect("Grid", page);
        UiKit.stretch(grid, Vector2.zero, new Vector2(0.5f, 1f));
        grid.offsetMax = new Vector2(-panelGap * 0.5f, 0f);
        caption = UiKit.label(grid, "", 26f, Color.white, TextAlignmentOptions.MidlineLeft);
        bottom(caption.rectTransform);
        UiKit.fit(caption, 12f, 26f);
        hintRow = hintLine(grid, hint);
        selectRow = hintLine(grid, selectHint);
        notice = UiKit.label(grid, "The ability list is not available yet.", 30f, Color.white, TextAlignmentOptions.Center);
        UiKit.stretch(notice.rectTransform, Vector2.zero, Vector2.one);
        notice.gameObject.SetActive(false);
        corner(cards, "Unban all", UiKit.green, buttonWidth + 12f, false);
        corner(cards, "Ban all", bannedBorder, 0f, true);

        var panel = UiKit.rect("Properties", page);
        UiKit.stretch(panel, new Vector2(0.5f, 0f), Vector2.one);
        panel.offsetMin = new Vector2(panelGap * 0.5f, 0f);
        Image headerFill;
        var header = UiKit.frame(panel, "Header", UiKit.cardFill, 3f, out headerFill, 22, 19);
        top(header, 0f, headerHeight);
        var iconRect = UiKit.rect("Icon", header);
        iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(14f, 0f);
        iconRect.sizeDelta = new Vector2(76f, 76f);
        headerIcon = iconRect.gameObject.AddComponent<Image>();
        headerIcon.preserveAspect = true;
        headerIcon.raycastTarget = false;
        headerName = UiKit.label(header, "", 34f, UiKit.yellow, TextAlignmentOptions.MidlineLeft);
        UiKit.stretch(headerName.rectTransform, Vector2.zero, Vector2.one);
        headerName.rectTransform.offsetMin = new Vector2(106f, 0f);
        headerName.rectTransform.offsetMax = new Vector2(-250f, 0f);
        UiKit.fit(headerName, 16f, 34f);
        var banRow = UiKit.rect("Banned", header);
        banRow.anchorMin = banRow.anchorMax = banRow.pivot = new Vector2(1f, 0.5f);
        banRow.anchoredPosition = new Vector2(-16f, 0f);
        banRow.sizeDelta = new Vector2(220f, 44f);
        cards.toggleRow(banRow, SettingsEntries.banned(() => selected));

        this.cards = cards;
        properties = panel;
        foreach (var name in AbilitySettings.vanilla) {
            var info = AbilitySettings.find(name);
            if (info != null) unbuilt[name] = info;
        }
        modded = UiKit.label(panel, "Modded ability: only bans are available", 26f, Color.white, TextAlignmentOptions.Center);
        top(modded.rectTransform, headerHeight + cardGap, 60f);
        UiKit.fit(modded, 14f, 26f);
        modded.gameObject.SetActive(false);
        var unique = UiKit.rect("Unique properties", panel);
        unique.anchorMin = Vector2.zero;
        unique.anchorMax = new Vector2(1f, 0f);
        unique.offsetMin = new Vector2(8f, 4f + (buttonHeight - 44f) * 0.5f);
        unique.offsetMax = new Vector2(-2f * buttonWidth - 28f, 4f + (buttonHeight + 44f) * 0.5f);
        cards.toggleRow(unique, SettingsEntries.uniqueProperties());
    }

    public RectTransform area {
        get {
            return page;
        }
    }

    public void setActive(bool value) {
        page.gameObject.SetActive(value);
    }

    private static void top(RectTransform item, float offset, float size) {
        item.anchorMin = new Vector2(0f, 1f);
        item.anchorMax = Vector2.one;
        item.pivot = new Vector2(0.5f, 1f);
        item.offsetMin = new Vector2(0f, -offset - size);
        item.offsetMax = new Vector2(0f, -offset);
    }

    private void corner(Cards cards, string label, Color color, float right, bool banned) {
        var item = UiKit.colorButton(page, label, label, 24f, color, () => setAll(banned));
        item.anchorMin = item.anchorMax = item.pivot = new Vector2(1f, 0f);
        item.anchoredPosition = new Vector2(-right, 4f);
        item.sizeDelta = new Vector2(buttonWidth, buttonHeight);
        nav.addButton(item, () => setAll(banned), null, null, () => !OnlineSync.following, () => OnlineSync.hostReason);
        cards.gate(item, () => !OnlineSync.following, UiKit.panelFill);
    }

    private static void setAll(bool banned) {
        var list = BannedAbilities.icons();
        if (list != null) BannedAbilities.setAllIn(list, banned);
    }

    private static void ban(string name) {
        BannedAbilities.toggle(name);
    }

    private static int usable(NamedSpriteList list) {
        var count = 0;
        for (var i = BannedAbilities.firstBannable; i < list.sprites.Count; i++) {
            if (list.sprites[i].sprite != null) count++;
        }
        return count;
    }

    private bool ensure() {
        var list = BannedAbilities.icons();
        if (list == null) return tiles.Count > 0;
        if (tiles.Count > 0 && tiles.Count == usable(list)) return true;
        foreach (var tile in tiles) {
            UnityEngine.Object.Destroy(tile.rect.gameObject);
        }
        tiles.Clear();
        laidOut = Vector2.zero;
        for (var i = BannedAbilities.firstBannable; i < list.sprites.Count; i++) {
            var entry = list.sprites[i];
            if (entry.sprite == null) continue;
            create(entry.name, entry.sprite);
        }
        if (tiles.Count > 0 && find(selected) == null) select(tiles[0].name);
        return tiles.Count > 0;
    }

    private Tile find(string name) {
        foreach (var tile in tiles) {
            if (tile.name == name) return tile;
        }
        return null;
    }

    public string current {
        get {
            return selected;
        }
    }

    public void show(string name) {
        if (name != selected && find(name) != null) select(name);
    }

    private void select(string name) {
        selected = name;
        var tile = find(name);
        headerIcon.sprite = tile == null ? null : tile.sprite;
        headerIcon.enabled = tile != null;
        headerName.text = name ?? "";
        AbilityInfo info;
        if (name != null && unbuilt.TryGetValue(name, out info)) {
            unbuilt.Remove(name);
            build(name, info);
        }
        foreach (var pair in panels) {
            pair.Value.gameObject.SetActive(pair.Key == name);
        }
        modded.gameObject.SetActive(name != null && !panels.ContainsKey(name));
    }

    private void build(string name, AbilityInfo info) {
        var holder = UiKit.rect(name, properties);
        UiKit.stretch(holder, Vector2.zero, Vector2.one);
        holder.offsetMax = new Vector2(0f, -headerHeight - cardGap);
        holder.SetSiblingIndex(modded.transform.GetSiblingIndex());
        var list = SettingsEntries.abilityCards(info);
        for (var i = 0; i < list.Length; i++) {
            var card = cards.card(holder, list[i], false);
            top(card, i * (Cards.height + cardGap), Cards.height);
        }
        holder.gameObject.SetActive(false);
        panels[name] = holder;
    }

    private void create(string name, Sprite sprite) {
        Image fill;
        var rect = UiKit.frame(grid, name, Color.white, 3f, out fill, 16, 13);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = fill;
        UiKit.tint(button, UiKit.cardFill);
        button.onClick.AddListener(() => {
            select(name);
            UiKit.deselect();
        });
        rect.gameObject.AddComponent<RightClick>().press = () => ban(name);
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
        tile.sprite = sprite;
        tiles.Add(tile);
        var focus = nav.addButton(rect, () => select(name), null, name, null, null);
        focus.alternate = () => ban(name);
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
        var size = grid.rect.size;
        if (size.x > 1f && size != laidOut) layout(size);
        foreach (var tile in tiles) {
            var banned = BannedAbilities.contains(tile.name);
            var state = (banned ? 1 : 0) + (tile.name == selected ? 2 : 0);
            if (state == tile.state) continue;
            tile.state = state;
            tile.border.color = state >= 2 ? UiKit.yellow : banned ? bannedBorder : UiKit.border;
            tile.icon.color = banned ? bannedIcon : Color.white;
        }
        string text = null;
        var red = false;
        if (target != null && target.caption != null) {
            text = target.caption;
            red = BannedAbilities.contains(target.caption);
        }
        caption.color = red ? bannedText : Color.white;
        headerName.color = BannedAbilities.contains(selected ?? "") ? bannedText : UiKit.yellow;
        var banning = !OnlineSync.following;
        if (hintRow.activeSelf != (text == null && banning)) hintRow.SetActive(text == null && banning);
        if (selectRow.activeSelf != (text == null && !banning)) selectRow.SetActive(text == null && !banning);
        if (caption.gameObject.activeSelf != (text != null)) caption.gameObject.SetActive(text != null);
        if (text == null || text == shownCaption) return;
        shownCaption = text;
        caption.text = text;
    }

    private static void bottom(RectTransform item) {
        item.anchorMin = Vector2.zero;
        item.anchorMax = new Vector2(1f, 0f);
        item.offsetMin = new Vector2(8f, 4f);
        item.offsetMax = new Vector2(-2f, 4f + buttonHeight);
    }

    private static GameObject hintLine(RectTransform parent, string text) {
        var area = UiKit.rect("Hint area", parent);
        bottom(area);
        Badges.line(area, text, 26f, Color.white, 0f);
        return area.gameObject;
    }
}
