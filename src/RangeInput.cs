using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SuperBoplBattle;

public class RangeInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler {
    public int count;
    public float inset;
    public Func<int> getLow;
    public Func<int> getHigh;
    public Action<int> setLow;
    public Action<int> setHigh;
    private int active = -1;

    public void OnPointerDown(PointerEventData data) {
        active = -1;
        apply(data);
    }

    public void OnDrag(PointerEventData data) {
        apply(data);
    }

    public void OnPointerUp(PointerEventData data) {
        active = -1;
    }

    private void apply(PointerEventData data) {
        if (data.button != PointerEventData.InputButton.Left) return;
        var rect = (RectTransform)transform;
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, data.position, data.pressEventCamera, out local)) return;
        var fraction = Mathf.Clamp01((local.x - rect.rect.xMin - inset) / Mathf.Max(rect.rect.width - 2f * inset, 1f));
        var index = Mathf.RoundToInt(fraction * (count - 1));
        var low = getLow();
        var high = getHigh();
        if (active < 0) {
            var toLow = Mathf.Abs(index - low);
            var toHigh = Mathf.Abs(index - high);
            if (toLow < toHigh) active = 0;
            else if (toHigh < toLow) active = 1;
            else if (index < low) active = 0;
            else if (index > high) active = 1;
            else return;
        }
        if (active == 0) {
            index = Mathf.Min(index, high);
            if (index != low) setLow(index);
        }
        else {
            index = Mathf.Max(index, low);
            if (index != high) setHigh(index);
        }
    }
}
