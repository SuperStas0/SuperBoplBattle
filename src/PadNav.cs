using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SuperBoplBattle;

public class Focus {
    public RectTransform rect;
    public SettingsEntry entry;
    public Action press;
    public Func<bool> enabled;
}

public class PadNav {
    private const float padding = 8f;
    private const float minAlong = 6f;

    private readonly List<Focus> items = new List<Focus>();
    private readonly Repeater moveRepeat = new Repeater(0.4f, 0.14f);
    private readonly Repeater adjustRepeat = new Repeater(0.4f, 0.07f);
    private readonly Vector3[] corners = new Vector3[4];
    private RectTransform ring;
    private Focus current;
    private bool used;

    public void add(RectTransform rect, SettingsEntry entry, Func<bool> enabled) {
        var item = new Focus();
        item.rect = rect;
        item.entry = entry;
        item.enabled = enabled;
        items.Add(item);
    }

    public void addButton(RectTransform rect, Action press) {
        var item = new Focus();
        item.rect = rect;
        item.press = press;
        items.Add(item);
    }

    public void build(RectTransform parent) {
        ring = UiKit.outline(parent, "Focus", UiKit.hover, 18, 4).rectTransform;
        ring.anchorMin = ring.anchorMax = ring.pivot = new Vector2(0.5f, 0.5f);
        ring.gameObject.SetActive(false);
    }

    public void reset() {
        release();
        current = null;
        if (ring != null) ring.gameObject.SetActive(false);
    }

    public void clear() {
        used = false;
        reset();
    }

    private void release() {
        if (current != null && current.entry != null) {
            current.entry.focused = false;
            current.entry.highActive = false;
        }
        moveRepeat.reset();
        adjustRepeat.reset();
    }

    public void update() {
        var left = false;
        var right = false;
        var up = false;
        var down = false;
        var confirm = false;
        var previous = false;
        var next = false;
        foreach (var pad in Gamepad.all) {
            left |= pad.dpad.left.isPressed || pad.leftStick.left.isPressed;
            right |= pad.dpad.right.isPressed || pad.leftStick.right.isPressed;
            up |= pad.dpad.up.isPressed || pad.leftStick.up.isPressed;
            down |= pad.dpad.down.isPressed || pad.leftStick.down.isPressed;
            confirm |= pad.buttonSouth.wasPressedThisFrame;
            previous |= pad.leftShoulder.wasPressedThisFrame;
            next |= pad.rightShoulder.wasPressedThisFrame;
        }
        var vertical = (up ? 1 : 0) - (down ? 1 : 0);
        var horizontal = vertical == 0 ? (right ? 1 : 0) - (left ? 1 : 0) : 0;
        var any = vertical != 0 || horizontal != 0 || confirm || previous || next;
        if (current != null && !valid(current)) release();
        if (current == null || !valid(current)) {
            if (!used && !any) return;
            var first = pickFirst();
            if (first == null) return;
            used = true;
            select(first, false);
            moveRepeat.step(vertical != 0);
            adjustRepeat.step(horizontal != 0);
            place();
            return;
        }
        if (moveRepeat.step(vertical != 0)) select(neighbor(current, 0, vertical), true);
        if (previous) select(neighbor(current, -1, 0), true);
        if (next) select(neighbor(current, 1, 0), true);
        var entry = current.entry;
        var adjustable = entry != null && entry.kind != EntryKind.Toggle;
        if (adjustRepeat.step(horizontal != 0)) {
            if (adjustable) adjust(entry, horizontal);
            else if (adjustRepeat.initial) select(neighbor(current, horizontal, 0), true);
        }
        if (confirm) press(current);
        if (current != null) place();
    }

    private bool valid(Focus item) {
        return item.rect != null && item.rect.gameObject.activeInHierarchy && (item.enabled == null || item.enabled());
    }

    private void select(Focus target, bool sound) {
        if (target == null || target == current) {
            if (target != null && current == null) mark(target);
            return;
        }
        release();
        mark(target);
        if (sound) AudioManager.Get().Play("navigateMenu");
    }

    private void mark(Focus target) {
        current = target;
        if (target.entry != null) target.entry.focused = true;
        ring.gameObject.SetActive(true);
    }

    private Focus pickFirst() {
        Focus best = null;
        var bestKey = float.MaxValue;
        foreach (var item in items) {
            if (!valid(item)) continue;
            item.rect.GetWorldCorners(corners);
            var key = -(corners[0].y + corners[2].y) * 0.5f + 0.02f * (corners[0].x + corners[2].x) * 0.5f;
            if (key >= bestKey) continue;
            bestKey = key;
            best = item;
        }
        return best;
    }

    private Focus neighbor(Focus from, int dx, int dy) {
        var origin = bounds(from.rect);
        Focus best = null;
        var bestScore = float.MaxValue;
        foreach (var item in items) {
            if (item == from || !valid(item)) continue;
            var box = bounds(item.rect);
            var along = dx != 0 ? (box.center.x - origin.center.x) * dx : (box.center.y - origin.center.y) * dy;
            if (along < minAlong) continue;
            var across = dx != 0 ? gap(origin.yMin, origin.yMax, box.yMin, box.yMax) : gap(origin.xMin, origin.xMax, box.xMin, box.xMax);
            var score = along + 3f * across;
            if (score >= bestScore) continue;
            bestScore = score;
            best = item;
        }
        return best;
    }

    private static float gap(float minA, float maxA, float minB, float maxB) {
        return Mathf.Max(0f, Mathf.Max(minA, minB) - Mathf.Min(maxA, maxB));
    }

    private Rect bounds(RectTransform rect) {
        rect.GetWorldCorners(corners);
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }

    private static void adjust(SettingsEntry entry, int direction) {
        if (entry.kind == EntryKind.Range) {
            if (entry.highActive) entry.setHigh(entry.getHigh() + direction);
            else entry.set(entry.get() + direction);
            return;
        }
        if (entry.kind == EntryKind.Stepper) {
            var count = entry.names.Length;
            entry.set((Mathf.Clamp(entry.get(), 0, count - 1) + direction + count) % count);
            return;
        }
        entry.set(entry.get() + direction);
    }

    private static void press(Focus item) {
        if (item.press != null) {
            item.press();
            return;
        }
        var entry = item.entry;
        if (entry.kind == EntryKind.Toggle) entry.set(entry.get() == 0 ? 1 : 0);
        else if (entry.kind == EntryKind.Range) entry.highActive = !entry.highActive;
        else if (entry.kind == EntryKind.Choice) entry.set((Mathf.Clamp(entry.get(), 0, entry.max) + 1) % (entry.max + 1));
        else if (entry.kind == EntryKind.Stepper) adjust(entry, 1);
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
