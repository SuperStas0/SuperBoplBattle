using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class ScrollArea {
    private const float barWidth = 8f;
    private const float barGap = 16f;
    private const float margin = 12f;

    public readonly RectTransform content;
    private readonly RectTransform view;
    private readonly RectTransform bar;
    private readonly RectTransform handle;
    private readonly PadNav nav;
    private readonly float step;
    private readonly Vector3[] corners = new Vector3[4];
    private Focus lastFocus;
    private float height;
    private float scroll;
    private float maxScroll;

    public ScrollArea(RectTransform parent, PadNav nav, float step) {
        this.nav = nav;
        this.step = step;
        view = UiKit.rect("View", parent);
        UiKit.stretch(view, Vector2.zero, Vector2.one);
        view.gameObject.AddComponent<RectMask2D>();
        content = UiKit.rect("Content", view);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = Vector2.one;
        content.pivot = new Vector2(0.5f, 1f);
        content.offsetMin = new Vector2(0f, 0f);
        content.offsetMax = new Vector2(-barWidth - barGap, 0f);
        bar = UiKit.rect("Scroll bar", view);
        bar.anchorMin = new Vector2(1f, 0f);
        bar.anchorMax = Vector2.one;
        bar.pivot = new Vector2(1f, 0.5f);
        bar.anchoredPosition = Vector2.zero;
        bar.sizeDelta = new Vector2(barWidth, 0f);
        UiKit.fill(bar, UiKit.track, 4).raycastTarget = false;
        handle = UiKit.rect("Handle", bar);
        handle.anchorMin = new Vector2(0f, 1f);
        handle.anchorMax = Vector2.one;
        handle.pivot = new Vector2(0.5f, 1f);
        UiKit.fill(handle, Color.white, 4).raycastTarget = false;
    }

    public void resize(float value) {
        height = value;
        content.sizeDelta = new Vector2(content.sizeDelta.x, height);
    }

    private void scrollTo(float value) {
        scroll = Mathf.Clamp(value, 0f, maxScroll);
        content.anchoredPosition = new Vector2(content.anchoredPosition.x, scroll);
        if (maxScroll <= 0f) return;
        var shown = view.rect.height;
        var size = shown * shown / (shown + maxScroll);
        handle.sizeDelta = new Vector2(0f, size);
        handle.anchoredPosition = new Vector2(0f, -(shown - size) * scroll / maxScroll);
    }

    private void follow() {
        var focus = nav.focus;
        if (focus == lastFocus) return;
        lastFocus = focus;
        if (focus == null || focus.rect == null || !focus.rect.IsChildOf(content)) return;
        focus.rect.GetWorldCorners(corners);
        var top = -content.InverseTransformPoint(corners[1]).y;
        var bottom = -content.InverseTransformPoint(corners[0]).y;
        var shown = view.rect.height;
        if (top - margin < scroll) scrollTo(top - margin);
        else if (bottom + margin > scroll + shown) scrollTo(bottom + margin - shown);
    }

    private void wheel() {
        var mouse = Mouse.current;
        if (mouse == null || maxScroll <= 0f) return;
        var delta = mouse.scroll.ReadValue().y;
        if (delta == 0f || !RectTransformUtility.RectangleContainsScreenPoint(view, mouse.position.ReadValue(), null)) return;
        scrollTo(scroll - Mathf.Sign(delta) * step);
    }

    public void update() {
        maxScroll = Mathf.Max(0f, height - view.rect.height);
        if (bar.gameObject.activeSelf != maxScroll > 0f) bar.gameObject.SetActive(maxScroll > 0f);
        scrollTo(scroll);
        follow();
        wheel();
    }
}
