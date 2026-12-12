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
        if (entry.kind == EntryKind.Track) return track(area, entry);
        if (entry.kind == EntryKind.Range) return range(area, entry);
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
        entry.parts = new RectTransform[count];
        for (var i = 0; i < count; i++) {
            var index = i;
            var chip = UiKit.button(area, entry.names[i], entry.names[i], 20f, () => entry.set(index));
            chip.anchorMin = new Vector2(i / (float)count, 0f);
            chip.anchorMax = new Vector2((i + 1) / (float)count, 1f);
            chip.offsetMin = new Vector2(i == 0 ? 0f : 3f, 0f);
            chip.offsetMax = new Vector2(i == count - 1 ? 0f : -3f, 0f);
            var chipText = chip.GetComponentInChildren<TextMeshProUGUI>();
            chipText.margin = new Vector4(4f, 0f, 4f, 0f);
            UiKit.fit(chipText, 10f, entry.large ? largeFont : 18f);
            buttons[i] = chip.GetComponent<Button>();
            entry.parts[i] = chip;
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
        entry.parts = new RectTransform[] { previous, next };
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

    private const float knobSize = 34f;
    private const float travelInset = knobSize * 0.5f;
    private const float railBorder = 3f;
    private const float railInner = 6f;
    private const float activeScale = 1.3f;
    private const float boxHeight = 36f;
    private const float boxGap = 10f;
    private const float boxPad = 12f;
    private const float boxFont = 20f;
    private const float largeFont = 26f;
    private const float captionFont = 18f;
    private const float minimumBox = 64f;

    private static RectTransform lane(RectTransform area, float left, float right, out RectTransform travel) {
        var lane = UiKit.rect("Lane", area);
        UiKit.stretch(lane, Vector2.zero, Vector2.one);
        lane.offsetMin = new Vector2(left, 0f);
        lane.offsetMax = new Vector2(-right, 0f);
        lane.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
        Image railFill;
        var rail = UiKit.frame(lane, "Rail", UiKit.track, railBorder, out railFill, 10, 8);
        rail.GetComponent<Image>().raycastTarget = false;
        rail.anchorMin = new Vector2(0f, 0.5f);
        rail.anchorMax = new Vector2(1f, 0.5f);
        rail.offsetMin = new Vector2(0f, -10f);
        rail.offsetMax = new Vector2(0f, 10f);
        travel = UiKit.rect("Travel", lane);
        UiKit.stretch(travel, Vector2.zero, Vector2.one);
        travel.offsetMin = new Vector2(travelInset, 0f);
        travel.offsetMax = new Vector2(-travelInset, 0f);
        return lane;
    }

    private static RectTransform bar(RectTransform travel) {
        var fill = UiKit.rect("Fill", travel);
        UiKit.fill(fill, UiKit.yellow, 5);
        return fill;
    }

    private static void ticks(RectTransform travel, int[] marks, int count) {
        if (marks == null) return;
        for (var i = 0; i < marks.Length; i++) {
            Image inner;
            var tick = UiKit.frame(travel, "Default", Color.white, 2f, out inner, 8, 6);
            tick.GetComponent<Image>().raycastTarget = false;
            var at = marks[i] / (float)(count - 1);
            tick.anchorMin = tick.anchorMax = new Vector2(at, 0.5f);
            tick.pivot = new Vector2(0.5f, 0.5f);
            tick.anchoredPosition = Vector2.zero;
            tick.sizeDelta = new Vector2(8f, 30f);
        }
    }

    private static bool marked(int[] marks, float at) {
        if (marks == null) return false;
        foreach (var mark in marks) {
            if (Mathf.Abs(at - mark) < 0.001f) return true;
        }
        return false;
    }

    private static RectTransform knob(RectTransform travel, out Image inner) {
        var knob = UiKit.frame(travel, "Knob", Color.white, 4f, out inner, 24, 24);
        knob.GetComponent<Image>().raycastTarget = false;
        knob.sizeDelta = new Vector2(knobSize, knobSize);
        return knob;
    }

    private static void place(RectTransform knob, float fraction) {
        knob.anchorMin = knob.anchorMax = new Vector2(fraction, 0.5f);
        knob.pivot = new Vector2(0.5f, 0.5f);
        knob.anchoredPosition = Vector2.zero;
    }

    private static TextMeshProUGUI valueLabel(RectTransform area, SettingsEntry entry) {
        var value = UiKit.label(area.parent, "", 22f, UiKit.yellow, entry.valueAlign);
        value.rectTransform.anchorMin = new Vector2(entry.valueMin, 1f);
        value.rectTransform.anchorMax = new Vector2(1f, 1f);
        value.rectTransform.pivot = new Vector2(0.5f, 1f);
        value.rectTransform.anchoredPosition = Vector2.zero;
        value.rectTransform.sizeDelta = new Vector2(0f, 32f);
        UiKit.fit(value, 12f, 22f);
        return value;
    }

    private static void rangeLabels(RectTransform area, SettingsEntry entry, out TextMeshProUGUI left, out TextMeshProUGUI right) {
        var holder = UiKit.rect("Values", area.parent);
        holder.anchorMin = new Vector2(entry.valueMin, 1f);
        holder.anchorMax = new Vector2(1f, 1f);
        holder.pivot = new Vector2(0.5f, 1f);
        holder.anchoredPosition = Vector2.zero;
        holder.sizeDelta = new Vector2(0f, 32f);
        left = UiKit.label(holder, "", 22f, UiKit.yellow, TextAlignmentOptions.MidlineRight);
        UiKit.stretch(left.rectTransform, Vector2.zero, new Vector2(0.5f, 1f));
        left.rectTransform.offsetMax = new Vector2(-14f, 0f);
        UiKit.fit(left, 12f, 22f);
        var dash = UiKit.label(holder, "-", 22f, UiKit.yellow, TextAlignmentOptions.Center);
        dash.rectTransform.anchorMin = dash.rectTransform.anchorMax = dash.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        dash.rectTransform.anchoredPosition = Vector2.zero;
        dash.rectTransform.sizeDelta = new Vector2(28f, 32f);
        right = UiKit.label(holder, "", 22f, UiKit.yellow, TextAlignmentOptions.MidlineLeft);
        UiKit.stretch(right.rectTransform, new Vector2(0.5f, 0f), Vector2.one);
        right.rectTransform.offsetMin = new Vector2(14f, 0f);
        UiKit.fit(right, 12f, 22f);
    }

    private static TextMeshProUGUI box(RectTransform area, SettingsEntry entry, float side) {
        var value = UiKit.label(area, "", boxFont, Color.white, TextAlignmentOptions.Center);
        var width = minimumBox;
        if (entry.names != null) {
            foreach (var name in entry.names) {
                width = Mathf.Max(width, value.GetPreferredValues(name).x + 2f * boxPad);
            }
        }
        var rect = value.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(side, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(width, boxHeight);
        value.margin = new Vector4(boxPad * 0.5f, 0f, boxPad * 0.5f, 0f);
        UiKit.fit(value, 12f, boxFont);
        return value;
    }

    private static string captionOf(SettingsEntry entry) {
        return entry.prefix.Trim().TrimEnd(':');
    }

    public static void alignCaptions(RectTransform parent, SettingsEntry[] entries) {
        var probe = UiKit.label(parent, "", captionFont, Color.white, TextAlignmentOptions.MidlineLeft);
        var width = 0f;
        foreach (var entry in entries) {
            var text = captionOf(entry);
            if (text.Length > 0) width = Mathf.Max(width, probe.GetPreferredValues(text).x);
        }
        UnityEngine.Object.DestroyImmediate(probe.gameObject);
        foreach (var entry in entries) {
            entry.captionWidth = width;
        }
    }

    private static float caption(RectTransform area, SettingsEntry entry) {
        var text = captionOf(entry);
        if (text.Length == 0) return 0f;
        var label = UiKit.label(area, text, captionFont, Color.white, TextAlignmentOptions.MidlineLeft);
        var width = Mathf.Max(label.GetPreferredValues(text).x, entry.captionWidth);
        var rect = label.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(width, boxHeight);
        return width + boxGap;
    }

    private static void editable(TextMeshProUGUI label, SettingsEntry entry, Func<bool> high) {
        label.raycastTarget = true;
        var click = label.gameObject.AddComponent<ValueClick>();
        click.label = label;
        click.box = ValueBox.attach(label, entry.inline);
        click.reset = () => entry.restore(high != null && high());
        click.press = () => {
            var useHigh = high != null && high();
            var current = useHigh ? entry.valueHigh() : entry.value();
            ValueField.open(label, entry.format(current), text => {
                var parsed = entry.parse(text);
                if (!parsed.HasValue) return;
                if (useHigh) entry.storeHigh(parsed.Value);
                else entry.store(parsed.Value);
                Persist.dirty = true;
            });
        };
    }

    private static Action track(RectTransform area, SettingsEntry entry) {
        var count = entry.max + 1;
        TextMeshProUGUI value = null;
        var left = entry.arrow + 8f;
        var right = left;
        if (entry.inline) {
            value = box(area, entry, 1f);
            left = caption(area, entry);
            right = value.rectTransform.sizeDelta.x + boxGap;
        }
        else {
            var previous = UiKit.repeatButton(area, "Previous", "<", 28f, () => entry.set(Mathf.Clamp(entry.get() - 1, 0, entry.max)));
            previous.anchorMin = previous.anchorMax = previous.pivot = new Vector2(0f, 0.5f);
            previous.anchoredPosition = Vector2.zero;
            previous.sizeDelta = new Vector2(entry.arrow, entry.arrow);
            var next = UiKit.repeatButton(area, "Next", ">", 28f, () => entry.set(Mathf.Clamp(entry.get() + 1, 0, entry.max)));
            next.anchorMin = next.anchorMax = next.pivot = new Vector2(1f, 0.5f);
            next.anchoredPosition = Vector2.zero;
            next.sizeDelta = new Vector2(entry.arrow, entry.arrow);
        }
        RectTransform travel;
        var lane = Controls.lane(area, left, right, out travel);
        var input = lane.gameObject.AddComponent<TrackInput>();
        input.count = count;
        input.inset = travelInset;
        input.get = entry.get;
        input.set = entry.set;
        input.reset = () => entry.restore(false);
        var fill = bar(travel);
        var marks = entry.mark >= 0 ? new int[] { entry.mark } : null;
        ticks(travel, marks, count);
        Image knobFill;
        var knob = Controls.knob(travel, out knobFill);
        if (value == null) value = valueLabel(area, entry);
        editable(value, entry, null);
        var shown = double.NaN;
        return () => {
            var number = entry.value();
            if (number == shown) return;
            shown = number;
            var at = entry.position(number);
            var fraction = at / (count - 1);
            fill.anchorMin = new Vector2(0f, 0.5f);
            fill.anchorMax = new Vector2(fraction, 0.5f);
            fill.offsetMin = new Vector2(-travelInset + railBorder, -railInner);
            fill.offsetMax = new Vector2(0f, railInner);
            place(knob, fraction);
            knobFill.color = marked(marks, at) ? UiKit.yellow : Color.white;
            value.text = (entry.inline ? "" : entry.prefix) + entry.format(number);
        };
    }

    private static Action range(RectTransform area, SettingsEntry entry) {
        var count = entry.max + 1;
        TextMeshProUGUI left = null;
        TextMeshProUGUI right = null;
        var leftMargin = 0f;
        var rightMargin = 0f;
        if (entry.inline) {
            left = box(area, entry, 0f);
            right = box(area, entry, 1f);
            leftMargin = left.rectTransform.sizeDelta.x + boxGap;
            rightMargin = right.rectTransform.sizeDelta.x + boxGap;
        }
        RectTransform travel;
        var lane = Controls.lane(area, leftMargin, rightMargin, out travel);
        var input = lane.gameObject.AddComponent<RangeInput>();
        input.count = count;
        input.inset = travelInset;
        input.getLow = entry.get;
        input.getHigh = entry.getHigh;
        input.setLow = entry.set;
        input.setHigh = entry.setHigh;
        input.release = entry.normalize;
        input.reset = entry.restoreAll;
        var fill = bar(travel);
        ticks(travel, entry.marks, count);
        Image lowFill;
        Image highFill;
        var low = Controls.knob(travel, out lowFill);
        var high = Controls.knob(travel, out highFill);
        if (left == null) rangeLabels(area, entry, out left, out right);
        editable(left, entry, null);
        editable(right, entry, () => true);
        var shownFirst = double.NaN;
        var shownSecond = double.NaN;
        var shownState = -1;
        return () => {
            var first = entry.value();
            var second = entry.valueHigh();
            var swapped = entry.swapped;
            var state = (entry.focused ? 1 : 0) + (entry.highActive ? 2 : 0) + (swapped ? 4 : 0);
            if (first == shownFirst && second == shownSecond && state == shownState) return;
            shownFirst = first;
            shownSecond = second;
            shownState = state;
            low.localScale = entry.focused && entry.highActive == swapped ? Vector3.one * activeScale : Vector3.one;
            high.localScale = entry.focused && entry.highActive != swapped ? Vector3.one * activeScale : Vector3.one;
            var atFirst = entry.position(first);
            var atSecond = entry.position(second);
            var fractionFirst = atFirst / (count - 1);
            var fractionSecond = atSecond / (count - 1);
            fill.anchorMin = new Vector2(Mathf.Min(fractionFirst, fractionSecond), 0.5f);
            fill.anchorMax = new Vector2(Mathf.Max(fractionFirst, fractionSecond), 0.5f);
            fill.offsetMin = new Vector2(0f, -railInner);
            fill.offsetMax = new Vector2(0f, railInner);
            place(low, fractionFirst);
            place(high, fractionSecond);
            lowFill.color = marked(entry.marks, atFirst) ? UiKit.yellow : Color.white;
            highFill.color = marked(entry.marks, atSecond) ? UiKit.yellow : Color.white;
            left.text = entry.format(first);
            right.text = entry.format(second);
        };
    }
}
