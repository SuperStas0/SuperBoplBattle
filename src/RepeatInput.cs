using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SuperBoplBattle;

public class RepeatInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler {
    public Action action;
    private readonly Repeater repeater = new Repeater(0.4f, 0.07f);
    private bool held;

    public void OnPointerDown(PointerEventData data) {
        if (data.button == PointerEventData.InputButton.Left) held = true;
    }

    public void OnPointerUp(PointerEventData data) {
        release();
    }

    public void OnPointerExit(PointerEventData data) {
        release();
    }

    private void OnDisable() {
        release();
    }

    private void Update() {
        if (held && repeater.step(true)) action();
    }

    private void release() {
        held = false;
        repeater.reset();
    }
}
