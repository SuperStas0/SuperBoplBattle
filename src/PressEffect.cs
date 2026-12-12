using UnityEngine;
using UnityEngine.EventSystems;

namespace SuperBoplBattle;

public class PressEffect : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler {
    private const float pressedScale = 0.94f;

    private Vector3 normal;
    private bool pressed;

    public void OnPointerDown(PointerEventData data) {
        if (!pressed) normal = transform.localScale;
        pressed = true;
        transform.localScale = new Vector3(normal.x * pressedScale, normal.y * pressedScale, normal.z);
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

    private void release() {
        if (!pressed) return;
        pressed = false;
        transform.localScale = normal;
    }
}
