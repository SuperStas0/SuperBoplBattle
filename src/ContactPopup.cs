using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class ContactPopup {
    private const float width = 520f;
    private const float height = 250f;
    private const float side = 40f;
    private const float rowHeight = 52f;

    private static readonly string[] links = new string[] { "t.me/superstas0", "superstas0.fun" };

    private readonly PadNav nav;
    private readonly GameObject blocker;
    private readonly RectTransform panel;

    public bool open {
        get {
            return panel.gameObject.activeSelf;
        }
    }

    public ContactPopup(RectTransform parent, PadNav nav) {
        this.nav = nav;
        var blockerRect = UiKit.rect("Contact blocker", parent);
        UiKit.stretch(blockerRect, Vector2.zero, Vector2.one);
        blockerRect.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.25f);
        blockerRect.gameObject.AddComponent<Button>().onClick.AddListener(() => close());
        blocker = blockerRect.gameObject;
        Image fill;
        panel = UiKit.frame(parent, "Contact popup", UiKit.cardFill, 6f, out fill, 30, 25);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0f);
        panel.anchoredPosition = new Vector2(0f, 72f);
        panel.sizeDelta = new Vector2(width, height);
        var area = fill.rectTransform;
        var title = UiKit.label(area, "Contact me!", 32f, UiKit.yellow, TextAlignmentOptions.Center);
        place(title.rectTransform, 0f, width, 12f, 44f);
        for (var i = 0; i < links.Length; i++) {
            var url = "https://" + links[i];
            var item = UiKit.button(area, links[i], links[i], 26f, () => Application.OpenURL(url));
            place(item, side, width - 2f * side, 72f + i * (rowHeight + 14f), rowHeight);
            UiKit.fit(item.GetComponentInChildren<TextMeshProUGUI>(), 12f, 26f);
            nav.addButton(item, () => Application.OpenURL(url), "Contact link", null, null);
        }
        blocker.SetActive(false);
        panel.gameObject.SetActive(false);
    }

    public void show() {
        blocker.SetActive(true);
        panel.gameObject.SetActive(true);
        nav.modal = panel;
        nav.reset();
    }

    public void close() {
        if (!open) return;
        blocker.SetActive(false);
        panel.gameObject.SetActive(false);
        nav.modal = null;
        nav.reset();
        UiKit.deselect();
    }

    private static void place(RectTransform item, float left, float size, float fromTop, float tall) {
        item.anchorMin = item.anchorMax = item.pivot = new Vector2(0f, 1f);
        item.anchoredPosition = new Vector2(left, -fromTop);
        item.sizeDelta = new Vector2(size, tall);
    }
}
