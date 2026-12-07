using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SuperBoplBattle;

public static class ValueField {
    private const float height = 36f;
    private const float minimumWidth = 120f;

    private static TMP_InputField field;
    private static TextMeshProUGUI hidden;
    private static int closedFrame = -1;

    public static bool busy {
        get {
            return field != null || closedFrame == Time.frameCount;
        }
    }

    public static void open(TextMeshProUGUI label, string value, Action<string> submit) {
        close();
        var source = label.rectTransform;
        Image inner;
        var outer = UiKit.frame(source, "Value field", Color.white, 3f, out inner);
        inner.color = UiKit.pillFill;
        outer.gameObject.SetActive(false);
        var side = label.alignment == TextAlignmentOptions.MidlineRight ? 1f : label.alignment == TextAlignmentOptions.MidlineLeft ? 0f : 0.5f;
        outer.anchorMin = outer.anchorMax = outer.pivot = new Vector2(side, 0.5f);
        outer.anchoredPosition = Vector2.zero;
        outer.sizeDelta = new Vector2(Mathf.Min(source.rect.width, Mathf.Max(minimumWidth, label.preferredWidth + 32f)), height);
        var viewport = UiKit.rect("Text area", inner.transform);
        UiKit.stretch(viewport, Vector2.zero, Vector2.one);
        viewport.offsetMin = new Vector2(8f, 2f);
        viewport.offsetMax = new Vector2(-8f, -2f);
        viewport.gameObject.AddComponent<RectMask2D>();
        var text = UiKit.label(viewport, "", 20f, UiKit.dark, TextAlignmentOptions.Center);
        UiKit.stretch(text.rectTransform, Vector2.zero, Vector2.one);
        var created = outer.gameObject.AddComponent<TMP_InputField>();
        created.textViewport = viewport;
        created.textComponent = text;
        created.fontAsset = UiKit.font;
        created.pointSize = 20f;
        created.characterLimit = 32;
        created.lineType = TMP_InputField.LineType.SingleLine;
        created.richText = false;
        created.caretColor = UiKit.dark;
        created.selectionColor = new Color(UiKit.yellow.r, UiKit.yellow.g, UiKit.yellow.b, 0.6f);
        created.text = value;
        created.onEndEdit.AddListener(result => {
            if (field != created) return;
            var canceled = created.wasCanceled;
            close();
            if (!canceled) submit(result);
        });
        outer.gameObject.SetActive(true);
        field = created;
        hidden = label;
        label.enabled = false;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(outer.gameObject);
        created.ActivateInputField();
    }

    public static void close() {
        if (field == null) return;
        var item = field;
        field = null;
        closedFrame = Time.frameCount;
        if (hidden != null) hidden.enabled = true;
        hidden = null;
        UnityEngine.Object.Destroy(item.gameObject);
    }
}

public class ValueClick : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler {
    public TextMeshProUGUI label;
    public Action press;
    public Action reset;
    private Color normal;
    private bool lit;

    public void OnPointerClick(PointerEventData data) {
        if (data.button == PointerEventData.InputButton.Right && reset != null) {
            ValueField.close();
            reset();
            return;
        }
        if (data.button != PointerEventData.InputButton.Left) return;
        light(false);
        press();
    }

    public void OnPointerEnter(PointerEventData data) {
        light(true);
    }

    public void OnPointerExit(PointerEventData data) {
        light(false);
    }

    private void OnDisable() {
        light(false);
    }

    private void light(bool value) {
        if (value == lit) return;
        lit = value;
        if (value) normal = label.color;
        label.color = value ? Color.white : normal;
    }
}
