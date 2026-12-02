using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class SettingsMenu : MonoBehaviour {
    private static SettingsMenu instance;
    private static bool open;
    private static int closedFrame = -1;

    private GameObject root;
    private GameObject blocker;
    private GameObject panel;
    private GameObject ownEvents;
    private RectTransform buttonRect;
    private GameObject mainPage;
    private GameObject randomizerPage;
    private GameObject back;
    private TextMeshProUGUI titleText;
    private int page;
    private readonly List<System.Action> refreshers = new List<System.Action>();
    private int checkedScene = -1;
    private bool inMenuScene;
    private bool failed;
    private bool mapWasEnabled;
    private bool restoreMap;

    public static bool blocking {
        get {
            return open || closedFrame == Time.frameCount;
        }
    }

    public static void show() {
        if (instance != null) instance.setOpen(true);
    }

    private void Awake() {
        instance = this;
        SceneManager.sceneLoaded += (scene, mode) => {
            if (ownEvents != null) Destroy(ownEvents);
        };
    }

    private void Update() {
        if (failed) return;
        if (restoreMap && !backHeld()) {
            restoreMap = false;
            if (mapWasEnabled && MenuInputHandler.Instance != null) MenuInputHandler.Instance.MenuMap.Enable();
        }
        var scene = SceneManager.GetActiveScene();
        if (scene.handle != checkedScene) {
            checkedScene = scene.handle;
            inMenuScene = scene.name != "ChSelect_online" && FindObjectOfType<GameSessionHandler>(true) == null && (FindObjectOfType<MainMenu>(true) != null || FindObjectOfType<CharacterSelectHandler>(true) != null);
        }
        var show = inMenuScene && GameSession.inMenus && Settings.Get() != null && LocalizedText.localizationTable != null;
        if (show && root == null) build();
        if (root == null) return;
        if (root.activeSelf != show) root.SetActive(show);
        if (!show) {
            setOpen(false);
            return;
        }
        if (EventSystem.current == null && ownEvents == null) {
            ownEvents = new GameObject("SuperBoplBattleEvents", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }
        if (!open) return;
        if (Persist.dirty && !pointerHeld()) Persist.write();
        if (closePressed()) {
            if (page != 0) showPage(0);
            else setOpen(false);
        }
        else refresh();
    }

    private void LateUpdate() {
        if (failed || root == null || !root.activeSelf || buttonRect == null) return;
        LabelShift.run(buttonRect);
    }

    private static bool closePressed() {
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) return true;
        foreach (var pad in Gamepad.all) {
            if (pad.bButton.wasPressedThisFrame) return true;
        }
        return false;
    }

    private static bool pointerHeld() {
        var mouse = Mouse.current;
        return mouse != null && mouse.leftButton.isPressed;
    }

    private static bool backHeld() {
        var keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.escapeKey.isPressed || keyboard.backspaceKey.isPressed)) return true;
        foreach (var pad in Gamepad.all) {
            if (pad.bButton.isPressed || pad.selectButton.isPressed) return true;
        }
        return false;
    }

    private void build() {
        try {
            create();
        }
        catch (System.Exception error) {
            failed = true;
            Plugin.log.LogError(error);
            if (root != null) Destroy(root);
        }
    }

    private void create() {
        UiKit.font = LocalizedText.localizationTable.GetFont(Settings.Get().Language, false);
        root = new GameObject("SuperBoplBattleCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1760f, 990f);
        scaler.matchWidthOrHeight = 0.5f;

        var blockerRect = UiKit.rect("Blocker", root.transform);
        UiKit.stretch(blockerRect, Vector2.zero, Vector2.one);
        blockerRect.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.4f);
        blockerRect.gameObject.AddComponent<Button>().onClick.AddListener(() => setOpen(false));
        blocker = blockerRect.gameObject;

        Image panelFill;
        var panelRect = UiKit.frame(root.transform, "Panel", UiKit.panelFill, 8f, out panelFill, 40, 32);
        UiKit.stretch(panelRect, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));
        panel = panelRect.gameObject;
        var inner = panelFill.rectTransform;
        titleText = UiKit.label(inner, "SuperBoplBattle", 44f, Color.white, TextAlignmentOptions.Center);
        anchorTop(titleText.rectTransform, new Vector2(0f, -28f), new Vector2(900f, 64f));
        var credit = UiKit.label(inner, "by SuperStas0", 22f, UiKit.dark, TextAlignmentOptions.MidlineLeft);
        credit.rectTransform.anchorMin = credit.rectTransform.anchorMax = credit.rectTransform.pivot = Vector2.zero;
        credit.rectTransform.anchoredPosition = new Vector2(48f, 22f);
        credit.rectTransform.sizeDelta = new Vector2(400f, 36f);
        var version = UiKit.label(inner, "v" + Plugin.version, 22f, UiKit.dark, TextAlignmentOptions.MidlineRight);
        version.rectTransform.anchorMin = version.rectTransform.anchorMax = version.rectTransform.pivot = new Vector2(1f, 0f);
        version.rectTransform.anchoredPosition = new Vector2(-48f, 22f);
        version.rectTransform.sizeDelta = new Vector2(400f, 36f);
        var close = UiKit.button(inner, "Close", "X", 30f, () => setOpen(false));
        close.anchorMin = close.anchorMax = close.pivot = new Vector2(1f, 1f);
        close.anchoredPosition = new Vector2(-28f, -24f);
        close.sizeDelta = new Vector2(56f, 56f);
        var backRect = UiKit.button(inner, "Back", "<", 30f, () => showPage(0));
        backRect.anchorMin = backRect.anchorMax = backRect.pivot = new Vector2(0f, 1f);
        backRect.anchoredPosition = new Vector2(28f, -24f);
        backRect.sizeDelta = new Vector2(56f, 56f);
        back = backRect.gameObject;

        var content = UiKit.rect("Content", inner);
        UiKit.stretch(content, Vector2.zero, Vector2.one);
        content.offsetMin = new Vector2(40f, 72f);
        content.offsetMax = new Vector2(-40f, -120f);
        mainPage = content.gameObject;
        for (var i = 1; i < 3; i++) {
            var divider = UiKit.rect("Divider", content);
            divider.anchorMin = new Vector2(i / 3f, 0f);
            divider.anchorMax = new Vector2(i / 3f, 1f);
            divider.offsetMin = new Vector2(-2f, 8f);
            divider.offsetMax = new Vector2(2f, -8f);
            UiKit.fill(divider, new Color(UiKit.border.r, UiKit.border.g, UiKit.border.b, 0.45f));
        }
        column(content, 0, "General", SettingsEntries.general());
        column(content, 1, "Match", SettingsEntries.match());
        var super = column(content, 2, "Super", SettingsEntries.super());
        var randomizer = UiKit.button(super, "Randomizer", "Randomizer", 28f, () => showPage(1));
        randomizer.anchorMin = new Vector2(0f, 0f);
        randomizer.anchorMax = new Vector2(1f, 0f);
        randomizer.pivot = new Vector2(0.5f, 0f);
        randomizer.offsetMin = new Vector2(0f, 10f);
        randomizer.offsetMax = new Vector2(0f, 66f);
        UiKit.fit(randomizer.GetComponentInChildren<TextMeshProUGUI>(), 14f, 28f);

        var other = UiKit.rect("Randomizer", inner);
        UiKit.stretch(other, Vector2.zero, Vector2.one);
        other.offsetMin = new Vector2(40f, 72f);
        other.offsetMax = new Vector2(-40f, -120f);
        var note = UiKit.label(other, "Nothing here yet", 28f, UiKit.dark, TextAlignmentOptions.Center);
        UiKit.stretch(note.rectTransform, Vector2.zero, Vector2.one);
        randomizerPage = other.gameObject;
        showPage(0);
        panel.SetActive(false);
        blocker.SetActive(false);

        buttonRect = UiKit.rect("Button", root.transform);
        buttonRect.anchorMin = buttonRect.anchorMax = buttonRect.pivot = new Vector2(1f, 1f);
        buttonRect.anchoredPosition = new Vector2(-24f, -24f);
        buttonRect.sizeDelta = new Vector2(64f, 64f);
        var icon = buttonRect.gameObject.AddComponent<RawImage>();
        icon.texture = loadIcon();
        var button = buttonRect.gameObject.AddComponent<Button>();
        button.targetGraphic = icon;
        var colors = button.colors;
        colors.normalColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        colors.highlightedColor = Color.white;
        colors.pressedColor = new Color(0.65f, 0.65f, 0.65f, 1f);
        button.colors = colors;
        button.onClick.AddListener(() => setOpen(!open));
    }

    private static void anchorTop(RectTransform item, Vector2 position, Vector2 size) {
        item.anchorMin = item.anchorMax = item.pivot = new Vector2(0.5f, 1f);
        item.anchoredPosition = position;
        item.sizeDelta = size;
    }

    private RectTransform column(RectTransform content, int index, string name, SettingsEntry[] items) {
        var column = UiKit.rect(name, content);
        UiKit.stretch(column, new Vector2(index / 3f, 0f), new Vector2((index + 1) / 3f, 1f));
        column.offsetMin = new Vector2(30f, 0f);
        column.offsetMax = new Vector2(-30f, 0f);
        var header = UiKit.label(column, name, 34f, UiKit.yellow, TextAlignmentOptions.Center);
        header.rectTransform.anchorMin = new Vector2(0f, 1f);
        header.rectTransform.anchorMax = new Vector2(1f, 1f);
        header.rectTransform.pivot = new Vector2(0.5f, 1f);
        header.rectTransform.anchoredPosition = Vector2.zero;
        header.rectTransform.sizeDelta = new Vector2(0f, 48f);
        var top = 72f;
        foreach (var item in items) {
            var height = item.wide ? 80f : 44f;
            row(column, item, top, height);
            top += height + 14f;
        }
        return column;
    }

    private void row(RectTransform column, SettingsEntry entry, float top, float height) {
        var row = UiKit.rect(entry.label, column);
        row.anchorMin = new Vector2(0f, 1f);
        row.anchorMax = new Vector2(1f, 1f);
        row.pivot = new Vector2(0.5f, 1f);
        row.anchoredPosition = new Vector2(0f, -top);
        row.sizeDelta = new Vector2(0f, height);
        var name = UiKit.label(row, entry.label, 22f, Color.white, TextAlignmentOptions.MidlineLeft);
        name.margin = new Vector4(0f, 0f, 10f, 0f);
        UiKit.fit(name, 12f, 22f);
        var area = UiKit.rect("Control", row);
        if (entry.wide) {
            name.rectTransform.anchorMin = new Vector2(0f, 1f);
            name.rectTransform.anchorMax = new Vector2(entry.kind == EntryKind.Track ? 0.56f : 1f, 1f);
            name.rectTransform.pivot = new Vector2(0.5f, 1f);
            name.rectTransform.anchoredPosition = Vector2.zero;
            name.rectTransform.sizeDelta = new Vector2(0f, 32f);
            area.anchorMin = Vector2.zero;
            area.anchorMax = new Vector2(1f, 0f);
            area.offsetMin = Vector2.zero;
            area.offsetMax = new Vector2(0f, 44f);
        }
        else {
            UiKit.stretch(name.rectTransform, Vector2.zero, new Vector2(entry.share, 1f));
            UiKit.stretch(area, new Vector2(entry.share + 0.02f, 0f), Vector2.one);
        }
        refreshers.Add(Controls.build(area, entry));
    }

    private void setOpen(bool value) {
        if (panel == null || open == value) return;
        open = value;
        panel.SetActive(value);
        blocker.SetActive(value);
        if (value) {
            showPage(0);
            var map = MenuInputHandler.Instance;
            mapWasEnabled = map != null && map.MenuMap.enabled;
            if (mapWasEnabled) map.MenuMap.Disable();
            restoreMap = false;
        }
        else {
            closedFrame = Time.frameCount;
            restoreMap = true;
            Settings.Get().Save();
            Persist.write();
        }
    }

    private void showPage(int index) {
        page = index;
        mainPage.SetActive(index == 0);
        randomizerPage.SetActive(index == 1);
        back.SetActive(index != 0);
        titleText.text = index == 0 ? "SuperBoplBattle" : "Randomizer";
        refresh();
    }

    private void refresh() {
        foreach (var item in refreshers) {
            item();
        }
    }

    private static Texture2D loadIcon() {
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("icon.png")) {
            using (var memory = new MemoryStream()) {
                stream.CopyTo(memory);
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                texture.LoadImage(memory.ToArray());
                texture.filterMode = FilterMode.Bilinear;
                texture.wrapMode = TextureWrapMode.Clamp;
                return texture;
            }
        }
    }
}
