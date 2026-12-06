using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class PresetsPopup {
    private const float width = 980f;
    private const float height = 400f;
    private const float side = 24f;
    private const float split = 572f;
    private const int slotRows = 5;
    private const float rowStep = 52f;
    private const float rowHeight = 44f;
    private const float top = 66f;
    private const float slotsTop = 100f;
    private const float columnGap = 20f;

    private const string emptyReason = "The selected slot is empty";
    private const string includeReason = "Nothing is included";
    private const string originalReason = "The preset has its original values";

    private static readonly Color deleteColor = new Color(0.85f, 0.27f, 0.27f, 1f);
    private static readonly string[] partNames = new string[] { "Match", "Randomizer", "Ability bans" };
    private static readonly string[] shortNames = new string[] { "Match", "Randomizer", "Bans" };
    private static readonly Color missingColor = new Color(1f, 1f, 1f, 0.35f);

    private readonly PadNav nav;
    private readonly GameObject blocker;
    private readonly RectTransform panel;
    private readonly List<Action> refreshers = new List<Action>();
    private readonly bool[] include = new bool[] { true, true, true };
    private readonly TMP_InputField nameField;
    private readonly TextMeshProUGUI contents;
    private readonly TextMeshProUGUI[] parts = new TextMeshProUGUI[3];
    private TextMeshProUGUI saveText;
    private TextMeshProUGUI deleteText;
    private int selected;
    private int shownSlot = -1;
    private int armed;

    public bool open {
        get {
            return panel.gameObject.activeSelf;
        }
    }

    public PresetsPopup(RectTransform parent, PadNav nav) {
        this.nav = nav;
        var blockerRect = UiKit.rect("Presets blocker", parent);
        UiKit.stretch(blockerRect, Vector2.zero, Vector2.one);
        blockerRect.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.25f);
        blockerRect.gameObject.AddComponent<Button>().onClick.AddListener(() => close());
        blocker = blockerRect.gameObject;
        Image fill;
        panel = UiKit.frame(parent, "Presets popup", UiKit.cardFill, 6f, out fill, 30, 25);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0f);
        panel.anchoredPosition = new Vector2(0f, 72f);
        panel.sizeDelta = new Vector2(width, height);
        var area = fill.rectTransform;
        var title = UiKit.label(area, "Presets", 32f, UiKit.yellow, TextAlignmentOptions.Center);
        place(title.rectTransform, 0f, width, 12f, 44f);
        columnHeader(area, "Built-in", 0);
        columnHeader(area, "Custom", 1);
        var divider = UiKit.rect("Divider", area);
        place(divider, side + columnWidth() + columnGap * 0.5f - 1f, 2f, top, slotsTop - top + (slotRows - 1) * rowStep + rowHeight);
        UiKit.fill(divider, new Color(UiKit.border.r, UiKit.border.g, UiKit.border.b, 0.6f));
        for (var i = 0; i < Presets.slots; i++) {
            slotButton(area, i);
        }
        var nameLabel = UiKit.label(area, "Name", 22f, Color.white, TextAlignmentOptions.MidlineLeft);
        place(nameLabel.rectTransform, split + side, 80f, top, rowHeight);
        nameField = input(area);
        place((RectTransform)nameField.transform, split + side + 80f, width - split - 2f * side - 80f, top, rowHeight);
        var contentsWidth = width - split - 2f * side;
        contents = UiKit.label(area, "Empty slot", 22f, UiKit.yellow, TextAlignmentOptions.MidlineLeft);
        place(contents.rectTransform, split + side, contentsWidth, top + rowStep, rowHeight);
        UiKit.fit(contents, 12f, 22f);
        for (var i = 0; i < parts.Length; i++) {
            parts[i] = UiKit.label(area, shortNames[i], 22f, UiKit.yellow, TextAlignmentOptions.Center);
            place(parts[i].rectTransform, split + side + i * contentsWidth / parts.Length, contentsWidth / parts.Length, top + rowStep, rowHeight);
            UiKit.fit(parts[i], 12f, 22f);
        }
        for (var i = 0; i < partNames.Length; i++) {
            includeRow(area, i, top + (i + 2) * rowStep);
        }
        var buttonsTop = top + 5f * rowStep;
        var buttonWidth = (width - split - 2f * side - 20f) / 3f;
        var load = action(area, "Load", UiKit.green, split + side, buttonWidth, buttonsTop, "Load preset", () => {
            Presets.load(selected, include);
            armed = 0;
        }, () => !Presets.empty(selected) && anyIncluded(), () => Presets.empty(selected) ? emptyReason : includeReason);
        var save = action(area, "Save", null, split + side + buttonWidth + 10f, buttonWidth, buttonsTop, "Save preset", pressSave, () => anyIncluded(), () => includeReason);
        saveText = save.rect.GetComponentInChildren<TextMeshProUGUI>();
        var delete = action(area, "Delete", deleteColor, split + side + 2f * (buttonWidth + 10f), buttonWidth, buttonsTop, "Delete preset", pressDelete, () => Presets.builtIn(selected) ? Presets.modified(selected) : !Presets.empty(selected), () => Presets.builtIn(selected) ? originalReason : emptyReason);
        deleteText = delete.rect.GetComponentInChildren<TextMeshProUGUI>();
        refreshers.Add(() => {
            if (shownSlot != selected) {
                shownSlot = selected;
                armed = 0;
                if (!nameField.isFocused) nameField.text = Presets.name(selected);
            }
            saveText.text = armed == 1 ? "Overwrite?" : "Save";
            var builtIn = Presets.builtIn(selected);
            deleteText.text = builtIn ? (armed == 2 ? "Reset?" : "Reset") : armed == 2 ? "Delete?" : "Delete";
            delete.key = builtIn ? "Reset preset" : "Delete preset";
            var empty = Presets.empty(selected);
            contents.gameObject.SetActive(empty);
            for (var i = 0; i < parts.Length; i++) {
                parts[i].gameObject.SetActive(!empty);
                parts[i].color = Presets.contains(selected, i) ? UiKit.yellow : missingColor;
            }
        });
        blocker.SetActive(false);
        panel.gameObject.SetActive(false);
    }

    public void show() {
        armed = 0;
        shownSlot = -1;
        blocker.SetActive(true);
        panel.gameObject.SetActive(true);
        nav.modal = panel;
        nav.reset();
        refresh();
    }

    public void close() {
        if (!open) return;
        armed = 0;
        if (nameField.isFocused) nameField.DeactivateInputField();
        blocker.SetActive(false);
        panel.gameObject.SetActive(false);
        nav.modal = null;
        nav.reset();
        UiKit.deselect();
    }

    public void refresh() {
        if (!open) return;
        foreach (var item in refreshers) {
            item();
        }
    }

    private void pressSave() {
        if (!Presets.empty(selected) && armed != 1) {
            armed = 1;
            return;
        }
        Presets.save(selected, nameField.text, include);
        nameField.text = Presets.name(selected);
        armed = 0;
    }

    private void pressDelete() {
        if (armed != 2) {
            armed = 2;
            return;
        }
        if (Presets.builtIn(selected)) Presets.reset(selected);
        else Presets.delete(selected);
        nameField.text = Presets.name(selected);
        armed = 0;
    }

    private bool anyIncluded() {
        return include[0] || include[1] || include[2];
    }

    private static void place(RectTransform item, float left, float size, float fromTop, float tall) {
        item.anchorMin = item.anchorMax = item.pivot = new Vector2(0f, 1f);
        item.anchoredPosition = new Vector2(left, -fromTop);
        item.sizeDelta = new Vector2(size, tall);
    }

    private static float columnWidth() {
        return (split - side - columnGap) / 2f;
    }

    private static void columnHeader(RectTransform area, string label, int column) {
        var header = UiKit.label(area, label, 24f, UiKit.yellow, TextAlignmentOptions.Center);
        place(header.rectTransform, side + column * (columnWidth() + columnGap), columnWidth(), top, slotsTop - top - 6f);
    }

    private void slotButton(RectTransform area, int index) {
        var item = UiKit.button(area, "Slot " + (index + 1), "", 22f, () => selected = index);
        place(item, side + (index / slotRows) * (columnWidth() + columnGap), columnWidth(), slotsTop + (index % slotRows) * rowStep, rowHeight);
        var text = item.GetComponentInChildren<TextMeshProUGUI>();
        text.margin = new Vector4(10f, 0f, 10f, 0f);
        UiKit.fit(text, 12f, 22f);
        var button = item.GetComponent<Button>();
        var shownTint = -1;
        var focus = nav.addButton(item, () => selected = index, "Preset slot", null, null, null);
        refreshers.Add(() => {
            var label = Presets.empty(index) ? Presets.defaultName(index) + " (empty)" : Presets.name(index);
            if (text.text != label) text.text = label;
            var original = Presets.builtIn(index) && !Presets.modified(index);
            focus.key = original ? "Preset " + Presets.defaultName(index) : "Preset slot";
            focus.title = original ? Presets.defaultName(index) : null;
            var tint = selected == index ? 1 : 0;
            if (tint == shownTint) return;
            shownTint = tint;
            UiKit.tint(button, tint == 1 ? UiKit.yellow : UiKit.pillFill);
        });
    }

    private void includeRow(RectTransform area, int part, float fromTop) {
        var row = UiKit.rect("Include " + partNames[part], area);
        place(row, split + side, width - split - 2f * side, fromTop, rowHeight);
        var switchArea = UiKit.rect("Switch", row);
        switchArea.anchorMin = switchArea.anchorMax = switchArea.pivot = new Vector2(0f, 0.5f);
        switchArea.anchoredPosition = Vector2.zero;
        switchArea.sizeDelta = new Vector2(96f, 44f);
        var entry = SettingsEntries.flag("Include " + partNames[part], true);
        var set = entry.set;
        entry.set = value => {
            set(value);
            include[part] = value == 1;
        };
        refreshers.Add(Controls.build(switchArea, entry));
        nav.add(row, entry, null);
        var label = UiKit.label(row, entry.label, 22f, Color.white, TextAlignmentOptions.MidlineLeft);
        UiKit.stretch(label.rectTransform, Vector2.zero, Vector2.one);
        label.rectTransform.offsetMin = new Vector2(112f, 0f);
        UiKit.fit(label, 12f, 22f);
    }

    private Focus action(RectTransform area, string label, Color? color, float left, float size, float fromTop, string key, Action press, Func<bool> enabled, Func<string> reason) {
        var item = color.HasValue ? UiKit.colorButton(area, label, label, 24f, color.Value, () => press()) : UiKit.button(area, label, label, 24f, () => press());
        place(item, left, size, fromTop, rowHeight);
        UiKit.fit(item.GetComponentInChildren<TextMeshProUGUI>(), 12f, 24f);
        var focus = nav.addButton(item, press, key, null, enabled, reason);
        var group = item.gameObject.AddComponent<CanvasGroup>();
        var fade = item.gameObject.AddComponent<FlatFade>();
        fade.background = UiKit.cardFill;
        var shown = -1;
        refreshers.Add(() => {
            var on = enabled();
            var value = on ? 1 : 0;
            if (value == shown) return;
            shown = value;
            fade.set(!on);
            group.interactable = on;
            group.blocksRaycasts = on;
        });
        return focus;
    }

    private TMP_InputField input(RectTransform area) {
        Image inner;
        var outer = UiKit.frame(area, "Name field", Color.white, 4f, out inner);
        inner.color = UiKit.pillFill;
        outer.gameObject.SetActive(false);
        var viewport = UiKit.rect("Text area", inner.transform);
        UiKit.stretch(viewport, Vector2.zero, Vector2.one);
        viewport.offsetMin = new Vector2(12f, 4f);
        viewport.offsetMax = new Vector2(-12f, -4f);
        viewport.gameObject.AddComponent<RectMask2D>();
        var text = UiKit.label(viewport, "", 22f, UiKit.dark, TextAlignmentOptions.MidlineLeft);
        UiKit.stretch(text.rectTransform, Vector2.zero, Vector2.one);
        var field = outer.gameObject.AddComponent<TMP_InputField>();
        field.textViewport = viewport;
        field.textComponent = text;
        field.fontAsset = UiKit.font;
        field.pointSize = 22f;
        field.characterLimit = Presets.nameLimit;
        field.lineType = TMP_InputField.LineType.SingleLine;
        field.richText = false;
        field.caretColor = UiKit.dark;
        field.selectionColor = new Color(UiKit.yellow.r, UiKit.yellow.g, UiKit.yellow.b, 0.6f);
        field.onEndEdit.AddListener(value => {
            if (Presets.empty(selected)) {
                field.text = Presets.clean(value);
                return;
            }
            Presets.rename(selected, value);
            field.text = Presets.name(selected);
        });
        outer.gameObject.SetActive(true);
        return field;
    }
}
