using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SuperBoplBattle;

public static class LabelShift {
    private const float gap = 24f;

    private static readonly List<Component> texts = new List<Component>();
    private static readonly Vector3[] corners = new Vector3[4];
    private static int scene = -1;
    private static int scanned = -100;

    public static void run(RectTransform button) {
        var handle = SceneManager.GetActiveScene().handle;
        if (handle != scene || Time.frameCount - scanned >= 30) scan(handle, button.root);
        button.GetWorldCorners(corners);
        var zone = Rect.MinMaxRect(corners[0].x - gap, corners[0].y - gap, corners[2].x, corners[2].y);
        var shift = 0f;
        var hits = new List<Component>();
        foreach (var item in texts) {
            if (item == null) continue;
            Rect box;
            if (!bounds(item, out box) || !box.Overlaps(zone)) continue;
            hits.Add(item);
            shift = Mathf.Max(shift, box.xMax - zone.xMin);
        }
        foreach (var item in hits) {
            move(item, shift);
        }
    }

    private static void scan(int handle, Transform ours) {
        scene = handle;
        scanned = Time.frameCount;
        texts.Clear();
        foreach (var text in Object.FindObjectsOfType<TMP_Text>()) {
            if (text.transform.IsChildOf(ours)) continue;
            texts.Add(text);
        }
    }

    private static Camera camera(Component item) {
        var text = item as TMP_Text;
        var canvas = text == null ? null : text.canvas;
        if (canvas != null) {
            var root = canvas.rootCanvas;
            if (root.renderMode == RenderMode.ScreenSpaceOverlay) return null;
            return root.worldCamera != null ? root.worldCamera : Camera.main;
        }
        return Camera.main;
    }

    private static bool overlay(Component item) {
        var text = item as TMP_Text;
        return text != null && text.canvas != null && text.canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay;
    }

    private static bool bounds(Component item, out Rect box) {
        box = new Rect();
        var text = item as TMP_Text;
        if (text == null || !text.isActiveAndEnabled || string.IsNullOrEmpty(text.text)) return false;
        Vector3 low;
        Vector3 high;
        if (text.canvas != null) {
            var local = text.textBounds;
            low = text.transform.TransformPoint(local.min);
            high = text.transform.TransformPoint(local.max);
        }
        else {
            var renderer = text.GetComponent<Renderer>();
            if (renderer == null) return false;
            low = renderer.bounds.min;
            high = renderer.bounds.max;
        }
        if (!overlay(item)) {
            var view = camera(item);
            if (view == null) return false;
            low = view.WorldToScreenPoint(low);
            high = view.WorldToScreenPoint(high);
            if (low.z < 0f || high.z < 0f) return false;
        }
        box = Rect.MinMaxRect(Mathf.Min(low.x, high.x), Mathf.Min(low.y, high.y), Mathf.Max(low.x, high.x), Mathf.Max(low.y, high.y));
        return true;
    }

    private static void move(Component item, float pixels) {
        if (pixels <= 0f) return;
        var transform = item.transform;
        if (overlay(item)) {
            transform.position += new Vector3(-pixels, 0f, 0f);
            return;
        }
        var view = camera(item);
        if (view == null) return;
        var from = view.WorldToScreenPoint(transform.position);
        var to = from;
        to.x -= pixels;
        transform.position += view.ScreenToWorldPoint(to) - view.ScreenToWorldPoint(from);
    }
}
