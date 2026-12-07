using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class Cards {
    public const float height = 104f;
    private const float rowHeight = 44f;
    private const float titleTop = 6f;
    private const float controlTop = 54f;
    private const float left = 20f;
    private const float right = 16f;
    private const float randomWidth = 210f;
    private const float switchWidth = 96f;
    private const float subShare = 0.36f;
    private const float labelShare = 0.28f;
    private const float entryGap = 16f;
    private const float bandRow = 52f;

    private readonly PadNav nav;
    private readonly List<Action> refreshers;
    private readonly List<SettingsEntry> ranges;

    public Cards(PadNav nav, List<Action> refreshers, List<SettingsEntry> ranges) {
        this.nav = nav;
        this.refreshers = refreshers;
        this.ranges = ranges;
    }

    public static float bandHeight(int count, int columns) {
        return (count + columns - 1) / columns * bandRow + 12f;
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

    public RectTransform card(RectTransform parent, SettingCard item) {
        Image cardFill;
        var rect = UiKit.frame(parent, item.title, UiKit.cardFill, 3f, out cardFill, 22, 19);
        var on = new Func<bool>(() => item.random.get() == 1);
        var head = line(rect, "Title", titleTop);
        var title = UiKit.label(head, item.title, 24f, Color.white, TextAlignmentOptions.MidlineLeft);
        UiKit.stretch(title.rectTransform, Vector2.zero, Vector2.one);
        title.rectTransform.offsetMax = new Vector2(-randomWidth, 0f);
        UiKit.fit(title, 12f, 24f);
        var randomRow = UiKit.rect("Random", head);
        randomRow.anchorMin = new Vector2(1f, 0f);
        randomRow.anchorMax = Vector2.one;
        randomRow.pivot = new Vector2(1f, 0.5f);
        randomRow.anchoredPosition = Vector2.zero;
        randomRow.sizeDelta = new Vector2(randomWidth - 12f, 0f);
        var randomLabel = UiKit.label(randomRow, "Random", 22f, Color.white, TextAlignmentOptions.MidlineRight);
        UiKit.stretch(randomLabel.rectTransform, Vector2.zero, Vector2.one);
        randomLabel.rectTransform.offsetMax = new Vector2(-switchWidth - 12f, 0f);
        UiKit.fit(randomLabel, 12f, 22f);
        var randomSwitch = UiKit.rect("Switch", randomRow);
        randomSwitch.anchorMin = randomSwitch.anchorMax = randomSwitch.pivot = new Vector2(1f, 0.5f);
        randomSwitch.anchoredPosition = Vector2.zero;
        randomSwitch.sizeDelta = new Vector2(switchWidth, rowHeight);
        item.random.helpKey = item.randomKey;
        item.random.helpTitle = item.helpTitle;
        refreshers.Add(Controls.build(randomSwitch, item.random));
        nav.add(randomRow, item.random, null);
        TextMeshProUGUI info = null;
        if (item.info != null) {
            info = UiKit.label(head, "", 22f, UiKit.yellow, TextAlignmentOptions.MidlineRight);
            UiKit.stretch(info.rectTransform, Vector2.zero, Vector2.one);
            info.rectTransform.offsetMax = new Vector2(-randomWidth - 8f, 0f);
            UiKit.fit(info, 12f, 22f);
            var shownText = "";
            refreshers.Add(() => {
                if (!on()) return;
                var text = item.info();
                if (text == shownText) return;
                shownText = text;
                info.text = text;
            });
        }
        var controls = line(rect, "Controls", controlTop);
        var fixedHolder = holder(controls, "Fixed", 0f, 1f);
        place(fixedHolder, 1f, item.fixedEntries, item.helpKey, item.helpTitle);
        var randomShare = item.sub != null ? 1f - subShare : 1f;
        var randomHolder = holder(controls, "Randomized", 0f, randomShare);
        place(randomHolder, randomShare, item.randomEntries, item.randomKey, item.helpTitle);
        RectTransform subHolder = null;
        if (item.sub != null) {
            subHolder = holder(controls, "Option", randomShare, 1f);
            subHolder.offsetMin = new Vector2(entryGap, 0f);
            toggleRow(subHolder, item.sub);
        }
        var shown = -1;
        refreshers.Add(() => {
            var value = on() ? 1 : 0;
            if (value == shown) return;
            shown = value;
            fixedHolder.gameObject.SetActive(value == 0);
            randomHolder.gameObject.SetActive(value == 1);
            if (subHolder != null) subHolder.gameObject.SetActive(value == 1);
            if (info != null) info.gameObject.SetActive(value == 1);
        });
        return rect;
    }

    public RectTransform band(RectTransform parent, string name, SettingsEntry[] entries, int columns) {
        Image bandFill;
        var band = UiKit.frame(parent, name, UiKit.cardFill, 3f, out bandFill, 22, 19);
        for (var i = 0; i < entries.Length; i++) {
            var from = (i % columns) / (float)columns;
            var cell = UiKit.rect(entries[i].label, band);
            cell.anchorMin = new Vector2(from, 1f);
            cell.anchorMax = new Vector2(from + 1f / columns, 1f);
            cell.pivot = new Vector2(0.5f, 1f);
            cell.offsetMin = new Vector2(left, -10f - i / columns * bandRow - rowHeight);
            cell.offsetMax = new Vector2(0f, -10f - i / columns * bandRow);
            toggleRow(cell, entries[i]);
        }
        return band;
    }

    public void toggleRow(RectTransform row, SettingsEntry entry) {
        toggleRow(row, entry, null);
    }

    public void toggleRow(RectTransform row, SettingsEntry entry, Func<bool> enabled) {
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
    }

    private void place(RectTransform parent, float share, SettingsEntry[] entries, string key, string title) {
        var count = entries.Length;
        for (var i = 0; i < count; i++) {
            var entry = entries[i];
            var slot = holder(parent, "Slot", i / (float)count, (i + 1f) / count);
            slot.offsetMin = new Vector2(i == 0 ? 0f : entryGap * 0.5f, 0f);
            slot.offsetMax = new Vector2(i == count - 1 ? 0f : -entryGap * 0.5f, 0f);
            entry.helpKey = key;
            entry.helpTitle = title;
            entry.inlineSplit = Mathf.Clamp(labelShare * count / share, 0.2f, 0.7f);
            if (entry.kind == EntryKind.Track || entry.kind == EntryKind.Range) {
                entry.inline = true;
                entry.arrow = 38f;
                entry.valueAlign = TextAlignmentOptions.MidlineLeft;
            }
            var area = UiKit.rect("Control", slot);
            UiKit.stretch(area, new Vector2(entry.inlineSplit, 0f), Vector2.one);
            refreshers.Add(Controls.build(area, entry));
            if (entry.kind == EntryKind.Range) ranges.Add(entry);
            nav.add(slot, entry, null);
        }
    }

    private static RectTransform holder(RectTransform parent, string name, float from, float to) {
        var item = UiKit.rect(name, parent);
        UiKit.stretch(item, new Vector2(from, 0f), new Vector2(to, 1f));
        return item;
    }

    private static RectTransform line(RectTransform parent, string name, float top) {
        var item = UiKit.rect(name, parent);
        item.anchorMin = new Vector2(0f, 1f);
        item.anchorMax = Vector2.one;
        item.pivot = new Vector2(0.5f, 1f);
        item.offsetMin = new Vector2(left, -top - rowHeight);
        item.offsetMax = new Vector2(-right, -top);
        return item;
    }
}
