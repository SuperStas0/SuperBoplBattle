using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SuperBoplBattle;

public class BarsInput : MonoBehaviour, IPointerDownHandler, IDragHandler {
    public int count;
    public Func<int> get;
    public Action<int> set;

    public void OnPointerDown(PointerEventData data) {
        if (data.button != PointerEventData.InputButton.Left) return;
        var value = read(data);
        if (value == 1 && get() == 1) value = 0;
        if (value != get()) set(value);
    }

    public void OnDrag(PointerEventData data) {
        if (data.button != PointerEventData.InputButton.Left) return;
        var value = read(data);
        if (value != get()) set(value);
    }

    private int read(PointerEventData data) {
        var rect = (RectTransform)transform;
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, data.position, data.pressEventCamera, out local)) return get();
        var fraction = (local.x - rect.rect.xMin) / rect.rect.width;
        return Mathf.Clamp(Mathf.CeilToInt(fraction * count), 0, count);
    }
}
