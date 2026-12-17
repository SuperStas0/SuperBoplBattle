using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class CardFrame : MonoBehaviour {
}

public class Cards {
    public const float height = 64f;
    public const float gridHeight = 100f;
    private const float rowHeight = 44f;
    private const float wideGrow = 10f;
    private const float titleWidth = 230f;
    private const float titlePad = 8f;
    private const float subHeight = 28f;
    private const float subFont = 16f;
    private const float subGap = 4f;
    private const float subTop = titlePad + subHeight + subGap;
    private const float left = 18f;
    private const float right = 10f;
    private const float titleShare = 0.3f;
    private const float infoShare = 0.42f;
    private const float diceSize = 44f;
    private const float pipSize = 8f;
    private const float pipOffset = 11f;
    private const float pillWidth = 150f;
    private const float pillHeight = 38f;
    private const float switchWidth = 96f;
    private const float entryGap = 16f;
    private const float titleMax = 24f;
    private const float titleMin = 12f;
    private const float titleFloor = 18f;
    private static readonly Color light = new Color(0.56f, 0.76f, 0.95f, 1f);

    private readonly PadNav nav;
    private readonly List<Action> refreshers;
    private readonly List<SettingsEntry> ranges;
    private readonly List<TextMeshProUGUI> titles = new List<TextMeshProUGUI>();
    private readonly List<bool> titleInfos = new List<bool>();
    private bool titlesSized;

    public Cards(PadNav nav, List<Action> refreshers, List<SettingsEntry> ranges) {
        this.nav = nav;
        this.refreshers = refreshers;
        this.ranges = ranges;
    }

    public void gate(RectTransform target, Func<bool> enabled, Color background) {
        var group = target.gameObject.AddComponent<CanvasGroup>();
        var fade = target.gameObject.AddComponent<FlatFade>();
        fade.background = background;
        var shown = -1;
        refreshers.Add(() => {
            var on = enabled();
            var value = on ? 1 : 0;
            if (value == shown) return;
            shown = value;
            fade.set(!on);
            group.interactable = on;
            group.blocksRaycasts = on;
        });
    }

    public void hold(RectTransform target, SettingsEntry entry) {
        if (!entry.synced) return;
        var group = target.gameObject.AddComponent<CanvasGroup>();
        var shown = -1;
        refreshers.Add(() => {
            var value = OnlineSync.following ? 1 : 0;
            if (value == shown) return;
            shown = value;
            group.interactable = value == 0;
            group.blocksRaycasts = value == 0;
        });
    }

    public RectTransform card(RectTransform parent, SettingCard item, bool grid) {
        Image cardFill;
        var rect = UiKit.frame(parent, item.title, UiKit.cardFill, 3f, out cardFill, 22, 19);
        rect.gameObject.AddComponent<CardFrame>();
        var on = new Func<bool>(() => item.random != null && item.random.get() == 1);
        var row = UiKit.rect("Row", rect);
        UiKit.stretch(row, Vector2.zero, Vector2.one);
        row.offsetMin = new Vector2(left, 0f);
        row.offsetMax = new Vector2(-right, 0f);
        var head = holder(row, "Title", 0f, grid ? 0f : titleShare);
        if (grid) head.offsetMax = new Vector2(titleWidth, 0f);
        var under = grid && (item.sub != null || item.extra != null);
        var title = UiKit.label(head, item.title, 24f, Color.white, TextAlignmentOptions.MidlineLeft);
        UiKit.stretch(title.rectTransform, Vector2.zero, Vector2.one);
        title.rectTransform.offsetMax = new Vector2(-8f, 0f);
        UiKit.fit(title, titleMin, titleMax);
        if (grid) {
            title.rectTransform.offsetMin = new Vector2(0f, titlePad);
            title.rectTransform.offsetMax = new Vector2(-8f, -titlePad);
            title.enableWordWrapping = true;
            titles.Add(title);
            titleInfos.Add(item.info != null || under);
            if (titles.Count == 1) refreshers.Add(sizeTitles);
        }
        TextMeshProUGUI info = null;
        if (item.info != null) {
            info = UiKit.label(head, "", 18f, UiKit.yellow, TextAlignmentOptions.MidlineLeft);
            UiKit.stretch(info.rectTransform, Vector2.zero, new Vector2(1f, infoShare));
            info.rectTransform.offsetMax = new Vector2(-8f, 0f);
            if (grid) {
                info.rectTransform.anchorMax = new Vector2(1f, 0f);
                info.rectTransform.offsetMin = new Vector2(0f, titlePad);
                info.rectTransform.offsetMax = new Vector2(-8f, titlePad + subHeight);
            }
            UiKit.fit(info, 10f, 18f);
            var shownText = "";
            refreshers.Add(() => {
                if (!on()) return;
                var text = item.info();
                if (text == shownText) return;
                shownText = text;
                info.text = text;
            });
        }
        nav.addHover(head, item.helpKey, item.helpTitle);
        if (item.random != null) {
            item.random.helpKey = item.randomKey;
            item.random.helpTitle = "Randomize";
            dice(row, item.random);
        }
        var controls = UiKit.rect("Controls", row);
        controls.anchorMin = new Vector2(grid ? 0f : titleShare, 0.5f);
        controls.anchorMax = new Vector2(1f, 0.5f);
        controls.pivot = new Vector2(0.5f, 0.5f);
        controls.offsetMin = new Vector2(grid ? titleWidth : 0f, -rowHeight * 0.5f);
        controls.offsetMax = new Vector2(-diceSize - entryGap, rowHeight * 0.5f);
        var fixedHolder = holder(controls, "Fixed", 0f, 1f);
        if (grid && item.wide) {
            fixedHolder.offsetMin = new Vector2(0f, -wideGrow);
            fixedHolder.offsetMax = new Vector2(0f, wideGrow);
        }
        var randomHolder = holder(controls, "Randomized", 0f, 1f);
        RectTransform subHolder = null;
        RectTransform extraHolder = null;
        place(fixedHolder, item.fixedEntries, item.helpKey, item.helpTitle);
        if (grid) {
            if (item.randomEntries.Length > 1) Controls.alignCaptions(randomHolder, item.randomEntries);
            place(randomHolder, item.randomEntries, item.randomKey, item.helpTitle);
            if (item.sub != null) subHolder = option(head, item.sub);
            if (item.extra != null) extraHolder = option(head, item.extra);
        }
        else {
            if (item.sub != null) {
                randomHolder.offsetMax = new Vector2(-pillWidth - entryGap, 0f);
                subHolder = UiKit.rect("Option", controls);
                subHolder.anchorMin = subHolder.anchorMax = subHolder.pivot = new Vector2(1f, 0.5f);
                subHolder.anchoredPosition = Vector2.zero;
                subHolder.sizeDelta = new Vector2(pillWidth, pillHeight);
                pill(subHolder, item.sub);
            }
            place(randomHolder, item.randomEntries, item.randomKey, item.helpTitle);
        }
        var shown = -1;
        refreshers.Add(() => {
            var value = on() ? 1 : 0;
            if (value == shown) return;
            shown = value;
            fixedHolder.gameObject.SetActive(value == 0);
            randomHolder.gameObject.SetActive(value == 1);
            if (subHolder != null) subHolder.gameObject.SetActive(value == 1);
            if (extraHolder != null) extraHolder.anchoredPosition = new Vector2(value == 1 && subHolder != null ? subHolder.sizeDelta.x + subGap : 0f, extraHolder.anchoredPosition.y);
            if (info != null) info.gameObject.SetActive(value == 1);
            if (!grid && info != null) title.rectTransform.anchorMin = new Vector2(0f, value == 1 ? infoShare : 0f);
        });
        if (grid && (info != null || under)) {
            var laid = -1;
            refreshers.Add(() => {
                var state = (on() ? 1 : 0) + (titlesSized ? 2 : 0);
                if (state == laid) return;
                laid = state;
                stackTitle(title, info, subHolder, extraHolder, on() || extraHolder != null);
            });
        }
        return rect;
    }

    private RectTransform option(RectTransform head, SettingsEntry entry) {
        var holder = UiKit.rect("Option", head);
        holder.anchorMin = holder.anchorMax = holder.pivot = Vector2.zero;
        holder.anchoredPosition = new Vector2(0f, titlePad);
        var label = pill(holder, entry);
        label.enableAutoSizing = false;
        label.fontSize = subFont;
        label.margin = Vector4.zero;
        holder.sizeDelta = new Vector2(Mathf.Min(titleWidth - 8f, label.GetPreferredValues(label.text).x + 24f), subHeight);
        return holder;
    }

    private static void stackTitle(TextMeshProUGUI title, TextMeshProUGUI info, RectTransform option, RectTransform extra, bool shown) {
        var rect = title.rectTransform;
        if (!shown) {
            rect.offsetMin = new Vector2(0f, titlePad);
            rect.offsetMax = new Vector2(-8f, -titlePad);
            return;
        }
        var width = rect.rect.width;
        var room = gridHeight - titlePad - subTop;
        var tall = width > 0f ? Mathf.Min(title.GetPreferredValues(title.text, width, 0f).y, room) : room;
        var bottom = (gridHeight - tall - subGap - subHeight) * 0.5f;
        rect.offsetMin = new Vector2(0f, bottom + subHeight + subGap);
        rect.offsetMax = new Vector2(-8f, -bottom);
        if (option != null) option.anchoredPosition = new Vector2(0f, bottom);
        if (extra != null) extra.anchoredPosition = new Vector2(extra.anchoredPosition.x, bottom);
        if (info == null) return;
        info.rectTransform.offsetMin = new Vector2(0f, bottom);
        info.rectTransform.offsetMax = new Vector2(-8f, bottom + subHeight);
    }

    private void sizeTitles() {
        if (titlesSized) return;
        var sizes = new float[titles.Count];
        var shared = titleMax;
        for (var i = 0; i < titles.Count; i++) {
            var width = titles[i].rectTransform.rect.width;
            if (width <= 0f) return;
            sizes[i] = fitted(titles[i], width, gridHeight - titlePad - (titleInfos[i] ? subTop : titlePad));
            if (sizes[i] >= titleFloor) shared = Mathf.Min(shared, sizes[i]);
        }
        for (var i = 0; i < titles.Count; i++) {
            titles[i].enableAutoSizing = false;
            titles[i].fontSize = Mathf.Min(shared, sizes[i]);
        }
        titlesSized = true;
    }

    private static float fitted(TextMeshProUGUI title, float width, float tall) {
        title.enableAutoSizing = false;
        var words = title.text.Split(' ');
        for (var size = titleMax; size > titleMin; size -= 1f) {
            title.fontSize = size;
            var longest = 0f;
            foreach (var word in words) {
                longest = Mathf.Max(longest, title.GetPreferredValues(word).x);
            }
            if (longest <= width && title.GetPreferredValues(title.text, width, 0f).y <= tall) return size;
        }
        return titleMin;
    }

    private void dice(RectTransform row, SettingsEntry entry) {
        var rect = UiKit.rect("Random", row);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(diceSize, diceSize);
        var face = UiKit.fill(rect, Color.white, 10);
        face.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = face;
        button.onClick.AddListener(() => {
            entry.set(entry.get() == 0 ? 1 : 0);
            UiKit.deselect();
        });
        var ring = UiKit.outline(rect, "Ring", Color.white, 10, 3);
        UiKit.stretch(ring.rectTransform, Vector2.zero, Vector2.one);
        var spots = new Vector2[] { new Vector2(-1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-1f, -1f), new Vector2(1f, -1f) };
        var pips = new Image[spots.Length];
        for (var i = 0; i < spots.Length; i++) {
            var pip = UiKit.rect("Pip", rect);
            pip.anchorMin = pip.anchorMax = pip.pivot = new Vector2(0.5f, 0.5f);
            pip.anchoredPosition = spots[i] * pipOffset;
            pip.sizeDelta = new Vector2(pipSize, pipSize);
            pips[i] = UiKit.fill(pip, Color.white, 4);
        }
        nav.add(rect, entry, null);
        hold(rect, entry);
        var shown = -1;
        refreshers.Add(() => {
            var value = entry.get() != 0 ? 1 : 0;
            if (value == shown) return;
            shown = value;
            var active = value == 1;
            soft(button, active ? UiKit.yellow : UiKit.track);
            ring.color = active ? UiKit.yellow : light;
            foreach (var pip in pips) {
                pip.color = active ? UiKit.dark : light;
            }
        });
    }

    private TextMeshProUGUI pill(RectTransform rect, SettingsEntry entry) {
        var face = UiKit.fill(rect, Color.white, 19);
        face.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = face;
        button.onClick.AddListener(() => {
            entry.set(entry.get() == 0 ? 1 : 0);
            UiKit.deselect();
        });
        var text = UiKit.label(rect, entry.label, 18f, Color.white, TextAlignmentOptions.Center);
        UiKit.stretch(text.rectTransform, Vector2.zero, Vector2.one);
        text.margin = new Vector4(10f, 0f, 10f, 0f);
        UiKit.fit(text, 10f, 18f);
        nav.add(rect, entry, null);
        hold(rect, entry);
        var shown = -1;
        refreshers.Add(() => {
            var value = entry.get() != 0 ? 1 : 0;
            if (value == shown) return;
            shown = value;
            soft(button, value == 1 ? UiKit.yellow : UiKit.track);
            text.color = value == 1 ? UiKit.dark : light;
        });
        return text;
    }

    public static void soft(Button button, Color normal) {
        var colors = button.colors;
        colors.normalColor = normal;
        colors.highlightedColor = Color.Lerp(normal, Color.white, 0.25f);
        colors.selectedColor = normal;
        colors.pressedColor = Color.Lerp(normal, Color.black, 0.15f);
        colors.colorMultiplier = 1f;
        button.colors = colors;
    }

    public RectTransform band(RectTransform parent, string name, SettingsEntry[] entries) {
        Image bandFill;
        var band = UiKit.frame(parent, name, UiKit.cardFill, 3f, out bandFill, 22, 19);
        var columns = entries.Length;
        for (var i = 0; i < entries.Length; i++) {
            var from = i / (float)columns;
            var cell = UiKit.rect(entries[i].label, band);
            cell.anchorMin = new Vector2(from, 0.5f);
            cell.anchorMax = new Vector2(from + 1f / columns, 0.5f);
            cell.pivot = new Vector2(0.5f, 0.5f);
            cell.offsetMin = new Vector2(left, -rowHeight * 0.5f);
            cell.offsetMax = new Vector2(0f, rowHeight * 0.5f);
            toggleRow(cell, entries[i]).enableWordWrapping = true;
        }
        return band;
    }

    public TextMeshProUGUI toggleRow(RectTransform row, SettingsEntry entry) {
        return toggleRow(row, entry, null);
    }

    public TextMeshProUGUI toggleRow(RectTransform row, SettingsEntry entry, Func<bool> enabled) {
        var area = UiKit.rect("Switch", row);
        area.anchorMin = area.anchorMax = area.pivot = new Vector2(0f, 0.5f);
        area.anchoredPosition = Vector2.zero;
        area.sizeDelta = new Vector2(switchWidth, rowHeight);
        refreshers.Add(Controls.build(area, entry));
        nav.add(row, entry, enabled);
        hold(area, entry);
        var label = UiKit.label(row, entry.label, 22f, Color.white, TextAlignmentOptions.MidlineLeft);
        UiKit.stretch(label.rectTransform, Vector2.zero, Vector2.one);
        label.rectTransform.offsetMin = new Vector2(switchWidth + 16f, 0f);
        label.rectTransform.offsetMax = new Vector2(-12f, 0f);
        UiKit.fit(label, 12f, 22f);
        return label;
    }

    private void place(RectTransform parent, SettingsEntry[] entries, string key, string title) {
        var count = entries.Length;
        for (var i = 0; i < count; i++) {
            var slot = holder(parent, "Slot", i / (float)count, (i + 1f) / count);
            slot.offsetMin = new Vector2(i == 0 ? 0f : entryGap * 0.5f, 0f);
            slot.offsetMax = new Vector2(i == count - 1 ? 0f : -entryGap * 0.5f, 0f);
            control(slot, entries[i], key, title);
        }
    }

    private void control(RectTransform slot, SettingsEntry entry, string key, string title) {
        entry.helpKey = key;
        entry.helpTitle = title;
        entry.inline = entry.kind == EntryKind.Track || entry.kind == EntryKind.Range;
        var area = UiKit.rect("Control", slot);
        UiKit.stretch(area, Vector2.zero, Vector2.one);
        refreshers.Add(Controls.build(area, entry));
        if (entry.kind == EntryKind.Range) ranges.Add(entry);
        nav.add(slot, entry, null);
        hold(area, entry);
    }

    private static RectTransform holder(RectTransform parent, string name, float from, float to) {
        var item = UiKit.rect(name, parent);
        UiKit.stretch(item, new Vector2(from, 0f), new Vector2(to, 1f));
        return item;
    }
}
