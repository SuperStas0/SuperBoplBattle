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
    private static readonly Color panelColor = new Color(0.09f, 0.09f, 0.11f, 0.96f);
    private static readonly Color choiceColor = new Color(0.2f, 0.2f, 0.24f, 1f);
    private static readonly Color chosenColor = new Color(0.45f, 0.45f, 0.62f, 1f);
    private static readonly Color hintColor = new Color(0.6f, 0.6f, 0.65f, 1f);

    private static bool open;
    private static int closedFrame = -1;

    private GameObject root;
    private GameObject blocker;
    private GameObject panel;
    private GameObject ownEvents;
    private Image[] choices;
    private TMP_FontAsset font;
    private int checkedScene = -1;
    private bool inMenuScene;
    private bool failed;
    private bool mapWasEnabled;
    private int restoreFrame = -1;

    public static bool blocking {
        get {
            return open || closedFrame == Time.frameCount;
        }
    }

    private void Awake() {
        SceneManager.sceneLoaded += (scene, mode) => {
            if (ownEvents != null) Destroy(ownEvents);
        };
    }

    private void Update() {
        if (failed) return;
        if (restoreFrame >= 0 && Time.frameCount >= restoreFrame) {
            restoreFrame = -1;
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
        font = LocalizedText.localizationTable.GetFont(Settings.Get().Language, false);
        root = new GameObject("SuperBoplBattleCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var blockerRect = rect("Blocker", root.transform);
        stretch(blockerRect, Vector2.zero, Vector2.one);
        blockerRect.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.4f);
        blockerRect.gameObject.AddComponent<Button>().onClick.AddListener(() => setOpen(false));
        blocker = blockerRect.gameObject;

        var panelRect = rect("Panel", root.transform);
        stretch(panelRect, new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.9f));
        panelRect.gameObject.AddComponent<Image>().color = panelColor;
        panel = panelRect.gameObject;
        text(panelRect, "SuperBoplBattle", 56f, new Vector2(48f, -36f), new Vector2(900f, 80f), TextAlignmentOptions.Left, Color.white);
        text(panelRect, "Esc or B to close", 30f, new Vector2(48f, 60f), new Vector2(600f, 44f), TextAlignmentOptions.Left, hintColor, true);
        text(panelRect, "Abilities amount", 40f, new Vector2(48f, -170f), new Vector2(520f, 64f), TextAlignmentOptions.Left, Color.white);
        choices = new Image[3];
        for (var i = 0; i < 3; i++) {
            var amount = i + 1;
            var choiceRect = rect("Choice" + amount, panelRect);
            choiceRect.anchorMin = choiceRect.anchorMax = choiceRect.pivot = new Vector2(0f, 1f);
            choiceRect.anchoredPosition = new Vector2(600f + i * 100f, -170f);
            choiceRect.sizeDelta = new Vector2(88f, 64f);
            choices[i] = choiceRect.gameObject.AddComponent<Image>();
            choiceRect.gameObject.AddComponent<Button>().onClick.AddListener(() => choose(amount));
            var label = text(choiceRect, amount.ToString(), 40f, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, Color.white);
            stretch(label, Vector2.zero, Vector2.one);
        }
        panel.SetActive(false);
        blocker.SetActive(false);

        var buttonRect = rect("Button", root.transform);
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
            restoreFrame = -1;
        }
        else {
            closedFrame = Time.frameCount;
            restoreFrame = Time.frameCount + 1;
        }
    }

    private void refresh() {
        var current = Settings.Get().NumberOfAbilities;
        for (var i = 0; i < choices.Length; i++) {
            choices[i].color = current == i + 1 ? chosenColor : choiceColor;
        }
    }

    private static void choose(int amount) {
        var settings = Settings.Get();
        settings.NumberOfAbilities = amount;
        settings.Save();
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

    private static RectTransform rect(string name, Transform parent) {
        var item = new GameObject(name, typeof(RectTransform));
        item.transform.SetParent(parent, false);
        return item.GetComponent<RectTransform>();
    }

    private static void stretch(RectTransform item, Vector2 min, Vector2 max) {
        item.anchorMin = min;
        item.anchorMax = max;
        item.offsetMin = Vector2.zero;
        item.offsetMax = Vector2.zero;
    }

    private RectTransform text(RectTransform parent, string value, float size, Vector2 position, Vector2 area, TextAlignmentOptions alignment, Color color, bool fromBottom = false) {
        var item = rect("Text", parent);
        var anchor = new Vector2(0f, fromBottom ? 0f : 1f);
        item.anchorMin = item.anchorMax = item.pivot = anchor;
        item.anchoredPosition = position;
        item.sizeDelta = area;
        var label = item.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = value;
        label.fontSize = size;
        label.alignment = alignment;
        label.color = color;
        label.raycastTarget = false;
        return item;
    }
}
