using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SuperBoplBattle;

public static class LabelShift {
    private const float gap = 24f;

    private static readonly List<TMP_Text> texts = new List<TMP_Text>();
    private static readonly HashSet<int> blocked = new HashSet<int>();
    private static readonly Vector3[] corners = new Vector3[4];
    private static int scene = -1;
    private static int scanned = -100;

    public static void run(RectTransform button) {
        var handle = SceneManager.GetActiveScene().handle;
        if (handle != scene) blocked.Clear();
        if (handle != scene || Time.frameCount - scanned >= 30) scan(handle, button.root);
        button.GetWorldCorners(corners);
        var zone = Rect.MinMaxRect(corners[0].x - gap, corners[0].y - gap, corners[2].x, corners[2].y);
        var hits = new List<TMP_Text>();
        var pixels = 0f;
        foreach (var item in texts) {
            if (item == null || blocked.Contains(item.GetInstanceID())) continue;
            Rect box;
            if (!bounds(item, out box) || !corner(box) || !box.Overlaps(zone)) continue;
            hits.Add(item);
            pixels = Mathf.Max(pixels, box.xMax - zone.xMin);
        }
        foreach (var item in hits) {
            move(item, pixels, zone);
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

    private static bool corner(Rect box) {
        return box.width < Screen.width * 0.5f && box.height < Screen.height * 0.25f && box.center.x > Screen.width * 0.5f && box.center.y > Screen.height * 0.6f;
    }

    private static bool overlay(TMP_Text text) {
        return text.canvas != null && text.canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay;
    }

    private static Camera camera(TMP_Text text) {
        if (text.canvas != null && text.canvas.rootCanvas.worldCamera != null) return text.canvas.rootCanvas.worldCamera;
        return Camera.main;
    }

    private static bool bounds(TMP_Text text, out Rect box) {
        box = new Rect();
        if (!text.isActiveAndEnabled || string.IsNullOrEmpty(text.text)) return false;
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
        if (!overlay(text)) {
            var view = camera(text);
            if (view == null) return false;
            low = view.WorldToScreenPoint(low);
            high = view.WorldToScreenPoint(high);
            if (low.z <= 0f || high.z <= 0f) return false;
        }
        if (float.IsNaN(low.x + low.y + high.x + high.y)) return false;
        box = Rect.MinMaxRect(Mathf.Min(low.x, high.x), Mathf.Min(low.y, high.y), Mathf.Max(low.x, high.x), Mathf.Max(low.y, high.y));
        return true;
    }

    private static void move(TMP_Text text, float pixels, Rect zone) {
        var id = text.GetInstanceID();
        if (pixels <= 0f) return;
        if (pixels > Screen.width * 0.4f) {
            blocked.Add(id);
            return;
        }
        Vector3 left;
        if (overlay(text)) left = Vector3.left;
        else {
            var view = camera(text);
            if (view == null) return;
            left = -view.transform.right;
        }
        var transform = text.transform;
        var origin = transform.position;
        Rect before;
        Rect after;
        if (!bounds(text, out before)) return;
        transform.position = origin + left;
        var step = bounds(text, out after) ? before.xMax - after.xMax : 0f;
        if (!(step > 0.0001f)) {
            transform.position = origin;
            blocked.Add(id);
            return;
        }
        transform.position = origin + left * (pixels / step);
        if (!bounds(text, out after) || after.xMax > zone.xMin + 4f) {
            transform.position = origin;
            blocked.Add(id);
        }
    }
}
