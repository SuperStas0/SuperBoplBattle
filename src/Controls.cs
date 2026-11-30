using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SuperBoplBattle;

public static class Controls {
    public static Action build(RectTransform area, SettingsEntry entry) {
        if (entry.kind == EntryKind.Bars) return bars(area, entry);
        if (entry.kind == EntryKind.Toggle) return toggle(area, entry);
        if (entry.kind == EntryKind.Choice) return choice(area, entry);
        return stepper(area, entry);
    }

    private static Action bars(RectTransform area, SettingsEntry entry) {
        var count = entry.max;
        var track = UiKit.rect("Bars", area);
        track.anchorMin = Vector2.zero;
        track.anchorMax = new Vector2(0.84f, 1f);
        track.offsetMin = Vector2.zero;
        track.offsetMax = Vector2.zero;
        var hit = track.gameObject.AddComponent<Image>();
        hit.color = new Color(0f, 0f, 0f, 0f);
        var input = track.gameObject.AddComponent<BarsInput>();
        input.count = count;
        input.get = entry.get;
        input.set = entry.set;
        var images = new Image[count];
        for (var i = 0; i < count; i++) {
            var bar = UiKit.rect("Bar", track);
            bar.anchorMin = new Vector2(i / (float)count, 0f);
            bar.anchorMax = new Vector2((i + 1) / (float)count, 0.4f + 0.6f * (i + 1) / count);
            bar.offsetMin = new Vector2(2f, 0f);
            bar.offsetMax = new Vector2(-2f, 0f);
            images[i] = UiKit.fill(bar, UiKit.track);
        }
        var number = UiKit.label(area, "", 24f, Color.white, TextAlignmentOptions.MidlineRight);
        number.rectTransform.anchorMin = new Vector2(0.86f, 0f);
        number.rectTransform.anchorMax = Vector2.one;
        number.rectTransform.offsetMin = Vector2.zero;
        number.rectTransform.offsetMax = Vector2.zero;
        UiKit.fit(number, 14f, 24f);
        var shown = -1;
        return () => {
            var value = Mathf.Clamp(entry.get(), 0, count);
            if (value == shown) return;
            shown = value;
            for (var i = 0; i < count; i++) {
                images[i].color = i < value ? UiKit.yellow : UiKit.track;
            }
            number.text = value.ToString();
        };
    }

    private static Action toggle(RectTransform area, SettingsEntry entry) {
        Image fill;
        var outer = UiKit.frame(area, "Switch", UiKit.track, 4f, out fill);
        outer.anchorMin = outer.anchorMax = outer.pivot = new Vector2(0f, 0.5f);
        outer.anchoredPosition = Vector2.zero;
        outer.sizeDelta = new Vector2(96f, 44f);
        var outline = outer.GetComponent<Image>();
        outline.color = Color.white;
        var button = outer.gameObject.AddComponent<Button>();
        button.targetGraphic = outline;
        UiKit.tint(button, UiKit.border);
        button.onClick.AddListener(() => {
            entry.set(entry.get() == 0 ? 1 : 0);
            UiKit.deselect();
        });
        var text = UiKit.label(fill.transform, "", 20f, Color.white, TextAlignmentOptions.MidlineLeft);
        UiKit.stretch(text.rectTransform, Vector2.zero, Vector2.one);
        text.margin = new Vector4(14f, 0f, 14f, 0f);
        var knob = UiKit.rect("Knob", outer);
        knob.sizeDelta = new Vector2(28f, 28f);
        UiKit.fill(knob, Color.white);
        var shown = -1;
        return () => {
            var value = entry.get() != 0 ? 1 : 0;
            if (value == shown) return;
            shown = value;
            var on = value == 1;
            fill.color = on ? UiKit.green : UiKit.track;
            text.text = on ? "ON" : "OFF";
            text.alignment = on ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.MidlineRight;
            knob.anchorMin = knob.anchorMax = knob.pivot = new Vector2(on ? 1f : 0f, 0.5f);
            knob.anchoredPosition = new Vector2(on ? -8f : 8f, 0f);
        };
    }

    private static Action choice(RectTransform area, SettingsEntry entry) {
        var count = entry.names.Length;
        var buttons = new Button[count];
        for (var i = 0; i < count; i++) {
            var index = i;
            var chip = UiKit.button(area, entry.names[i], entry.names[i], 20f, () => entry.set(index));
            chip.anchorMin = new Vector2(i / (float)count, 0f);
            chip.anchorMax = new Vector2((i + 1) / (float)count, 1f);
            chip.offsetMin = new Vector2(i == 0 ? 0f : 3f, 0f);
            chip.offsetMax = new Vector2(i == count - 1 ? 0f : -3f, 0f);
            var chipText = chip.GetComponentInChildren<TextMeshProUGUI>();
            chipText.margin = new Vector4(4f, 0f, 4f, 0f);
            UiKit.fit(chipText, 10f, 18f);
            buttons[i] = chip.GetComponent<Button>();
        }
        var shown = -1;
        return () => {
            var value = Mathf.Clamp(entry.get(), 0, count - 1);
            if (value == shown) return;
            shown = value;
            for (var i = 0; i < count; i++) {
                UiKit.tint(buttons[i], i == value ? UiKit.yellow : UiKit.pillFill);
            }
        };
    }

    private static Action stepper(RectTransform area, SettingsEntry entry) {
        var count = entry.names.Length;
        var current = new Func<int>(() => Mathf.Clamp(entry.get(), 0, count - 1));
        var previous = UiKit.button(area, "Previous", "<", 28f, () => entry.set((current() + count - 1) % count));
        previous.anchorMin = Vector2.zero;
        previous.anchorMax = new Vector2(0f, 1f);
        previous.offsetMin = Vector2.zero;
        previous.offsetMax = new Vector2(44f, 0f);
        var next = UiKit.button(area, "Next", ">", 28f, () => entry.set((current() + 1) % count));
        next.anchorMin = new Vector2(1f, 0f);
        next.anchorMax = Vector2.one;
        next.offsetMin = new Vector2(-44f, 0f);
        next.offsetMax = Vector2.zero;
        Image fill;
        var pill = UiKit.frame(area, "Value", UiKit.pillFill, 5f, out fill);
        pill.anchorMin = Vector2.zero;
        pill.anchorMax = Vector2.one;
        pill.offsetMin = new Vector2(50f, 0f);
        pill.offsetMax = new Vector2(-50f, 0f);
        var text = UiKit.label(fill.transform, "", 22f, UiKit.dark, TextAlignmentOptions.Center);
        UiKit.stretch(text.rectTransform, Vector2.zero, Vector2.one);
        text.margin = new Vector4(6f, 0f, 6f, 0f);
        UiKit.fit(text, 10f, 22f);
        return () => {
            text.text = entry.names[current()];
        };
    }
}
