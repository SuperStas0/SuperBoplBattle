using UnityEngine;
using UnityEngine.EventSystems;

namespace SuperBoplBattle;

public class PressEffect : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler {
    public void OnPointerDown(PointerEventData data) {
        transform.localScale = new Vector3(0.94f, 0.94f, 1f);
    }

    public void OnPointerUp(PointerEventData data) {
        transform.localScale = Vector3.one;
    }

    public void OnPointerExit(PointerEventData data) {
        transform.localScale = Vector3.one;
    }

    private void OnDisable() {
        transform.localScale = Vector3.one;
    }
}
