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
    private const float labelShare = 0.3f;
    private const float entryGap = 16f;
    private const float bandRow = 52f;
    private static readonly Color light = new Color(0.56f, 0.76f, 0.95f, 1f);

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
        rect.gameObject.AddComponent<CardFrame>();
        var on = new Func<bool>(() => item.random.get() == 1);
        var row = UiKit.rect("Row", rect);
        UiKit.stretch(row, Vector2.zero, Vector2.one);
        row.offsetMin = new Vector2(left, 0f);
        row.offsetMax = new Vector2(-right, 0f);
        var head = holder(row, "Title", 0f, titleShare);
        var title = UiKit.label(head, item.title, 24f, Color.white, TextAlignmentOptions.MidlineLeft);
        UiKit.stretch(title.rectTransform, Vector2.zero, Vector2.one);
        title.rectTransform.offsetMax = new Vector2(-8f, 0f);
        UiKit.fit(title, 12f, 24f);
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
        item.random.helpKey = item.randomKey;
        item.random.helpTitle = item.helpTitle;
        dice(row, item.random);
        var controls = UiKit.rect("Controls", row);
        controls.anchorMin = new Vector2(titleShare, 0.5f);
        controls.anchorMax = new Vector2(1f, 0.5f);
        controls.pivot = new Vector2(0.5f, 0.5f);
        controls.offsetMin = new Vector2(0f, -rowHeight * 0.5f);
        controls.offsetMax = new Vector2(-diceSize - entryGap, rowHeight * 0.5f);
        var fixedHolder = holder(controls, "Fixed", 0f, 1f);
        place(fixedHolder, 1f, item.fixedEntries, item.helpKey, item.helpTitle);
        var randomHolder = holder(controls, "Randomized", 0f, 1f);
        RectTransform subHolder = null;
        if (item.sub != null) {
            randomHolder.offsetMax = new Vector2(-pillWidth - entryGap, 0f);
            subHolder = UiKit.rect("Option", controls);
            subHolder.anchorMin = subHolder.anchorMax = subHolder.pivot = new Vector2(1f, 0.5f);
            subHolder.anchoredPosition = Vector2.zero;
            subHolder.sizeDelta = new Vector2(pillWidth, pillHeight);
            pill(subHolder, item.sub);
        }
        place(randomHolder, item.sub != null ? 0.75f : 1f, item.randomEntries, item.randomKey, item.helpTitle);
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
            UiKit.tint(button, active ? UiKit.yellow : UiKit.track);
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
            UiKit.tint(button, value == 1 ? UiKit.yellow : UiKit.track);
            text.color = value == 1 ? UiKit.dark : light;
        });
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
            UiKit.stretch(area, new Vector2(entry.inline ? entry.inlineSplit : 0f, 0f), Vector2.one);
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
}
