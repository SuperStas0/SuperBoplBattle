using System.IO;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class SettingsMenu : MonoBehaviour {
    private static readonly Color panelColor = new Color(0.09f, 0.09f, 0.11f, 0.96f);
    private static readonly Color choiceColor = new Color(0.2f, 0.2f, 0.24f, 1f);
    private static readonly Color chosenColor = new Color(0.45f, 0.45f, 0.62f, 1f);

    private GameObject root;
    private GameObject blocker;
    private GameObject panel;
    private GameObject ownEvents;
    private Image[] choices;
    private TMP_FontAsset font;
    private int checkedScene = -1;
    private bool inMenuScene;
    private bool failed;

    private void Awake() {
        SceneManager.sceneLoaded += (scene, mode) => {
            if (ownEvents != null) Destroy(ownEvents);
        };
    }

    private void Update() {
        if (failed) return;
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
        if (panel.activeSelf) refresh();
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
        blockerRect.anchorMin = Vector2.zero;
        blockerRect.anchorMax = Vector2.one;
        blockerRect.offsetMin = Vector2.zero;
        blockerRect.offsetMax = Vector2.zero;
        blockerRect.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.4f);
        blockerRect.gameObject.AddComponent<Button>().onClick.AddListener(() => setOpen(false));
        blocker = blockerRect.gameObject;

        var panelRect = corner("Panel", root.transform, new Vector2(-24f, -96f), new Vector2(480f, 190f));
        panelRect.gameObject.AddComponent<Image>().color = panelColor;
        panel = panelRect.gameObject;
        text(panelRect, "SuperBoplBattle", 34f, new Vector2(24f, -20f), new Vector2(432f, 48f), TextAlignmentOptions.Left);
        text(panelRect, "Abilities amount", 28f, new Vector2(24f, -100f), new Vector2(240f, 48f), TextAlignmentOptions.Left);
        choices = new Image[3];
        for (var i = 0; i < 3; i++) {
            var amount = i + 1;
            var choiceRect = rect("Choice" + amount, panelRect);
            choiceRect.anchorMin = choiceRect.anchorMax = choiceRect.pivot = new Vector2(1f, 1f);
            choiceRect.anchoredPosition = new Vector2(-24f - (2 - i) * 64f, -100f);
            choiceRect.sizeDelta = new Vector2(56f, 48f);
            choices[i] = choiceRect.gameObject.AddComponent<Image>();
            choiceRect.gameObject.AddComponent<Button>().onClick.AddListener(() => choose(amount));
            var label = text(choiceRect, amount.ToString(), 28f, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            label.anchorMin = Vector2.zero;
            label.anchorMax = Vector2.one;
            label.offsetMin = Vector2.zero;
            label.offsetMax = Vector2.zero;
        }

        var buttonRect = corner("Button", root.transform, new Vector2(-24f, -24f), new Vector2(56f, 56f));
        var icon = buttonRect.gameObject.AddComponent<RawImage>();
        icon.texture = loadIcon();
        var button = buttonRect.gameObject.AddComponent<Button>();
        button.targetGraphic = icon;
        var colors = button.colors;
        colors.normalColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        colors.highlightedColor = Color.white;
        colors.pressedColor = new Color(0.65f, 0.65f, 0.65f, 1f);
        button.colors = colors;
        button.onClick.AddListener(() => setOpen(!panel.activeSelf));
        setOpen(false);
    }

    private void setOpen(bool open) {
        if (panel == null) return;
        panel.SetActive(open);
        blocker.SetActive(open);
        if (open) refresh();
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
                var texture = new Texture2D(2, 2);
                texture.LoadImage(memory.ToArray());
                return texture;
            }
        }
    }

    private static RectTransform rect(string name, Transform parent) {
        var item = new GameObject(name, typeof(RectTransform));
        item.transform.SetParent(parent, false);
        return item.GetComponent<RectTransform>();
    }

    private static RectTransform corner(string name, Transform parent, Vector2 position, Vector2 size) {
        var item = rect(name, parent);
        item.anchorMin = item.anchorMax = item.pivot = new Vector2(1f, 1f);
        item.anchoredPosition = position;
        item.sizeDelta = size;
        return item;
    }

    private RectTransform text(RectTransform parent, string value, float size, Vector2 position, Vector2 area, TextAlignmentOptions alignment) {
        var item = rect("Text", parent);
        item.anchorMin = item.anchorMax = item.pivot = new Vector2(0f, 1f);
        item.anchoredPosition = position;
        item.sizeDelta = area;
        var label = item.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = value;
        label.fontSize = size;
        label.alignment = alignment;
        label.color = Color.white;
        label.raycastTarget = false;
        return item;
    }
}
