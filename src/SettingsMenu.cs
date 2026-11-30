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
    private readonly List<SettingsEntry> entries = new List<SettingsEntry>();
    private readonly List<TextMeshProUGUI> values = new List<TextMeshProUGUI>();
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
        if (closePressed()) setOpen(false);
        else refresh();
    }

    private static bool closePressed() {
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) return true;
        foreach (var pad in Gamepad.all) {
            if (pad.bButton.wasPressedThisFrame) return true;
        }
        return false;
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
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var blockerRect = UiKit.rect("Blocker", root.transform);
        UiKit.stretch(blockerRect, Vector2.zero, Vector2.one);
        blockerRect.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.4f);
        blockerRect.gameObject.AddComponent<Button>().onClick.AddListener(() => setOpen(false));
        blocker = blockerRect.gameObject;

        Image panelFill;
        var panelRect = UiKit.frame(root.transform, "Panel", UiKit.panelFill, 8f, out panelFill);
        UiKit.stretch(panelRect, new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.9f));
        panel = panelRect.gameObject;
        var inner = panelFill.rectTransform;
        var title = UiKit.label(inner, "SuperBoplBattle", 44f, Color.white, TextAlignmentOptions.MidlineLeft);
        anchorTop(title.rectTransform, new Vector2(48f, -28f), new Vector2(900f, 64f));
        var hint = UiKit.label(inner, "Esc or B to close", 24f, UiKit.dark, TextAlignmentOptions.MidlineLeft);
        hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = hint.rectTransform.pivot = Vector2.zero;
        hint.rectTransform.anchoredPosition = new Vector2(48f, 28f);
        hint.rectTransform.sizeDelta = new Vector2(600f, 40f);

        var content = UiKit.rect("Content", inner);
        UiKit.stretch(content, Vector2.zero, Vector2.one);
        content.offsetMin = new Vector2(48f, 80f);
        content.offsetMax = new Vector2(-48f, -120f);
        column(content, 0, "General", SettingsEntries.general());
        column(content, 1, "Match", SettingsEntries.match());
        column(content, 2, "Super", SettingsEntries.super());
        panel.SetActive(false);
        blocker.SetActive(false);

        var buttonRect = UiKit.rect("Button", root.transform);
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
        item.anchorMin = item.anchorMax = item.pivot = new Vector2(0f, 1f);
        item.anchoredPosition = position;
        item.sizeDelta = size;
    }

    private void column(RectTransform content, int index, string name, SettingsEntry[] items) {
        var column = UiKit.rect(name, content);
        UiKit.stretch(column, new Vector2(index / 3f, 0f), new Vector2((index + 1) / 3f, 1f));
        column.offsetMin = new Vector2(12f, 0f);
        column.offsetMax = new Vector2(-12f, 0f);
        var header = UiKit.label(column, name, 34f, UiKit.yellow, TextAlignmentOptions.MidlineLeft);
        header.rectTransform.anchorMin = new Vector2(0f, 1f);
        header.rectTransform.anchorMax = new Vector2(1f, 1f);
        header.rectTransform.pivot = new Vector2(0.5f, 1f);
        header.rectTransform.anchoredPosition = Vector2.zero;
        header.rectTransform.sizeDelta = new Vector2(0f, 48f);
        for (var i = 0; i < items.Length; i++) {
            row(column, items[i], 64f + i * 68f);
        }
    }

    private void row(RectTransform column, SettingsEntry entry, float top) {
        var row = UiKit.rect(entry.label, column);
        row.anchorMin = new Vector2(0f, 1f);
        row.anchorMax = new Vector2(1f, 1f);
        row.pivot = new Vector2(0.5f, 1f);
        row.anchoredPosition = new Vector2(0f, -top);
        row.sizeDelta = new Vector2(0f, 56f);
        var name = UiKit.label(row, entry.label, 26f, Color.white, TextAlignmentOptions.MidlineLeft);
        UiKit.stretch(name.rectTransform, Vector2.zero, Vector2.one);
        name.rectTransform.offsetMax = new Vector2(-274f, 0f);

        var next = UiKit.button(row, "Next", ">", 28f, () => entry.step(1));
        place(next, 0f, 44f);
        Image valueFill;
        var valueRect = UiKit.frame(row, "Value", UiKit.pillFill, 5f, out valueFill);
        place(valueRect, 48f, 170f);
        var value = UiKit.label(valueFill.transform, entry.value(), 22f, UiKit.dark, TextAlignmentOptions.Center);
        UiKit.stretch(value.rectTransform, Vector2.zero, Vector2.one);
        var previous = UiKit.button(row, "Previous", "<", 28f, () => entry.step(-1));
        place(previous, 222f, 44f);
        entries.Add(entry);
        values.Add(value);
    }

    private static void place(RectTransform item, float fromRight, float width) {
        item.anchorMin = item.anchorMax = item.pivot = new Vector2(1f, 0.5f);
        item.anchoredPosition = new Vector2(-fromRight, 0f);
        item.sizeDelta = new Vector2(width, 56f);
    }

    private void setOpen(bool value) {
        if (panel == null || open == value) return;
        open = value;
        panel.SetActive(value);
        blocker.SetActive(value);
        if (value) {
            refresh();
            var map = MenuInputHandler.Instance;
            mapWasEnabled = map != null && map.MenuMap.enabled;
            if (mapWasEnabled) map.MenuMap.Disable();
            restoreMap = false;
        }
        else {
            closedFrame = Time.frameCount;
            restoreMap = true;
            Settings.Get().Save();
        }
    }

    private void refresh() {
        for (var i = 0; i < entries.Count; i++) {
            values[i].text = entries[i].value();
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
