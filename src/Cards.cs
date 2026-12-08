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
    private const float rowHeight = 44f;
    private const float lineHeight = 40f;
    private const float lineStep = 46f;
    private const float stackedHeight = 104f;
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
    private const float bandRow = 48f;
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

    public static float heightOf(bool stacked) {
        return stacked ? stackedHeight : height;
    }

    private static int rowsOf(SettingCard item, bool stacked) {
        if (!stacked) return 1;
        var random = item.randomEntries.Length + (item.sub != null ? 1 : 0);
        return Mathf.Max(1, Mathf.Max(item.fixedEntries.Length, random));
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

    public RectTransform card(RectTransform parent, SettingCard item, bool stacked) {
        var rows = rowsOf(item, stacked);
        Image cardFill;
        var rect = UiKit.frame(parent, item.title, UiKit.cardFill, 3f, out cardFill, 22, 19);
        rect.gameObject.AddComponent<CardFrame>();
        var on = new Func<bool>(() => item.random != null && item.random.get() == 1);
        var row = UiKit.rect("Row", rect);
        UiKit.stretch(row, Vector2.zero, Vector2.one);
        row.offsetMin = new Vector2(left, 0f);
        row.offsetMax = new Vector2(-right, 0f);
        var head = holder(row, "Title", 0f, titleShare);
        if (stacked) {
            head.anchorMin = new Vector2(0f, 0.5f);
            head.anchorMax = new Vector2(titleShare, 0.5f);
            head.offsetMin = new Vector2(0f, -height * 0.5f);
            head.offsetMax = new Vector2(0f, height * 0.5f);
        }
        var title = UiKit.label(head, item.title, 24f, Color.white, TextAlignmentOptions.MidlineLeft);
        UiKit.stretch(title.rectTransform, Vector2.zero, Vector2.one);
        title.rectTransform.offsetMax = new Vector2(-8f, 0f);
        UiKit.fit(title, titleMin, titleMax);
        if (stacked) {
            title.enableWordWrapping = true;
            titles.Add(title);
            titleInfos.Add(item.info != null);
            if (titles.Count == 1) refreshers.Add(sizeTitles);
        }
        TextMeshProUGUI info = null;
        if (item.info != null) {
            info = UiKit.label(head, "", 18f, UiKit.yellow, TextAlignmentOptions.MidlineLeft);
            UiKit.stretch(info.rectTransform, Vector2.zero, new Vector2(1f, infoShare));
            info.rectTransform.offsetMax = new Vector2(-8f, 0f);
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
        controls.anchorMin = new Vector2(titleShare, 0.5f);
        controls.anchorMax = new Vector2(1f, 0.5f);
        controls.pivot = new Vector2(0.5f, 0.5f);
        var span = rows > 1 ? lineHeight + (rows - 1) * lineStep : rowHeight;
        controls.offsetMin = new Vector2(0f, -span * 0.5f);
        controls.offsetMax = new Vector2(-diceSize - entryGap, span * 0.5f);
        var fixedHolder = holder(controls, "Fixed", 0f, 1f);
        var randomHolder = holder(controls, "Randomized", 0f, 1f);
        RectTransform subHolder = null;
        if (rows > 1) {
            stack(fixedHolder, item.fixedEntries, item.fixedEntries.Length, item.helpKey, item.helpTitle);
            stack(randomHolder, item.randomEntries, item.randomEntries.Length + (item.sub != null ? 1 : 0), item.randomKey, item.helpTitle);
            if (item.sub != null) {
                subHolder = line(controls, item.randomEntries.Length, item.randomEntries.Length + 1);
                var option = UiKit.rect("Option", subHolder);
                option.anchorMin = option.anchorMax = option.pivot = new Vector2(1f, 0.5f);
                option.anchoredPosition = Vector2.zero;
                option.sizeDelta = new Vector2(pillWidth, pillHeight);
                pill(option, item.sub);
            }
        }
        else {
            place(fixedHolder, item.fixedEntries, item.helpKey, item.helpTitle);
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
            if (info == null) return;
            info.gameObject.SetActive(value == 1);
            title.rectTransform.anchorMin = new Vector2(0f, value == 1 ? infoShare : 0f);
        });
        return rect;
    }

    private void sizeTitles() {
        if (titlesSized) return;
        var sizes = new float[titles.Count];
        var shared = titleMax;
        for (var i = 0; i < titles.Count; i++) {
            var width = titles[i].rectTransform.rect.width;
            if (width <= 0f) return;
            sizes[i] = fitted(titles[i], width, titleInfos[i] ? height * (1f - infoShare) : height);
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

    private void pill(RectTransform rect, SettingsEntry entry) {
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
        var shown = -1;
        refreshers.Add(() => {
            var value = entry.get() != 0 ? 1 : 0;
            if (value == shown) return;
            shown = value;
            soft(button, value == 1 ? UiKit.yellow : UiKit.track);
            text.color = value == 1 ? UiKit.dark : light;
        });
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

    public RectTransform band(RectTransform parent, string name, SettingsEntry[] entries, int columns) {
        Image bandFill;
        var band = UiKit.frame(parent, name, UiKit.cardFill, 3f, out bandFill, 22, 19);
        var rows = (entries.Length + columns - 1) / columns;
        for (var i = 0; i < entries.Length; i++) {
            var from = (i % columns) / (float)columns;
            var center = ((rows - 1) * 0.5f - i / columns) * bandRow;
            var cell = UiKit.rect(entries[i].label, band);
            cell.anchorMin = new Vector2(from, 0.5f);
            cell.anchorMax = new Vector2(from + 1f / columns, 0.5f);
            cell.pivot = new Vector2(0.5f, 0.5f);
            cell.offsetMin = new Vector2(left, center - rowHeight * 0.5f);
            cell.offsetMax = new Vector2(0f, center + rowHeight * 0.5f);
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

    private void stack(RectTransform parent, SettingsEntry[] entries, int count, string key, string title) {
        if (entries.Length > 1) Controls.alignCaptions(parent, entries);
        for (var i = 0; i < entries.Length; i++) {
            control(line(parent, i, count), entries[i], key, title);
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
    }

    private static RectTransform line(RectTransform parent, int index, int count) {
        var item = UiKit.rect("Line", parent);
        item.anchorMin = new Vector2(0f, 0.5f);
        item.anchorMax = new Vector2(1f, 0.5f);
        item.pivot = new Vector2(0.5f, 1f);
        item.anchoredPosition = new Vector2(0f, (lineHeight + (count - 1) * lineStep) * 0.5f - index * lineStep);
        item.sizeDelta = new Vector2(0f, lineHeight);
        return item;
    }

    private static RectTransform holder(RectTransform parent, string name, float from, float to) {
        var item = UiKit.rect(name, parent);
        UiKit.stretch(item, new Vector2(from, 0f), new Vector2(to, 1f));
        return item;
    }
}
