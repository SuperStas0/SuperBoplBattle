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
    private const int cardRows = 6;
    private const float cardHeight = 96f;
    private const float cardGap = 12f;
    private const float cardSplit = 0.5f;
    private const float stackedSplit = 0.45f;
    private const int bandColumns = 4;
    private const float holdLimit = 3f;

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
    private BansPage bans;
    private PresetsPopup presets;
    private HelpPopup help;
    private RectTransform mainArea;
    private GameObject back;
    private GameObject reset;
    private GameObject displayHolder;
    private TextMeshProUGUI titleText;
    private int page;
    private int lastMoves;
    private bool pointerMode;
    private readonly List<System.Action> refreshers = new List<System.Action>();
    private readonly List<Focus> headers = new List<Focus>();
    private RectTransform generalColumn;
    private readonly PadNav nav = new PadNav();
    private static bool comboLocked;
    private int checkedScene = -1;
    private bool inMenuScene;
    private bool failed;
    private bool mapWasEnabled;
    private bool restoreMap;
    private bool inRound;
    private bool roundPaused;
    private readonly Dictionary<Player, bool> ignored = new Dictionary<Player, bool>();
    private float holdClock;

    public static bool blocking {
        get {
            return open || closedFrame == Time.frameCount;
        }
    }

    public static bool scoreScreen {
        get {
            if (GameLobby.isOnlineGame || GameLobby.isPlayingAReplay || ScoreInput.stale) return false;
            var canvas = WinnerTriangleCanvas.instance;
            return canvas != null && canvas.charStatsList != null && canvas.charStatsList.isActiveAndEnabled;
        }
    }

    public static void show() {
        if (instance != null) instance.setOpen(true);
    }

    private void Awake() {
        instance = this;
        SceneManager.sceneLoaded += (scene, mode) => {
            if (ownEvents != null) Destroy(ownEvents);
            ScoreFreeze.set(false);
            releaseInputs();
        };
    }

    private void Update() {
        Persist.tick(open && pointerHeld());
        if (ignored.Count > 0 && !open) {
            holdClock += Time.unscaledDeltaTime;
            if (!inputHeld() || holdClock > holdLimit) releaseInputs();
        }
        if (failed) return;
        var combo = comboPressed();
        if (restoreMap && !backHeld()) {
            restoreMap = false;
            if (mapWasEnabled && MenuInputHandler.Instance != null) MenuInputHandler.Instance.MenuMap.Enable();
        }
        var scene = SceneManager.GetActiveScene();
        if (scene.handle != checkedScene) {
            checkedScene = scene.handle;
            inMenuScene = scene.name != "ChSelect_online" && FindObjectOfType<GameSessionHandler>(true) == null && (FindObjectOfType<MainMenu>(true) != null || FindObjectOfType<CharacterSelectHandler>(true) != null);
        }
        inRound = !inMenuScene && Round.local && Round.current != null && !scoreScreen;
        if (!inRound && !open && PendingSettings.waiting) PendingSettings.apply();
        var show = (inMenuScene && GameSession.inMenus || scoreScreen || inRound) && !PauseMenu.open && Settings.Get() != null && LocalizedText.localizationTable != null;
        if (show && root == null) build();
        ScoreFreeze.set(show && open && scoreScreen && ScoreInput.loading);
        if (root == null) return;
        if (root.activeSelf != show) root.SetActive(show);
        if (!show) {
            setOpen(false);
            return;
        }
        if (buttonRect.gameObject.activeSelf != (!open && !inRound)) buttonRect.gameObject.SetActive(!open && !inRound);
        if (EventSystem.current == null && ownEvents == null) ownEvents = new GameObject("SuperBoplBattleEvents", typeof(EventSystem), typeof(InputSystemUIInputModule));
        var tab = (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame) || combo;
        if (!open) {
            if (tab && closedFrame != Time.frameCount) setOpen(true);
            return;
        }
        if (tab) {
            setOpen(false);
            return;
        }
        if (closePressed()) {
            if (presets.open) presets.close();
            else if (page != 0) showPage(0);
            else setOpen(false);
        }
        else {
            nav.update();
            refresh();
            updateHelp();
        }
    }

    private void updateHelp() {
        var mouse = Mouse.current;
        if (mouse != null && mouse.delta.ReadValue().sqrMagnitude > 0.5f) pointerMode = true;
        if (nav.moves != lastMoves) {
            lastMoves = nav.moves;
            pointerMode = false;
        }
        var target = pointerMode && mouse != null ? nav.at(mouse.position.ReadValue()) : nav.focus;
        if (page == 0 && !presets.open) {
            if (pointerMode && mouse != null) {
                var header = headerAt(mouse.position.ReadValue());
                if (header != null) target = header;
            }
            if (target != null && target.rect.IsChildOf(generalColumn)) target = headers[0];
        }
        help.update(target, Features.help.Value, pointerMode);
        if (page == 2) bans.update(target);
    }

    private Focus headerAt(Vector2 point) {
        foreach (var header in headers) {
            if (RectTransformUtility.RectangleContainsScreenPoint(header.rect, point, null)) return header;
        }
        return null;
    }

    private void LateUpdate() {
        if (failed || root == null || !root.activeSelf || buttonRect == null || !inMenuScene) return;
        LabelShift.run(buttonRect);
    }

    private static bool comboPressed() {
        var left = false;
        var right = false;
        foreach (var pad in Gamepad.all) {
            left |= pad.leftTrigger.isPressed;
            right |= pad.rightTrigger.isPressed;
        }
        if (!left && !right) {
            comboLocked = false;
            return false;
        }
        if (!left || !right || comboLocked) return false;
        comboLocked = true;
        return true;
    }

    private static bool closePressed() {
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) return true;
        foreach (var pad in Gamepad.all) {
            if (pad.bButton.wasPressedThisFrame) return true;
        }
        return false;
    }

    private void OnApplicationQuit() {
        if (!open && PendingSettings.waiting) PendingSettings.apply();
        Persist.flush();
    }

    private static bool pointerHeld() {
        var mouse = Mouse.current;
        return mouse != null && mouse.leftButton.isPressed;
    }

    private static bool inputHeld() {
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.anyKey.isPressed) return true;
        var mouse = Mouse.current;
        if (mouse != null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.middleButton.isPressed)) return true;
        foreach (var pad in Gamepad.all) {
            if (pad.buttonSouth.isPressed || pad.buttonEast.isPressed || pad.buttonNorth.isPressed || pad.buttonWest.isPressed) return true;
            if (pad.leftTrigger.isPressed || pad.rightTrigger.isPressed || pad.leftShoulder.isPressed || pad.rightShoulder.isPressed) return true;
            if (pad.startButton.isPressed || pad.selectButton.isPressed) return true;
        }
        return false;
    }

    private void pauseRound() {
        roundPaused = true;
        if (ignored.Count == 0) {
            foreach (var player in PlayerHandler.Get().PlayerList()) {
                ignored[player] = player.ignoreAllInputs;
                player.ignoreAllInputs = true;
            }
        }
        holdClock = 0f;
        Time.timeScale = 0f;
        InputUpdater.PauseAllRumble();
        PendingSettings.open();
    }

    private void resumeRound() {
        roundPaused = false;
        PendingSettings.close();
        Time.timeScale = 1f;
    }

    private void releaseInputs() {
        foreach (var pair in ignored) {
            if (pair.Key != null) pair.Key.ignoreAllInputs = pair.Value;
        }
        ignored.Clear();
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
        UiKit.stretch(panelRect, new Vector2(0.017f, 0.017f), new Vector2(0.983f, 0.983f));
        panel = panelRect.gameObject;
        var inner = panelFill.rectTransform;
        titleText = UiKit.label(inner, "SuperBoplBattle", 44f, Color.white, TextAlignmentOptions.Center);
        anchorTop(titleText.rectTransform, new Vector2(0f, -28f), new Vector2(900f, 64f));
        var credit = UiKit.label(inner, "by SuperStas0", 22f, UiKit.dark, TextAlignmentOptions.MidlineLeft);
        credit.rectTransform.anchorMin = credit.rectTransform.anchorMax = credit.rectTransform.pivot = Vector2.zero;
        credit.rectTransform.anchoredPosition = new Vector2(48f, 22f);
        credit.rectTransform.sizeDelta = new Vector2(400f, 36f);
        var version = UiKit.label(inner, Plugin.version, 22f, UiKit.dark, TextAlignmentOptions.MidlineRight);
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
        content.offsetMin = new Vector2(40f, 66f);
        content.offsetMax = new Vector2(-40f, -96f);
        mainPage = content.gameObject;
        mainArea = content;
        for (var i = 1; i < 3; i++) {
            var divider = UiKit.rect("Divider", content);
            divider.anchorMin = new Vector2(i / 3f, 0f);
            divider.anchorMax = new Vector2(i / 3f, 1f);
            divider.offsetMin = new Vector2(-2f, 8f);
            divider.offsetMax = new Vector2(2f, -8f);
            UiKit.fill(divider, new Color(UiKit.border.r, UiKit.border.g, UiKit.border.b, 0.45f));
        }
        generalColumn = column(content, 0, 3, "General", SettingsEntries.general(), 14f, 44f, 80f);
        column(content, 1, 3, "Match", SettingsEntries.match(), 5f, 40f, 70f);
        var super = column(content, 2, 3, "Super", SettingsEntries.super(), 14f, 44f, 80f);
        bottomButton(super, "Ability bans", "Ability bans page", 62f, () => showPage(2), () => Features.bans.Value, "Disabled by the Ability bans switch");
        bottomButton(super, "Randomizer", "Randomizer page", 10f, () => showPage(1), null, null);

        var other = UiKit.rect("Randomizer", inner);
        UiKit.stretch(other, Vector2.zero, Vector2.one);
        other.offsetMin = new Vector2(40f, 66f);
        other.offsetMax = new Vector2(-40f, -96f);
        randomizerPage = other.gameObject;
        var cards = SettingsEntries.randomizer();
        for (var i = 0; i < cards.Length; i++) {
            randomRow(other, cards[i], i % 2, i / 2 * (cardHeight + cardGap));
        }
        propertyBand(other, cardRows * (cardHeight + cardGap) + 2f);
        bans = new BansPage(inner, nav);
        var resetAction = new System.Action(() => {
            if (page == 0) Features.resetMatch();
            else Rando.reset();
        });
        var resetRect = UiKit.button(inner, "Reset", "Reset", 28f, () => resetAction());
        resetRect.anchorMin = resetRect.anchorMax = resetRect.pivot = new Vector2(1f, 1f);
        resetRect.anchoredPosition = new Vector2(-96f, -24f);
        resetRect.sizeDelta = new Vector2(160f, 56f);
        UiKit.fit(resetRect.GetComponentInChildren<TextMeshProUGUI>(), 14f, 28f);
        reset = resetRect.gameObject;
        nav.addButton(resetRect, resetAction, "Reset match", null, () => page == 0);
        nav.addButton(resetRect, resetAction, "Reset randomizer", null, () => page == 1);
        var holder = UiKit.rect("Display", inner);
        holder.anchorMin = holder.anchorMax = holder.pivot = new Vector2(0f, 1f);
        holder.anchoredPosition = new Vector2(104f, -30f);
        holder.sizeDelta = new Vector2(430f, 44f);
        var displaySwitch = UiKit.rect("Switch", holder);
        displaySwitch.anchorMin = displaySwitch.anchorMax = displaySwitch.pivot = new Vector2(0f, 0.5f);
        displaySwitch.anchoredPosition = Vector2.zero;
        displaySwitch.sizeDelta = new Vector2(96f, 44f);
        var displayEntry = SettingsEntries.display();
        refreshers.Add(Controls.build(displaySwitch, displayEntry));
        nav.add(holder, displayEntry, null);
        var displayLabel = UiKit.label(holder, "Display randomizations", 22f, Color.white, TextAlignmentOptions.MidlineLeft);
        UiKit.stretch(displayLabel.rectTransform, Vector2.zero, Vector2.one);
        displayLabel.rectTransform.offsetMin = new Vector2(112f, 0f);
        UiKit.fit(displayLabel, 12f, 22f);
        displayHolder = holder.gameObject;
        var helpHolder = UiKit.rect("Help", inner);
        helpHolder.anchorMin = helpHolder.anchorMax = helpHolder.pivot = new Vector2(0.5f, 0f);
        helpHolder.anchoredPosition = new Vector2(-100f, 18f);
        helpHolder.sizeDelta = new Vector2(220f, 44f);
        var helpEntry = SettingsEntries.help();
        refreshers.Add(Controls.build(switchAt(helpHolder, 0f), helpEntry));
        nav.add(helpHolder, helpEntry, null);
        var helpLabel = UiKit.label(helpHolder, "Help", 22f, Color.white, TextAlignmentOptions.MidlineLeft);
        UiKit.stretch(helpLabel.rectTransform, Vector2.zero, Vector2.one);
        helpLabel.rectTransform.offsetMin = new Vector2(112f, 0f);
        UiKit.fit(helpLabel, 12f, 22f);
        var presetsRect = UiKit.button(inner, "Presets", "Presets", 24f, () => presets.show());
        presetsRect.anchorMin = presetsRect.anchorMax = presetsRect.pivot = new Vector2(0.5f, 0f);
        presetsRect.anchoredPosition = new Vector2(110f, 18f);
        presetsRect.sizeDelta = new Vector2(160f, 44f);
        UiKit.fit(presetsRect.GetComponentInChildren<TextMeshProUGUI>(), 14f, 24f);
        nav.addButton(presetsRect, () => presets.show(), "Presets", null, null);
        presets = new PresetsPopup(inner, nav);
        nav.build(inner);
        help = new HelpPopup((RectTransform)root.transform);
        showPage(0);
        panel.SetActive(false);
        blocker.SetActive(false);

        buttonRect = UiKit.rect("Button", root.transform);
        buttonRect.anchorMin = buttonRect.anchorMax = buttonRect.pivot = new Vector2(1f, 1f);
        buttonRect.anchoredPosition = new Vector2(-24f, -24f);
        buttonRect.sizeDelta = new Vector2(96f, 96f);
        UiKit.fill(buttonRect, Color.white, 22);
        buttonRect.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        var iconRect = UiKit.rect("Icon", buttonRect);
        UiKit.stretch(iconRect, Vector2.zero, Vector2.one);
        var icon = iconRect.gameObject.AddComponent<RawImage>();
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

    private RectTransform column(RectTransform content, int index, int count, string name, SettingsEntry[] items, float gap, float narrowHeight, float wideHeight) {
        var column = UiKit.rect(name, content);
        UiKit.stretch(column, new Vector2(index / (float)count, 0f), new Vector2((index + 1f) / count, 1f));
        column.offsetMin = new Vector2(30f, 0f);
        column.offsetMax = new Vector2(-30f, 0f);
        var header = UiKit.label(column, name, 34f, UiKit.yellow, TextAlignmentOptions.Center);
        header.rectTransform.anchorMin = new Vector2(0f, 1f);
        header.rectTransform.anchorMax = new Vector2(1f, 1f);
        header.rectTransform.pivot = new Vector2(0.5f, 1f);
        header.rectTransform.anchoredPosition = Vector2.zero;
        header.rectTransform.sizeDelta = new Vector2(0f, 48f);
        var category = new Focus();
        category.rect = header.rectTransform;
        category.key = name;
        headers.Add(category);
        var accent = UiKit.rect("Accent", column);
        accent.anchorMin = accent.anchorMax = accent.pivot = new Vector2(0.5f, 1f);
        accent.anchoredPosition = new Vector2(0f, -54f);
        accent.sizeDelta = new Vector2(64f, 4f);
        UiKit.fill(accent, new Color(UiKit.yellow.r, UiKit.yellow.g, UiKit.yellow.b, 0.8f), 2);
        var top = 72f;
        foreach (var item in items) {
            var height = item.wide ? wideHeight : narrowHeight;
            row(column, item, top, height);
            top += height + gap;
        }
        return column;
    }

    private void bottomButton(RectTransform column, string label, string key, float bottom, System.Action action, System.Func<bool> enabled, string reason) {
        var item = UiKit.button(column, label, label, 24f, () => action());
        item.anchorMin = new Vector2(0f, 0f);
        item.anchorMax = new Vector2(1f, 0f);
        item.pivot = new Vector2(0.5f, 0f);
        item.offsetMin = new Vector2(0f, bottom);
        item.offsetMax = new Vector2(0f, bottom + 44f);
        UiKit.fit(item.GetComponentInChildren<TextMeshProUGUI>(), 14f, 24f);
        nav.addButton(item, action, key, null, enabled, reason == null ? null : new System.Func<string>(() => reason));
        if (enabled != null) gate(item, enabled, UiKit.panelFill);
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
        nav.add(row, entry, entry.enabled);
        if (entry.enabled != null) gate(row, entry.enabled, UiKit.panelFill);
    }

    private void gate(RectTransform target, System.Func<bool> enabled, Color background) {
        var group = target.gameObject.AddComponent<CanvasGroup>();
        var fade = target.gameObject.AddComponent<FlatFade>();
        fade.background = background;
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
    }

    private RectTransform holder(RectTransform parent, string name, float from, float to) {
        var item = UiKit.rect(name, parent);
        UiKit.stretch(item, new Vector2(from, 0f), new Vector2(to, 1f));
        return item;
    }

    private RectTransform slot(RectTransform parent, float from, float to) {
        var item = holder(parent, "Slider", from, to);
        item.offsetMin = new Vector2(8f, 12f);
        item.offsetMax = new Vector2(-8f, -12f);
        var area = UiKit.rect("Control", item);
        area.anchorMin = Vector2.zero;
        area.anchorMax = new Vector2(1f, 0f);
        area.offsetMin = Vector2.zero;
        area.offsetMax = new Vector2(0f, 44f);
        return area;
    }

    private RectTransform stackSlot(RectTransform parent, int index, int count, float split) {
        var item = UiKit.rect("Slider", parent);
        item.anchorMin = new Vector2(0f, 1f - (index + 1f) / count);
        item.anchorMax = new Vector2(1f, 1f - index / (float)count);
        item.offsetMin = new Vector2(8f, 0f);
        item.offsetMax = new Vector2(-8f, 0f);
        var area = UiKit.rect("Control", item);
        area.anchorMin = new Vector2(split, 0.5f);
        area.anchorMax = new Vector2(1f, 0.5f);
        area.offsetMin = new Vector2(0f, -20f);
        area.offsetMax = new Vector2(0f, 20f);
        return area;
    }

    private void propertyBand(RectTransform page, float top) {
        Image bandFill;
        var band = UiKit.frame(page, "Ability properties", UiKit.cardFill, 3f, out bandFill, 22, 19);
        band.anchorMin = new Vector2(0f, 1f);
        band.anchorMax = new Vector2(1f, 1f);
        band.pivot = new Vector2(0.5f, 1f);
        band.offsetMin = new Vector2(0f, -top - 116f);
        band.offsetMax = new Vector2(0f, -top);
        var entries = SettingsEntries.band();
        for (var i = 0; i < entries.Length; i++) {
            var from = (i % bandColumns) / (float)bandColumns;
            var cell = line(band, entries[i].label, 10f + i / bandColumns * 52f, from, from + 1f / bandColumns);
            cell.offsetMin = new Vector2(cell.offsetMin.x + 20f, cell.offsetMin.y);
            refreshers.Add(Controls.build(switchAt(cell, 0f), entries[i]));
            nav.add(cell, entries[i], null);
            var label = UiKit.label(cell, entries[i].label, 22f, i == entries.Length - 1 ? UiKit.yellow : Color.white, TextAlignmentOptions.MidlineLeft);
            UiKit.stretch(label.rectTransform, Vector2.zero, Vector2.one);
            label.rectTransform.offsetMin = new Vector2(112f, 0f);
            label.rectTransform.offsetMax = new Vector2(-12f, 0f);
            UiKit.fit(label, 12f, 22f);
        }
    }

    private static RectTransform line(RectTransform parent, string name, float top, float from, float to) {
        var item = UiKit.rect(name, parent);
        item.anchorMin = new Vector2(from, 1f);
        item.anchorMax = new Vector2(to, 1f);
        item.pivot = new Vector2(0.5f, 1f);
        item.anchoredPosition = new Vector2(0f, -top);
        item.sizeDelta = new Vector2(0f, 44f);
        return item;
    }

    private static RectTransform switchAt(RectTransform parent, float left) {
        var item = UiKit.rect("Switch", parent);
        item.anchorMin = item.anchorMax = item.pivot = new Vector2(0f, 0.5f);
        item.anchoredPosition = new Vector2(left, 0f);
        item.sizeDelta = new Vector2(96f, 44f);
        return item;
    }

    private void randomRow(RectTransform page, RandomRow item, int column, float top) {
        Image cardFill;
        var row = UiKit.frame(page, item.title, UiKit.cardFill, 3f, out cardFill, 22, 19);
        row.anchorMin = new Vector2(column * 0.5f, 1f);
        row.anchorMax = new Vector2(column * 0.5f + 0.5f, 1f);
        row.pivot = new Vector2(0.5f, 1f);
        row.offsetMin = new Vector2(column == 0 ? 0f : 12f, -top - cardHeight);
        row.offsetMax = new Vector2(column == 0 ? -12f : 0f, -top);

        var sliderless = item.sliders.Length == 0;
        var stacked = item.sliders.Length > 1;
        var split = sliderless ? 1f : stacked ? stackedSplit : cardSplit;
        var first = line(row, "Title", 5f, 0f, split);
        refreshers.Add(Controls.build(switchAt(first, 20f), item.master));
        nav.add(first, item.master, null);
        var title = UiKit.label(first, item.title, 24f, Color.white, TextAlignmentOptions.MidlineLeft);
        UiKit.stretch(title.rectTransform, Vector2.zero, Vector2.one);
        title.rectTransform.offsetMin = new Vector2(132f, 0f);
        title.rectTransform.offsetMax = new Vector2(-12f, 0f);
        UiKit.fit(title, 12f, 24f);

        var on = new System.Func<bool>(() => item.master.get() == 1);
        var second = line(row, "Option", 49f, 0f, split);
        if (item.sub != null) {
            item.sub.reason = masterReason;
            refreshers.Add(Controls.build(switchAt(second, 20f), item.sub));
            nav.add(second, item.sub, on);
            var label = UiKit.label(second, item.sub.label, 22f, Color.white, TextAlignmentOptions.MidlineLeft);
            UiKit.stretch(label.rectTransform, Vector2.zero, Vector2.one);
            label.rectTransform.offsetMin = new Vector2(132f, 0f);
            label.rectTransform.offsetMax = new Vector2(-12f, 0f);
            UiKit.fit(label, 12f, 22f);
            gate(second, on, UiKit.cardFill);
        }
        else if (item.info != null) {
            var info = UiKit.label(second, "", 22f, UiKit.yellow, TextAlignmentOptions.MidlineLeft);
            UiKit.stretch(info.rectTransform, Vector2.zero, Vector2.one);
            info.rectTransform.offsetMin = new Vector2(20f, 0f);
            info.rectTransform.offsetMax = new Vector2(-12f, 0f);
            UiKit.fit(info, 12f, 22f);
            var shown = "";
            refreshers.Add(() => {
                var text = item.info();
                if (text == shown) return;
                shown = text;
                info.text = text;
            });
            if (!sliderless) gate(second, on, UiKit.cardFill);
        }
        if (sliderless) return;

        var middle = holder(row, "Sliders", split + 0.02f, 1f);
        middle.offsetMax = new Vector2(-12f, 0f);
        var count = item.sliders.Length;
        for (var i = 0; i < count; i++) {
            var area = stacked ? stackSlot(middle, i, count, item.sliders[i].inlineSplit) : slot(middle, i / (float)count, (i + 1) / (float)count);
            refreshers.Add(Controls.build(area, item.sliders[i]));
            item.sliders[i].helpKey = item.master.helpKey;
            item.sliders[i].helpTitle = item.title;
            item.sliders[i].reason = masterReason;
            nav.add(area, item.sliders[i], on);
        }
        gate(middle, on, UiKit.cardFill);
    }

    private const string masterReason = "Disabled by the master switch";

    private void setOpen(bool value) {
        if (panel == null || open == value) return;
        open = value;
        presets.close();
        nav.clear();
        help.hide();
        panel.SetActive(value);
        blocker.SetActive(value);
        buttonRect.gameObject.SetActive(!value && !inRound);
        if (value) {
            if (inRound) pauseRound();
            showPage(page);
            var map = MenuInputHandler.Instance;
            mapWasEnabled = map != null && map.MenuMap.enabled;
            if (mapWasEnabled) map.MenuMap.Disable();
            restoreMap = false;
        }
        else {
            closedFrame = Time.frameCount;
            restoreMap = true;
            if (roundPaused) resumeRound();
            Settings.Get().Save();
            Persist.write();
        }
    }

    private void showPage(int index) {
        page = index;
        nav.chapters = index == 0 ? 3 : index == 2 ? 1 : 2;
        nav.cards = index == 1;
        nav.loose = index == 2;
        nav.area = index == 0 ? mainArea : null;
        nav.reset();
        help.hide();
        mainPage.SetActive(index == 0);
        randomizerPage.SetActive(index == 1);
        bans.setActive(index == 2);
        back.SetActive(index != 0);
        reset.SetActive(index <= 1);
        displayHolder.SetActive(index == 1);
        titleText.text = index == 0 ? "SuperBoplBattle" : index == 1 ? "Randomizer" : "Ability bans";
        if (index == 2) bans.update(null);
        refresh();
    }

    private void refresh() {
        foreach (var item in refreshers) {
            item();
        }
        presets.refresh();
    }

    private static Texture2D loadIcon() {
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("icon.png")) {
            using (var memory = new MemoryStream()) {
                stream.CopyTo(memory);
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                texture.LoadImage(memory.ToArray());
                clearBackground(texture);
                texture.filterMode = FilterMode.Trilinear;
                texture.wrapMode = TextureWrapMode.Clamp;
                return texture;
            }
        }
    }

    private const int outlineBrightness = 110;
    private const float backgroundBrightness = 230f;

    private static void clearBackground(Texture2D texture) {
        var width = texture.width;
        var height = texture.height;
        var pixels = texture.GetPixels32();
        var background = new bool[pixels.Length];
        var queue = new Queue<int>();
        for (var x = 0; x < width; x++) {
            queue.Enqueue(x);
            queue.Enqueue((height - 1) * width + x);
        }
        for (var y = 0; y < height; y++) {
            queue.Enqueue(y * width);
            queue.Enqueue(y * width + width - 1);
        }
        queue.Enqueue(height / 2 * width + width / 2);
        while (queue.Count > 0) {
            var index = queue.Dequeue();
            if (background[index] || brightness(pixels[index]) < outlineBrightness) continue;
            background[index] = true;
            var x = index % width;
            var y = index / width;
            if (x > 0) queue.Enqueue(index - 1);
            if (x < width - 1) queue.Enqueue(index + 1);
            if (y > 0) queue.Enqueue(index - width);
            if (y < height - 1) queue.Enqueue(index + width);
        }
        var cleared = new Color32[pixels.Length];
        for (var index = 0; index < pixels.Length; index++) {
            var x = index % width;
            var y = index / width;
            if (background[index]) cleared[index] = new Color32(0, 0, 0, 0);
            else if ((x > 0 && background[index - 1]) || (x < width - 1 && background[index + 1]) || (y > 0 && background[index - width]) || (y < height - 1 && background[index + width])) {
                var alpha = Mathf.Clamp01(1f - brightness(pixels[index]) / backgroundBrightness);
                cleared[index] = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(alpha * 255f));
            }
            else cleared[index] = pixels[index];
        }
        texture.SetPixels32(cleared);
        texture.Apply(true);
    }

    private static int brightness(Color32 pixel) {
        return Mathf.Max(pixel.r, Mathf.Max(pixel.g, pixel.b));
    }
}
