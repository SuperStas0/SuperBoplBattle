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
    private const float cardGap = 20f;
    private const float cardColumnGap = 24f;
    private const float holdLimit = 3f;
    private const float tabWidth = 240f;
    private const float tabGap = 16f;
    private const float warningRight = 24f;
    private const float warningTop = 140f;
    private const float warningWidth = 220f;
    private const float warningHeight = 560f;
    private const float warningSize = 20f;
    private const float warningPad = 10f;
    private const string menuKey = "SuperBoplBattle.menu";
    private const string vanillaText = "Match, ability and map settings are not available in vanilla lobbies";
    private const float mirrorInterval = 0.1f;
    private const float hostLabelSize = 30f;
    private const float hostLabelBottom = 20f;
    private static readonly string[] pageNames = new string[] { "General", "Match", "Abilities", "Maps" };

    private static SettingsMenu instance;
    public static bool open;
    private static int closedFrame = -1;

    private GameObject root;
    private GameObject blocker;
    private GameObject panel;
    private GameObject ownEvents;
    private RectTransform buttonRect;
    private RectTransform warningRect;
    private TextMeshProUGUI warning;
    private RectTransform hostBusyRect;
    private TextMeshProUGUI hostBusy;
    private string publishedMenu;
    private ulong menuLobby;
    private bool hostWasOpen;
    private bool mirrorOpened;
    private string mirrored;
    private float mirrorClock = -1f;
    private string shownWarning;
    private GameObject mainPage;
    private GameObject matchPage;
    private AbilitiesPage abilities;
    private MapsPage maps;
    private ScrollArea matchScroll;
    private Cards cards;
    private PresetsPopup presets;
    private ContactPopup contact;
    private HelpPopup help;
    private RectTransform mainArea;
    private GameObject reset;
    private GameObject hostNote;
    private GameObject vanillaNote;
    private readonly List<Button> tabs = new List<Button>();
    private int page;
    private int lastMoves;
    private bool pointerMode;
    private readonly List<System.Action> refreshers = new List<System.Action>();
    private readonly List<SettingsEntry> ranges = new List<SettingsEntry>();
    private readonly List<Focus> headers = new List<Focus>();
    private RectTransform generalColumn;
    private readonly PadNav nav = new PadNav();
    private static bool comboLocked;
    private int checkedScene = -1;
    private bool inMenuScene;
    private bool onlineLobby;
    private bool failed;
    private bool mapWasEnabled;
    private bool restoreMap;
    private bool inRound;
    private bool onlineGame;
    private bool onlineScores;
    private bool vanillaLobby;
    private bool roundPaused;
    private readonly Dictionary<Player, bool> ignored = new Dictionary<Player, bool>();
    private float holdClock;

    public static bool onlineScene;

    public static bool blocking {
        get {
            return open || closedFrame == Time.frameCount || OnlineScreen.typing || OnlineScreen.navigating || Chat.blocking;
        }
    }

    public static bool onlineHeld {
        get {
            return instance != null && instance.onlineGame && blocking;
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
        OnlineSync.tick();
        Desync.tick();
        CursorColor.tick();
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
            var game = FindObjectOfType<GameSessionHandler>(true) != null;
            onlineLobby = scene.name == "ChSelect_online";
            onlineScene = onlineLobby || game && GameLobby.isOnlineGame && !GameLobby.isPlayingAReplay;
            inMenuScene = !onlineLobby && !game && (FindObjectOfType<MainMenu>(true) != null || FindObjectOfType<CharacterSelectHandler>(true) != null);
        }
        var vanilla = onlineScene && !PublicLobby.currentModded;
        if (vanilla != vanillaLobby) {
            vanillaLobby = vanilla;
            if (root != null) showPage(page);
        }
        onlineGame = onlineScene && !onlineLobby;
        onlineScores = onlineGame && statsShown();
        inRound = !inMenuScene && Round.current != null && (Round.local && !scoreScreen || onlineGame && !onlineScores);
        if (!inRound && !open && PendingSettings.waiting) PendingSettings.apply();
        var show = (inMenuScene && GameSession.inMenus || onlineLobby || scoreScreen || onlineScores || inRound) && !PauseMenu.open && Settings.Get() != null && LocalizedText.localizationTable != null;
        if (show && root == null) build();
        ScoreFreeze.set(show && open && scoreScreen && ScoreInput.loading);
        if (root == null) return;
        maps.stream(page == 3 && open ? 8 : 2);
        if (root.activeSelf != show) root.SetActive(show);
        if (!show) {
            setOpen(false);
            mirror();
            return;
        }
        if (buttonRect.gameObject.activeSelf != (!open && !inRound)) buttonRect.gameObject.SetActive(!open && !inRound);
        updateWarning();
        mirror();
        if (EventSystem.current == null && ownEvents == null) ownEvents = new GameObject("SuperBoplBattleEvents", typeof(EventSystem), typeof(InputSystemUIInputModule));
        var tab = (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame) || combo;
        if (!open) {
            if (tab && closedFrame != Time.frameCount && !OnlineScreen.typing && !Chat.blocking) setOpen(true);
            return;
        }
        if (ValueField.busy) {
            refresh();
            return;
        }
        if (tab) {
            setOpen(false);
            return;
        }
        if (closePressed()) {
            if (presets.open) presets.close();
            else if (contact.open) contact.close();
            else setOpen(false);
        }
        else if (!presets.open && !contact.open && pagePressed() >= 0) {
            var target = pagePressed();
            AudioManager.Get().Play("navigateMenu");
            showPage(target);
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
        if (page == 0 && !presets.open && !contact.open) {
            if (pointerMode && mouse != null) {
                var header = headerAt(mouse.position.ReadValue());
                if (header != null) target = header;
            }
            if (target != null && target.rect.IsChildOf(generalColumn)) target = headers[0];
        }
        help.update(target, Features.help.Value, pointerMode);
        if (page == 2 && !vanillaLobby) abilities.update(target);
        if (page == 3 && !vanillaLobby) maps.update();
        if (page == 1 && !vanillaLobby) matchScroll.update();
    }

    private Focus headerAt(Vector2 point) {
        foreach (var header in headers) {
            if (RectTransformUtility.RectangleContainsScreenPoint(header.rect, point, null)) return header;
        }
        return null;
    }

    private void LateUpdate() {
        if (failed || root == null || !root.activeSelf || buttonRect == null || !inMenuScene && !onlineLobby) return;
        ModeLabel.hide();
    }

    private static bool statsShown() {
        var canvas = WinnerTriangleCanvas.instance;
        return canvas != null && canvas.charStatsList != null && canvas.charStatsList.isActiveAndEnabled;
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

    private int pagePressed() {
        var keyboard = Keyboard.current;
        var step = 0;
        if (keyboard != null) {
            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) return page == 0 ? -1 : 0;
            if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) return page == 1 ? -1 : 1;
            if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) return page == 2 ? -1 : 2;
            if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame) return page == 3 ? -1 : 3;
            if (keyboard.qKey.wasPressedThisFrame) step--;
            if (keyboard.eKey.wasPressedThisFrame) step++;
        }
        foreach (var pad in Gamepad.all) {
            if (pad.leftShoulder.wasPressedThisFrame) step--;
            if (pad.rightShoulder.wasPressedThisFrame) step++;
        }
        var target = Mathf.Clamp(page + Mathf.Clamp(step, -1, 1), 0, pageNames.Length - 1);
        return target == page ? -1 : target;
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
        OnlineSync.release();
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
        cards = new Cards(nav, refreshers, ranges);
        var credit = UiKit.label(inner, "by SuperStas0", 22f, Color.white, TextAlignmentOptions.MidlineLeft);
        credit.raycastTarget = true;
        credit.rectTransform.anchorMin = credit.rectTransform.anchorMax = credit.rectTransform.pivot = Vector2.zero;
        credit.rectTransform.anchoredPosition = new Vector2(48f, 22f);
        credit.rectTransform.sizeDelta = new Vector2(credit.GetPreferredValues().x + 8f, 36f);
        var creditButton = credit.gameObject.AddComponent<Button>();
        creditButton.targetGraphic = credit;
        Cards.soft(creditButton, UiKit.yellow);
        creditButton.onClick.AddListener(() => {
            contact.show();
            UiKit.deselect();
        });
        nav.addButton(credit.rectTransform, () => contact.show(), "Contact", null, null);
        var version = UiKit.label(inner, Plugin.version, 22f, UiKit.dark, TextAlignmentOptions.MidlineRight);
        version.rectTransform.anchorMin = version.rectTransform.anchorMax = version.rectTransform.pivot = new Vector2(1f, 0f);
        version.rectTransform.anchoredPosition = new Vector2(-48f, 22f);
        version.rectTransform.sizeDelta = new Vector2(400f, 36f);
        var close = UiKit.button(inner, "Close", "X", 30f, () => setOpen(false));
        close.anchorMin = close.anchorMax = close.pivot = new Vector2(1f, 1f);
        close.anchoredPosition = new Vector2(-28f, -24f);
        close.sizeDelta = new Vector2(56f, 56f);
        for (var i = 0; i < pageNames.Length; i++) {
            var index = i;
            var tab = UiKit.button(inner, pageNames[i], pageNames[i], 28f, () => switchPage(index));
            anchorTop(tab, new Vector2((i - (pageNames.Length - 1) * 0.5f) * (tabWidth + tabGap), -24f), new Vector2(tabWidth, 56f));
            UiKit.fit(tab.GetComponentInChildren<TextMeshProUGUI>(), 14f, 28f);
            tabs.Add(tab.GetComponent<Button>());
            nav.addButton(tab, () => switchPage(index), pageNames[i] + " page", null, null);
        }

        var content = UiKit.rect("Content", inner);
        UiKit.stretch(content, Vector2.zero, Vector2.one);
        content.offsetMin = new Vector2(40f, 66f);
        content.offsetMax = new Vector2(-40f, -96f);
        mainPage = content.gameObject;
        mainArea = content;
        var divider = UiKit.rect("Divider", content);
        divider.anchorMin = new Vector2(1f / 3f, 0f);
        divider.anchorMax = new Vector2(1f / 3f, 1f);
        divider.offsetMin = new Vector2(-2f, 8f);
        divider.offsetMax = new Vector2(2f, -8f);
        UiKit.fill(divider, new Color(UiKit.border.r, UiKit.border.g, UiKit.border.b, 0.45f));
        generalColumn = column(content, 0f, 1f / 3f, 1, "Vanilla", SettingsEntries.general(), 14f, 44f, 80f);
        column(content, 1f / 3f, 1f, 2, "Mod", SettingsEntries.super(), 14f, 44f, 80f);

        var match = UiKit.rect("Match", inner);
        UiKit.stretch(match, Vector2.zero, Vector2.one);
        match.pivot = new Vector2(0.5f, 1f);
        match.offsetMin = new Vector2(40f, 66f);
        match.offsetMax = new Vector2(-40f, -96f);
        matchPage = match.gameObject;
        var list = SettingsEntries.matchCards();
        var step = Cards.gridHeight + cardGap;
        matchScroll = new ScrollArea(match, nav, step);
        var area = matchScroll.content;
        matchCell(cards.band(area, "Match options", SettingsEntries.matchBand()), 0f, 1f, 0f, Cards.height);
        var top = Cards.height + cardGap;
        var narrow = new List<SettingCard>();
        foreach (var item in list) {
            if (!item.wide) {
                narrow.Add(item);
                continue;
            }
            matchCell(cards.card(area, item, true), 0f, 1f, top, Cards.gridHeight);
            top += step;
        }
        var perColumn = (narrow.Count + 1) / 2;
        for (var i = 0; i < narrow.Count; i++) {
            var side = i / perColumn * 0.5f;
            matchCell(cards.card(area, narrow[i], true), side, side + 0.5f, top + i % perColumn * step, Cards.gridHeight);
        }
        matchScroll.resize(top + perColumn * step - cardGap);
        abilities = new AbilitiesPage(inner, nav, cards);
        maps = new MapsPage(inner, nav, cards);
        var resetAction = new System.Action(() => {
            if (page == 1) {
                Features.resetMatch();
                Rando.reset();
            }
            else if (page == 2) AbilitySettings.reset();
        });
        var resetRect = UiKit.button(inner, "Reset", "Reset", 28f, () => resetAction());
        resetRect.anchorMin = resetRect.anchorMax = resetRect.pivot = new Vector2(1f, 1f);
        resetRect.anchoredPosition = new Vector2(-96f, -24f);
        resetRect.sizeDelta = new Vector2(160f, 56f);
        UiKit.fit(resetRect.GetComponentInChildren<TextMeshProUGUI>(), 14f, 28f);
        reset = resetRect.gameObject;
        nav.addButton(resetRect, resetAction, "Reset match", null, () => page == 1 && !OnlineSync.following);
        nav.addButton(resetRect, resetAction, "Reset abilities", null, () => page == 2 && !OnlineSync.following);
        var note = UiKit.label(inner, "Host settings", 24f, UiKit.yellow, TextAlignmentOptions.MidlineRight);
        note.rectTransform.anchorMin = note.rectTransform.anchorMax = note.rectTransform.pivot = new Vector2(1f, 1f);
        note.rectTransform.anchoredPosition = new Vector2(-96f, -24f);
        note.rectTransform.sizeDelta = new Vector2(240f, 56f);
        UiKit.fit(note, 14f, 24f);
        hostNote = note.gameObject;
        var blockedLabel = UiKit.label(inner, vanillaText, 32f, UiKit.yellow, TextAlignmentOptions.Center);
        UiKit.stretch(blockedLabel.rectTransform, Vector2.zero, Vector2.one);
        blockedLabel.rectTransform.offsetMin = new Vector2(80f, 66f);
        blockedLabel.rectTransform.offsetMax = new Vector2(-80f, -96f);
        vanillaNote = blockedLabel.gameObject;
        vanillaNote.SetActive(false);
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
        contact = new ContactPopup(inner, nav);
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


        warningRect = UiKit.rect("Version warning", root.transform);
        warningRect.anchorMin = warningRect.anchorMax = warningRect.pivot = new Vector2(1f, 1f);
        warningRect.anchoredPosition = new Vector2(-warningRight, -warningTop);
        UiKit.fill(warningRect, new Color(0f, 0f, 0f, 0.6f), 16);
        warning = UiKit.label(warningRect, "", warningSize, Color.white, TextAlignmentOptions.Top);
        UiKit.stretch(warning.rectTransform, Vector2.zero, Vector2.one);
        warning.enableWordWrapping = true;
        warning.richText = true;
        warning.margin = new Vector4(warningPad, warningPad, warningPad, warningPad);
        UiKit.fit(warning, 14f, warningSize);
        warningRect.gameObject.SetActive(false);
        hostBusyRect = UiKit.rect("Host changing settings", root.transform);
        hostBusyRect.anchorMin = hostBusyRect.anchorMax = hostBusyRect.pivot = new Vector2(0.5f, 0f);
        hostBusyRect.anchoredPosition = new Vector2(0f, hostLabelBottom);
        UiKit.fill(hostBusyRect, new Color(0f, 0f, 0f, 0.6f), 16);
        hostBusy = UiKit.label(hostBusyRect, "Host is changing settings...", hostLabelSize, UiKit.yellow, TextAlignmentOptions.Center);
        UiKit.stretch(hostBusy.rectTransform, Vector2.zero, Vector2.one);
        hostBusyRect.sizeDelta = new Vector2(hostBusy.GetPreferredValues().x + warningPad * 4f, hostLabelSize * 1.8f);
        hostBusyRect.gameObject.SetActive(false);
    }

    private void mirror() {
        if (Time.unscaledTime - mirrorClock < mirrorInterval) return;
        mirrorClock = Time.unscaledTime;
        var manager = SteamManager.instance;
        if (manager == null || !Steamworks.SteamClient.IsValid || !manager.currentLobby.Id.IsValid) {
            hostWasOpen = false;
            if (hostBusyRect.gameObject.activeSelf) hostBusyRect.gameObject.SetActive(false);
            return;
        }
        var lobby = manager.currentLobby;
        if (lobby.Id.Value != menuLobby) {
            menuLobby = lobby.Id.Value;
            publishedMenu = null;
            hostWasOpen = false;
        }
        var owner = SteamManager.LocalPlayerIsLobbyOwner;
        var state = owner && open && onlineScores && !vanillaLobby ? page + "|" + (abilities.current ?? "") + "|" + maps.current : "";
        if (state != publishedMenu) {
            publishedMenu = state;
            lobby.SetMemberData(menuKey, state);
        }
        var host = owner || !onlineScores || vanillaLobby ? "" : lobby.GetMemberData(lobby.Owner, menuKey) ?? "";
        var hostOpen = host.Length > 0;
        if (hostBusyRect.gameObject.activeSelf != hostOpen) hostBusyRect.gameObject.SetActive(hostOpen);
        if (hostOpen && !hostWasOpen && !open && !PauseMenu.open && !Chat.typing) {
            setOpen(true);
            mirrorOpened = true;
            mirrored = null;
        }
        if (!hostOpen && hostWasOpen && open && mirrorOpened) setOpen(false);
        if (!open) mirrorOpened = false;
        hostWasOpen = hostOpen;
        if (!hostOpen) {
            mirrored = null;
            return;
        }
        if (!open || host == mirrored || ValueField.busy) return;
        mirrored = host;
        var parts = host.Split(new char[] { '|' }, 3);
        int target;
        if (parts.Length < 3 || !int.TryParse(parts[0], out target) || target < 0 || target >= pageNames.Length) return;
        if (target != page) showPage(target);
        abilities.show(parts[1]);
        int group;
        if (int.TryParse(parts[2], out group)) maps.show(group);
    }

    private void updateWarning() {
        if (!onlineLobby || open) {
            if (warningRect.gameObject.activeSelf) warningRect.gameObject.SetActive(false);
            return;
        }
        var lines = new List<string>();
        if (OnlineScreen.notice != null) lines.Add(OnlineScreen.notice);
        var title = "<color=#" + ColorUtility.ToHtmlStringRGB(UiKit.yellow) + ">";
        if (OnlineSync.settling && SteamManager.LocalPlayerIsLobbyOwner) lines.Add(title + "Sending settings to players</color>");
        if (OnlineSync.versionIssues.Count > 0) {
            lines.Add(title + "Settings not shared</color>");
            lines.AddRange(OnlineSync.versionIssues);
        }
        if (OnlineSync.modIssues.Count > 0) {
            lines.Add(title + "Different mods</color>");
            lines.Add(ModList.legend());
            lines.AddRange(OnlineSync.modIssues);
        }
        var text = lines.Count > 0 ? string.Join("\n", lines) : null;
        if (warningRect.gameObject.activeSelf != (text != null)) warningRect.gameObject.SetActive(text != null);
        if (text == null || text == shownWarning) return;
        shownWarning = text;
        warning.text = text;
        warning.enableAutoSizing = false;
        warning.fontSize = warningSize;
        var height = warning.GetPreferredValues(text, warningWidth - 2f * warningPad, 0f).y + 2f * warningPad;
        if (height > warningHeight) {
            height = warningHeight;
            warning.enableAutoSizing = true;
        }
        warningRect.sizeDelta = new Vector2(warningWidth, height);
    }

    private static void anchorTop(RectTransform item, Vector2 position, Vector2 size) {
        item.anchorMin = item.anchorMax = item.pivot = new Vector2(0.5f, 1f);
        item.anchoredPosition = position;
        item.sizeDelta = size;
    }

    private RectTransform column(RectTransform content, float from, float to, int splits, string name, SettingsEntry[] items, float gap, float narrowHeight, float wideHeight) {
        var column = UiKit.rect(name, content);
        UiKit.stretch(column, new Vector2(from, 0f), new Vector2(to, 1f));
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
        var perSplit = (items.Length + splits - 1) / splits;
        for (var split = 0; split < splits; split++) {
            var part = UiKit.rect("Part", column);
            UiKit.stretch(part, new Vector2(split / (float)splits, 0f), new Vector2((split + 1f) / splits, 1f));
            part.offsetMin = new Vector2(split == 0 ? 0f : 30f, 0f);
            part.offsetMax = new Vector2(split == splits - 1 ? 0f : -30f, 0f);
            var top = 72f;
            for (var i = split * perSplit; i < Mathf.Min(items.Length, (split + 1) * perSplit); i++) {
                var height = items[i].wide ? wideHeight : narrowHeight;
                row(part, items[i], top, height);
                top += height + gap;
            }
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
        nav.add(row, entry, entry.enabled);
        var enabled = entry.enabled;
        if (entry.moddedOnly) enabled = () => !OnlineSync.vanilla && (entry.enabled == null || entry.enabled());
        if (enabled != null) cards.gate(row, enabled, UiKit.panelFill);
        cards.hold(area, entry);
    }

    private static RectTransform switchAt(RectTransform parent, float left) {
        var item = UiKit.rect("Switch", parent);
        item.anchorMin = item.anchorMax = item.pivot = new Vector2(0f, 0.5f);
        item.anchoredPosition = new Vector2(left, 0f);
        item.sizeDelta = new Vector2(96f, 44f);
        return item;
    }

    private static void matchCell(RectTransform card, float from, float to, float top, float height) {
        card.anchorMin = new Vector2(from, 1f);
        card.anchorMax = new Vector2(to, 1f);
        card.pivot = new Vector2(0.5f, 1f);
        card.offsetMin = new Vector2(from > 0f ? cardColumnGap * 0.5f : 0f, -top - height);
        card.offsetMax = new Vector2(to < 1f ? -cardColumnGap * 0.5f : 0f, -top);
    }

    private void setOpen(bool value) {
        if (panel == null || open == value) return;
        open = value;
        ValueField.close();
        presets.close();
        contact.close();
        nav.clear();
        help.hide();
        panel.SetActive(value);
        blocker.SetActive(value);
        buttonRect.gameObject.SetActive(!value && !inRound);
        if (value) {
            if (inRound && !onlineGame) pauseRound();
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

    private void switchPage(int index) {
        if (index != page) AudioManager.Get().Play("navigateMenu");
        showPage(index);
    }

    private void showPage(int index) {
        ValueField.close();
        foreach (var entry in ranges) {
            entry.normalize();
        }
        page = index;
        var blocked = vanillaLobby && index >= 1;
        nav.chapters = index == 0 ? 3 : 2;
        nav.cards = index == 1;
        nav.loose = index >= 2;
        nav.area = index == 0 || blocked ? mainArea : index == 1 ? (RectTransform)matchPage.transform : index == 2 ? abilities.area : maps.area;
        nav.reset();
        help.hide();
        mainPage.SetActive(index == 0);
        matchPage.SetActive(index == 1 && !blocked);
        abilities.setActive(index == 2 && !blocked);
        maps.setActive(index == 3 && !blocked);
        vanillaNote.SetActive(blocked);
        hostLabel();
        for (var i = 0; i < tabs.Count; i++) {
            UiKit.tint(tabs[i], i == index ? UiKit.yellow : UiKit.pillFill);
        }
        if (index == 2 && !blocked) abilities.update(null);
        if (index == 3 && !blocked) maps.update();
        if (index == 1 && !blocked) matchScroll.update();
        refresh();
    }

    private void hostLabel() {
        var host = OnlineSync.following;
        var resetShown = page >= 1 && page <= 2 && !host && !vanillaLobby;
        var noteShown = page >= 1 && page <= 3 && host && !vanillaLobby;
        if (reset.activeSelf != resetShown) reset.SetActive(resetShown);
        if (hostNote.activeSelf != noteShown) hostNote.SetActive(noteShown);
    }

    private void refresh() {
        hostLabel();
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
