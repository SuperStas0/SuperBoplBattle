using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class Focus {
    public RectTransform rect;
    public SettingsEntry entry;
    public Action press;
    public Action alternate;
    public Func<bool> enabled;
    public Func<string> reason;
    public RectTransform hover;
    public string key;
    public string title;
    public string caption;
}

public class PadNav {
    private const float padding = 8f;
    private const float minAlong = 6f;
    private const float threshold = 0.5f;
    private const float tolerance = 2f;
    private const float cardSpan = 50f;

    public int chapters = 3;
    public bool cards;
    public bool loose;
    public RectTransform area;
    public RectTransform modal;
    public int moves;

    private readonly List<Focus> items = new List<Focus>();
    private readonly List<Focus> hovers = new List<Focus>();
    private readonly Repeater moveRepeat = new Repeater(0.4f, 0.14f);
    private readonly Repeater adjustRepeat = new Repeater(0.4f, 0.07f);
    private readonly Vector3[] corners = new Vector3[4];
    private RectTransform ring;
    private Focus current;
    private bool used;
    private bool suppress;
    private int heldKey;
    private float rememberedY;
    private float rememberedX;

    public Focus focus {
        get {
            return current;
        }
    }

    public Focus at(Vector2 point) {
        foreach (var item in items) {
            if (valid(item) && under(item, point)) return item;
        }
        foreach (var item in items) {
            if (item.reason != null && visible(item) && under(item, point)) return item;
        }
        foreach (var item in hovers) {
            if (visible(item) && under(item, point)) return item;
        }
        return null;
    }

    private static bool under(Focus item, Vector2 point) {
        var clip = item.rect.GetComponentInParent<RectMask2D>();
        if (clip != null && !RectTransformUtility.RectangleContainsScreenPoint(clip.rectTransform, point, null)) return false;
        return RectTransformUtility.RectangleContainsScreenPoint(item.hover != null ? item.hover : item.rect, point, null);
    }

    public void add(RectTransform rect, SettingsEntry entry, Func<bool> enabled) {
        if (entry.parts != null && entry.parts.Length > 0) {
            for (var i = 0; i < entry.parts.Length; i++) {
                var index = i;
                var part = new Focus();
                part.rect = entry.parts[i];
                part.hover = rect;
                part.key = entry.helpKey ?? entry.label;
                part.title = entry.helpTitle ?? entry.label;
                part.enabled = guard(entry, enabled);
                part.reason = reasonOf(entry);
                if (entry.kind == EntryKind.Choice) part.press = () => entry.set(index);
                else part.press = () => step(entry, index == 0 ? -1 : 1);
                items.Add(part);
            }
            return;
        }
        var item = new Focus();
        item.rect = rect;
        item.entry = entry;
        item.key = entry.helpKey ?? entry.label;
        item.title = entry.helpTitle ?? entry.label;
        item.enabled = guard(entry, enabled);
        item.reason = reasonOf(entry);
        items.Add(item);
    }

    private static Func<bool> guard(SettingsEntry entry, Func<bool> enabled) {
        if (entry.moddedOnly) return () => !OnlineSync.vanilla && !(entry.synced && OnlineSync.following) && (enabled == null || enabled());
        if (entry.synced) return () => !OnlineSync.following && (enabled == null || enabled());
        return enabled;
    }

    public void addHover(RectTransform rect, string key, string title) {
        var item = new Focus();
        item.rect = rect;
        item.key = key;
        item.title = title;
        hovers.Add(item);
    }

    private static Func<string> reasonOf(SettingsEntry entry) {
        var text = entry.reason;
        if (entry.moddedOnly) return () => OnlineSync.vanilla ? OnlineSync.vanillaReason : entry.synced && OnlineSync.following ? OnlineSync.hostReason : text;
        if (entry.synced) return () => OnlineSync.following ? OnlineSync.hostReason : text;
        if (text == null) return null;
        return () => text;
    }

    public void addButton(RectTransform rect, Action press) {
        addButton(rect, press, null, null, null);
    }

    public void addButton(RectTransform rect, Action press, string key, string caption, Func<bool> enabled) {
        addButton(rect, press, key, caption, enabled, null);
    }

    public Focus addButton(RectTransform rect, Action press, string key, string caption, Func<bool> enabled, Func<string> reason) {
        var item = new Focus();
        item.reason = reason;
        item.rect = rect;
        item.press = press;
        item.key = key;
        item.caption = caption;
        item.enabled = enabled;
        items.Add(item);
        return item;
    }

    public void build(RectTransform parent) {
        ring = UiKit.outline(parent, "Focus", UiKit.hover, 18, 4).rectTransform;
        ring.anchorMin = ring.anchorMax = ring.pivot = new Vector2(0.5f, 0.5f);
        ring.gameObject.SetActive(false);
    }

    public void reset() {
        release();
        current = null;
        suppress = false;
        moveRepeat.reset();
        adjustRepeat.reset();
        if (ring != null) ring.gameObject.SetActive(false);
    }

    public void clear() {
        used = false;
        reset();
    }

    private void release() {
        if (current == null || current.entry == null) return;
        current.entry.focused = false;
        current.entry.highActive = false;
    }

    public static int readKey() {
        foreach (var pad in Gamepad.all) {
            var value = pad.dpad.ReadValue();
            if (value.sqrMagnitude < 0.01f) value = pad.leftStick.ReadValue();
            var x = Mathf.Abs(value.x);
            var y = Mathf.Abs(value.y);
            if (Mathf.Max(x, y) < threshold) continue;
            if (x > y) return value.x > 0f ? 2 : 1;
            return value.y > 0f ? 3 : 4;
        }
        return 0;
    }

    public void update() {
        var key = readKey();
        var hold = false;
        var confirm = false;
        var alternate = false;
        foreach (var pad in Gamepad.all) {
            hold |= pad.buttonSouth.isPressed;
            confirm |= pad.buttonSouth.wasPressedThisFrame;
            alternate |= pad.buttonWest.wasPressedThisFrame;
        }
        if (key != heldKey) {
            heldKey = key;
            moveRepeat.reset();
            adjustRepeat.reset();
        }
        if (key == 0) suppress = false;
        if (current != null && !valid(current)) reset();
        if (current == null) {
            if (!used && key == 0 && !confirm) return;
            var first = pickFirst();
            if (first == null) return;
            used = true;
            mark(first);
            rememberedY = centerY(first);
            rememberedX = centerX(first);
            suppress = key != 0;
            place();
            return;
        }
        var dx = key == 2 ? 1 : key == 1 ? -1 : 0;
        var dy = key == 3 ? 1 : key == 4 ? -1 : 0;
        var adjusting = hold && slider(current);
        if (hold && key != 0) suppress = true;
        if (adjustRepeat.step(adjusting && dx != 0)) adjust(current.entry, dx);
        if (moveRepeat.step(!hold && !suppress && key != 0)) move(dx, dy);
        if (confirm && current != null) press(current);
        if (alternate && current != null && current.alternate != null && valid(current)) current.alternate();
        if (current != null) place();
    }

    private bool valid(Focus item) {
        return visible(item) && (item.enabled == null || item.enabled());
    }

    private bool visible(Focus item) {
        return item.rect != null && item.rect.gameObject.activeInHierarchy && (modal == null || item.rect.IsChildOf(modal));
    }

    private static bool slider(Focus item) {
        return item.entry != null && (item.entry.kind == EntryKind.Bars || item.entry.kind == EntryKind.Track || item.entry.kind == EntryKind.Range);
    }

    private void select(Focus target) {
        if (target == null || target == current) return;
        release();
        mark(target);
        AudioManager.Get().Play("navigateMenu");
    }

    private void mark(Focus target) {
        current = target;
        moves++;
        if (target.entry != null) target.entry.focused = true;
        ring.gameObject.SetActive(true);
    }

    private void move(int dx, int dy) {
        var entry = current.entry;
        if (entry != null && entry.kind == EntryKind.Range && dy == 0) {
            if (dx > 0 && !entry.highActive) {
                entry.highActive = true;
                AudioManager.Get().Play("navigateMenu");
                return;
            }
            if (dx < 0 && entry.highActive) {
                entry.highActive = false;
                AudioManager.Get().Play("navigateMenu");
                return;
            }
        }
        var target = dy != 0 ? vertical(dy) : horizontal(dx);
        if (target == null) return;
        select(target);
        if (dy != 0) rememberedY = centerY(target);
        else {
            rememberedX = centerX(target);
            if (dx < 0 && target.entry != null && target.entry.kind == EntryKind.Range) target.entry.highActive = true;
        }
    }

    private int chapterOf(Focus item) {
        var parent = (RectTransform)ring.parent;
        item.rect.GetWorldCorners(corners);
        var x = parent.InverseTransformPoint((corners[0] + corners[2]) * 0.5f).x;
        var area = parent.rect;
        return Mathf.Clamp((int)Mathf.Floor((x - area.xMin) / area.width * chapters), 0, chapters - 1);
    }

    private float centerY(Focus item) {
        item.rect.GetWorldCorners(corners);
        return (corners[0].y + corners[2].y) * 0.5f;
    }

    private float centerX(Focus item) {
        item.rect.GetWorldCorners(corners);
        return (corners[0].x + corners[2].x) * 0.5f;
    }

    private Focus pickFirst() {
        Focus best = null;
        var bestKey = float.MaxValue;
        var limit = area != null ? bounds(area) : new Rect();
        for (var pass = 0; pass < 2 && best == null; pass++) {
            foreach (var item in items) {
                if (!valid(item)) continue;
                if (pass == 0 && area != null && !limit.Contains(new Vector2(centerX(item), centerY(item)))) continue;
                item.rect.GetWorldCorners(corners);
                var key = -(corners[0].y + corners[2].y) * 0.5f + 0.02f * (corners[0].x + corners[2].x) * 0.5f;
                if (key >= bestKey) continue;
                bestKey = key;
                best = item;
            }
        }
        return best;
    }

    private Focus vertical(int dy) {
        var origin = bounds(current.rect);
        Focus best = null;
        var bestAlong = float.MaxValue;
        var bestOff = float.MaxValue;
        for (var pass = 0; pass < (loose ? 2 : 1) && best == null; pass++) {
            foreach (var item in items) {
                if (item == current || !valid(item)) continue;
                var box = bounds(item.rect);
                var along = (box.center.y - origin.center.y) * dy;
                if (along < minAlong || (pass == 0 && overlap(origin.xMin, origin.xMax, box.xMin, box.xMax) <= 0f)) continue;
                var off = Mathf.Abs(box.center.x - rememberedX);
                var nearer = best == null || along < bestAlong - tolerance;
                var tied = best != null && Mathf.Abs(along - bestAlong) <= tolerance && off < bestOff;
                if (!nearer && !tied) continue;
                best = item;
                bestAlong = along;
                bestOff = off;
            }
        }
        return best;
    }

    private Focus horizontal(int dx) {
        var origin = bounds(current.rect);
        var chapter = chapterOf(current);
        Focus best = null;
        var bestAlong = float.MaxValue;
        foreach (var item in items) {
            if (item == current || !valid(item) || chapterOf(item) != chapter) continue;
            var box = bounds(item.rect);
            var along = (box.center.x - origin.center.x) * dx;
            if (along < minAlong || along >= bestAlong || overlap(origin.yMin, origin.yMax, box.yMin, box.yMax) <= 0f) continue;
            best = item;
            bestAlong = along;
        }
        if (best != null) return best;
        for (var next = chapter + dx; next >= 0 && next < chapters; next += dx) {
            var target = enter(next, dx);
            if (target != null) return target;
        }
        return null;
    }

    private Focus enterCard(int chapter, int dx) {
        var span = cardSpan * ((RectTransform)ring.parent).lossyScale.y;
        Focus best = null;
        var bestX = 0f;
        var bestOff = 0f;
        foreach (var item in items) {
            if (!valid(item) || chapterOf(item) != chapter) continue;
            var off = Mathf.Abs(centerY(item) - rememberedY);
            if (off > span) continue;
            var x = centerX(item);
            var side = (x - bestX) * dx;
            var take = best == null || side < -2f * tolerance || (side <= 2f * tolerance && off < bestOff - tolerance);
            if (!take) continue;
            best = item;
            bestX = x;
            bestOff = off;
        }
        return best;
    }

    private Focus enter(int chapter, int dx) {
        if (cards) {
            var card = enterCard(chapter, dx);
            if (card != null) return card;
        }
        Focus best = null;
        var bestOff = 0f;
        var bestY = 0f;
        var bestX = 0f;
        foreach (var item in items) {
            if (!valid(item) || chapterOf(item) != chapter) continue;
            var y = centerY(item);
            var x = centerX(item);
            var off = Mathf.Abs(y - rememberedY);
            var take = best == null || off < bestOff - tolerance;
            if (!take && off <= bestOff + tolerance) take = y > bestY + tolerance || (y >= bestY - tolerance && (x - bestX) * dx < 0f);
            if (!take) continue;
            best = item;
            bestOff = off;
            bestY = y;
            bestX = x;
        }
        return best;
    }

    private static float overlap(float minA, float maxA, float minB, float maxB) {
        return Mathf.Min(maxA, maxB) - Mathf.Max(minA, minB);
    }

    private Rect bounds(RectTransform rect) {
        rect.GetWorldCorners(corners);
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }

    private static void adjust(SettingsEntry entry, int direction) {
        if (entry.kind == EntryKind.Range) {
            var first = entry.highActive == entry.swapped;
            var index = first ? entry.get() : entry.getHigh();
            var target = Mathf.Clamp(index + direction, 0, entry.max);
            if (target == index) return;
            if (first) entry.set(target);
            else entry.setHigh(target);
            var right = first == entry.swapped;
            entry.normalize();
            entry.highActive = right;
            return;
        }
        entry.set(Mathf.Clamp(entry.get() + direction, 0, entry.max));
    }

    private static void step(SettingsEntry entry, int direction) {
        var count = entry.names.Length;
        entry.set((Mathf.Clamp(entry.get(), 0, count - 1) + direction + count) % count);
    }

    private static void press(Focus item) {
        if (item.press != null) item.press();
        else if (item.entry.kind == EntryKind.Toggle) item.entry.set(item.entry.get() == 0 ? 1 : 0);
    }

    private void place() {
        current.rect.GetWorldCorners(corners);
        var parent = ring.parent;
        var low = parent.InverseTransformPoint(corners[0]);
        var high = parent.InverseTransformPoint(corners[2]);
        ring.position = (corners[0] + corners[2]) * 0.5f;
        ring.sizeDelta = new Vector2(high.x - low.x + 2f * padding, high.y - low.y + 2f * padding);
    }
}
