using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SuperBoplBattle;

public class TrackInput : MonoBehaviour, IPointerDownHandler, IDragHandler {
    public int count;
    public float inset;
    public Func<int> get;
    public Action<int> set;

    public void OnPointerDown(PointerEventData data) {
        apply(data);
    }

    public void OnDrag(PointerEventData data) {
        apply(data);
    }

    private void apply(PointerEventData data) {
        if (data.button != PointerEventData.InputButton.Left) return;
        var rect = (RectTransform)transform;
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, data.position, data.pressEventCamera, out local)) return;
        var fraction = Mathf.Clamp01((local.x - rect.rect.xMin - inset) / Mathf.Max(rect.rect.width - 2f * inset, 1f));
        var index = Mathf.RoundToInt(fraction * (count - 1));
        if (index != get()) set(index);
    }
}
