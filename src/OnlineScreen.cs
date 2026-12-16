using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using HarmonyLib;
using Steamworks;
using Lobby = Steamworks.Data.Lobby;
using LobbyQuery = Steamworks.Data.LobbyQuery;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class OnlineScreen : MonoBehaviour {
    private const float designWidth = 1920f;
    private const float panelWidth = 1020f;
    private const float panelHeight = 460f;
    private const float panelX = 170f;
    private const float panelY = 90f;
    private const float pad = 18f;
    private const float topHeight = 56f;
    private const float headerTop = 84f;
    private const float headerHeight = 30f;
    private const float rowsTop = 120f;
    private const float rowHeight = 48f;
    private const float rowGap = 6f;
    private const int rowCount = 6;
    private const int searchLimit = 50;
    private static readonly string[] tierNames = { "Near", "Region", "Far", "World" };
    private const float textInterval = 0.5f;
    private const float joinDelay = 2f;
    private const float joinTimeout = 6f;
    private const float messageTime = 4f;
    private const float errorTime = 12f;
    private const string mismatchText = "Could not join Lobby due to version mismatch";
    private const float strayWait = 5f;
    private const string rejectPrefix = "SuperBoplBattle.mismatch:";
    private const int rejectLength = 120;
    private const float searchInterval = 15f;
    private const string startName = "Start";
    private const string hitboxName = "Hitbox";
    private const ulong accountBase = 76561197960265728UL;
    private const float ringPad = 8f;
    private const float hintAlpha = 0.45f;
    private const int topLine = 0;
    private const int rowLine = 1;
    private const int typeLine = 2;
    private const float typeWidth = 310f;
    private const float typeHeight = 117f;
    private const float codeHeight = 52f;
    private const float codeGap = 8f;
    private const float codeSize = 26f;
    private static readonly int[] pingSteps = { 50, 100, 150, 250 };
    private static readonly float[] tierSteps = { 0.25f, 0.5f, 0.75f, 1f };
    private const string lobbyScene = "ChSelect_online";
    private const string menuScene = "MainMenu";
    private static readonly Color greyFill = new Color(0.42f, 0.55f, 0.68f, 1f);
    private static readonly Color currentFill = new Color(0.2f, 0.66f, 0.3f, 1f);
    private static readonly Vector3[] panelCorners = new Vector3[4];
    private static readonly Vector3[] startCorners = new Vector3[4];

    private static readonly MethodInfo joinMethod = AccessTools.Method(typeof(SteamManager), "JoinLobby", new Type[] { typeof(Lobby) });
    private static readonly FieldInfo findField = AccessTools.Field(typeof(CharacterSelectHandler_online), "findPlayersButton");
    private static readonly FieldInfo findTextField = AccessTools.Field(typeof(CharacterSelectHandler_online), "findPlayersText");
    private static readonly FieldInfo modsField = AccessTools.Field(typeof(CharacterSelectHandler_online), "hasMods");
    private static readonly MethodInfo checkMods = AccessTools.Method(typeof(CharacterSelectHandler_online), "CheckForMods");

    private class Entry {
        public Lobby lobby;
        public bool vanilla;
        public ulong owner;
        public int ping;
        public int tier;
        public int players;
        public int limit;
        public bool current;
    }

    private class Row {
        public RectTransform rect;
        public Image fill;
        public Button button;
        public TextMeshProUGUI host;
        public TextMeshProUGUI tag;
        public TextMeshProUGUI players;
        public TextMeshProUGUI ping;
        public Entry entry;
    }

    private static OnlineScreen instance;
    public static string notice;
    private static Lobby? entered;
    private static float enteredAt;
    private static float strayAt = -1f;

    private CharacterSelectHandler_online handler;
    private Canvas canvas;
    private RectTransform panel;
    private RectTransform lobbyRect;
    private RectTransform leaveRect;
    private Button leaveButton;
    private TextMeshProUGUI findText;
    private Button lobbyButton;
    private TextMeshProUGUI lobbyText;
    private RectTransform codeRect;
    private TextMeshProUGUI codeLabel;
    private TMP_InputField field;
    private TextMeshProUGUI title;
    private TextMeshProUGUI status;
    private RectTransform bar;
    private RectTransform thumb;
    private readonly List<Row> rows = new List<Row>();
    private List<Entry> found = new List<Entry>();
    private int scroll;
    private bool searching;
    private bool searched;
    private bool failed;
    private bool joiningCode;
    private float textClock;
    private float joinedAt = -10f;
    private ulong joinTarget;
    private float messageClock;
    private float searchClock;
    private ulong watchedLobby;
    private int watchedMembers;
    private bool watchedListing;
    private int focusFrame = -10;
    private bool navOn;
    private int releasedFrame = -10;
    private int line;
    private int slot;
    private int typeSlot;
    private string lastScene = "";
    private int selected;
    private bool editing;
    private int cursor;
    private int activateFrame = -10;
    private int heldKey;
    private RectTransform ring;
    private TextMeshProUGUI codeText;
    private TextMeshProUGUI codeHint;
    private TextMeshProUGUI editText;
    private RectTransform[] topRects;
    private Button[] topButtons;
    private readonly Repeater moveRepeat = new Repeater(0.4f, 0.14f);
    private readonly Vector3[] corners = new Vector3[4];

    public static bool overPanel {
        get {
            if (instance == null || instance.panel == null || !instance.panel.gameObject.activeInHierarchy) return false;
            var mouse = Mouse.current;
            if (mouse == null) return false;
            var canvas = instance.canvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return RectTransformUtility.RectangleContainsScreenPoint(instance.panel, mouse.position.ReadValue(), camera);
        }
    }

    public static void countMod() {
        foreach (var item in typeof(CharacterSelectHandler_online).GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)) {
            if (!item.Name.StartsWith("clientSideMods") || item.FieldType != typeof(int)) continue;
            item.SetValue(null, (int)item.GetValue(null) + 1);
            return;
        }
        Plugin.log.LogWarning("Client side mod counter not found");
    }

    public static bool typing {
        get {
            return instance != null && Time.frameCount - instance.focusFrame <= 1;
        }
    }

    public static bool navigating {
        get {
            return instance != null && (instance.navOn || instance.releasedFrame == Time.frameCount);
        }
    }

    private void Awake() {
        instance = this;
        SteamMatchmaking.OnLobbyEntered += lobby => {
            entered = lobby;
            enteredAt = Time.unscaledTime;
        };
        SteamMatchmaking.OnChatMessage += rejected;
    }

    private static void rejected(Lobby lobby, Friend sender, string message) {
        try {
            var manager = SteamManager.instance;
            if (message == null || !message.StartsWith(rejectPrefix) || manager == null || !SteamClient.IsValid || sender.Id.Value == SteamClient.SteamId.Value || lobby.Id.Value != manager.currentLobby.Id.Value) return;
            if (instance == null || instance.panel == null || SceneManager.GetActiveScene().name != lobbyScene) return;
            var version = message.Substring(rejectPrefix.Length);
            if (version.Length > rejectLength) version = version.Substring(0, rejectLength);
            instance.fail(sender.Name + " could not join, they are on " + version, errorTime);
        }
        catch (Exception error) {
            Plugin.log.LogError(error);
        }
    }

    public static void mismatch(string text) {
        if (text != null && text.StartsWith(mismatchText)) strayAt = Time.unscaledTime;
    }

    private static void leaveStray() {
        var manager = SteamManager.instance;
        if (manager == null || Time.unscaledTime - strayAt > strayWait) {
            strayAt = -1f;
            return;
        }
        if (entered == null || enteredAt < strayAt - 1f || entered.Value.Id.Value == manager.currentLobby.Id.Value) return;
        entered.Value.SendChatString(rejectPrefix + Constants.version);
        entered.Value.Leave();
        entered = null;
        strayAt = -1f;
    }

    private void Update() {
        if (strayAt >= 0f) leaveStray();
        var scene = SceneManager.GetActiveScene().name;
        if (scene != lastScene) {
            if (lastScene == lobbyScene && scene == menuScene && canLeave()) leaveLobby();
            lastScene = scene;
            say("", false);
        }
        if (panel == null) {
            rows.Clear();
            handler = null;
            navOn = false;
            editing = false;
            if (scene != lobbyScene || UiKit.font == null) return;
            handler = FindObjectOfType<CharacterSelectHandler_online>();
            if (handler == null) return;
            try {
                build();
            }
            catch (Exception error) {
                Plugin.log.LogError(error);
                if (panel != null) Destroy(panel.gameObject);
                panel = null;
                enabled = false;
                return;
            }
            PublicLobby.listing = false;
            PublicLobby.startRelay();
            search(true);
        }
        if (field != null && field.isFocused) focusFrame = Time.frameCount;
        if (activateFrame == Time.frameCount) {
            field.Select();
            field.ActivateInputField();
        }
        navigate();
        hideFind();
        follow();
        wheel();
        Loadouts.update(handler);
        if (messageClock > 0f) {
            messageClock -= Time.unscaledDeltaTime;
            if (messageClock <= 0f) say("", false);
        }
        searchClock -= Time.unscaledDeltaTime;
        if (searchClock <= 0f || lobbyChanged()) search(false);
        textClock -= Time.unscaledDeltaTime;
        if (textClock > 0f) return;
        textClock = textInterval;
        refresh();
    }

    private void build() {
        canvas = handler.GetComponentInParent<Canvas>().rootCanvas;
        panel = UiKit.frame(canvas.transform, "SuperBoplBattleLobbies", UiKit.panelFill, 6f, out _, 32, 26);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
        var scale = ((RectTransform)canvas.transform).rect.width / designWidth;
        panel.localScale = new Vector3(scale, scale, 1f);
        panel.anchoredPosition = new Vector2(panelX, panelY) * scale;
        panel.sizeDelta = new Vector2(panelWidth, panelHeight);

        lobbyRect = UiKit.button(canvas.transform, "SuperBoplBattleLobbyType", "", 30f, toggleType);
        lobbyRect.anchorMin = lobbyRect.anchorMax = lobbyRect.pivot = new Vector2(0.5f, 0.5f);
        lobbyRect.sizeDelta = new Vector2(typeWidth, typeHeight);
        lobbyRect.localScale = new Vector3(scale, scale, 1f);
        leaveRect = UiKit.button(canvas.transform, "SuperBoplBattleLeave", "Leave", 30f, leave);
        leaveRect.anchorMin = leaveRect.anchorMax = leaveRect.pivot = new Vector2(0.5f, 0.5f);
        leaveRect.sizeDelta = new Vector2(typeWidth, typeHeight);
        leaveRect.localScale = new Vector3(scale, scale, 1f);
        leaveButton = leaveRect.GetComponent<Button>();
        leaveRect.gameObject.SetActive(false);
        findText = (TextMeshProUGUI)findTextField.GetValue(handler);
        fitStart();
        follow();
        lobbyButton = lobbyRect.GetComponent<Button>();
        lobbyText = lobbyRect.GetComponentInChildren<TextMeshProUGUI>();
        UiKit.fit(lobbyText, 14f, 30f);
        codeRect = UiKit.rect("SuperBoplBattleLobbyCode", canvas.transform);
        codeRect.anchorMin = codeRect.anchorMax = codeRect.pivot = new Vector2(0.5f, 0.5f);
        codeRect.localScale = new Vector3(scale, scale, 1f);
        UiKit.fill(codeRect, UiKit.dark, 16);
        codeLabel = UiKit.label(codeRect, "", codeSize, Color.white, TextAlignmentOptions.Midline);
        UiKit.stretch(codeLabel.rectTransform, Vector2.zero, Vector2.one);
        codeLabel.richText = true;
        codeRect.gameObject.SetActive(false);
        follow();

        Image inner;
        var box = UiKit.frame(panel, "Code", Color.white, 4f, out inner, 16, 12);
        place(box, pad, pad, 200f, topHeight);
        var viewport = UiKit.rect("Text area", inner.transform);
        UiKit.stretch(viewport, Vector2.zero, Vector2.one);
        viewport.offsetMin = new Vector2(12f, 4f);
        viewport.offsetMax = new Vector2(-12f, -4f);
        viewport.gameObject.AddComponent<RectMask2D>();
        var text = UiKit.label(viewport, "", 30f, UiKit.dark, TextAlignmentOptions.Center);
        UiKit.stretch(text.rectTransform, Vector2.zero, Vector2.one);
        var hint = UiKit.label(viewport, "Code", 30f, new Color(UiKit.dark.r, UiKit.dark.g, UiKit.dark.b, hintAlpha), TextAlignmentOptions.Center);
        UiKit.stretch(hint.rectTransform, Vector2.zero, Vector2.one);
        editText = UiKit.label(viewport, "", 30f, UiKit.dark, TextAlignmentOptions.Center);
        UiKit.stretch(editText.rectTransform, Vector2.zero, Vector2.one);
        editText.richText = true;
        editText.gameObject.SetActive(false);
        codeText = text;
        codeHint = hint;
        field = box.gameObject.AddComponent<TMP_InputField>();
        field.textViewport = viewport;
        field.textComponent = text;
        field.placeholder = hint;
        field.fontAsset = UiKit.font;
        field.pointSize = 30f;
        field.characterLimit = PublicLobby.codeLength;
        field.lineType = TMP_InputField.LineType.SingleLine;
        field.richText = false;
        field.caretColor = UiKit.dark;
        field.caretWidth = 3;
        field.selectionColor = new Color(UiKit.yellow.r, UiKit.yellow.g, UiKit.yellow.b, 0.6f);
        field.onValidateInput = (value, index, character) => {
            var upper = char.ToUpperInvariant(character);
            return PublicLobby.clean(upper.ToString()).Length == 1 ? upper : '\0';
        };
        field.onSubmit.AddListener(value => joinCode());
        field.enabled = false;
        field.enabled = true;

        var join = UiKit.button(panel, "Join", "Join", 28f, joinCode);
        place(join, pad + 210f, pad, 120f, topHeight);
        title = UiKit.label(panel, "Lobby list", 34f, Color.white, TextAlignmentOptions.Center);
        place(title.rectTransform, pad + 340f, pad, 324f, topHeight);
        UiKit.fit(title, 14f, 34f);
        var refreshButton = UiKit.button(panel, "Refresh", "Refresh", 28f, () => search(true));
        placeRight(refreshButton, pad, pad, 160f, topHeight);
        var invite = UiKit.button(panel, "Invite", "Invite", 28f, openInvite);
        placeRight(invite, pad + 170f, pad, 150f, topHeight);
        topRects = new RectTransform[] { box, join, invite, refreshButton };
        topButtons = new Button[] { null, join.GetComponent<Button>(), invite.GetComponent<Button>(), refreshButton.GetComponent<Button>() };

        var header = UiKit.rect("Header", panel);
        header.anchorMin = new Vector2(0f, 1f);
        header.anchorMax = new Vector2(1f, 1f);
        header.pivot = new Vector2(0.5f, 1f);
        header.offsetMin = new Vector2(pad, -headerTop - headerHeight);
        header.offsetMax = new Vector2(-pad, -headerTop);
        columns(header, "Host", "Type", "Players", "Ping", UiKit.yellow, 24f);

        var area = UiKit.rect("Rows", panel);
        UiKit.stretch(area, Vector2.zero, Vector2.one);
        area.offsetMin = new Vector2(pad, pad);
        area.offsetMax = new Vector2(-pad, -rowsTop);
        for (var i = 0; i < rowCount; i++) {
            createRow(area, i);
        }
        bar = UiKit.rect("Scroll", panel);
        bar.anchorMin = new Vector2(1f, 0f);
        bar.anchorMax = new Vector2(1f, 1f);
        bar.pivot = new Vector2(1f, 0.5f);
        bar.offsetMin = new Vector2(-15f, pad);
        bar.offsetMax = new Vector2(-9f, -rowsTop);
        thumb = UiKit.rect("Thumb", bar);
        UiKit.fill(thumb, UiKit.yellow);
        bar.gameObject.SetActive(false);
        status = UiKit.label(area, "", 28f, Color.white, TextAlignmentOptions.Center);
        UiKit.stretch(status.rectTransform, Vector2.zero, Vector2.one);
        status.enableWordWrapping = true;
        UiKit.fit(status, 14f, 28f);
        ring = UiKit.outline(panel, "Focus", UiKit.hover, 18, 4).rectTransform;
        ring.anchorMin = ring.anchorMax = ring.pivot = new Vector2(0.5f, 0.5f);
        ring.gameObject.SetActive(false);
    }

    private static void place(RectTransform item, float left, float top, float width, float height) {
        item.anchorMin = item.anchorMax = item.pivot = new Vector2(0f, 1f);
        item.anchoredPosition = new Vector2(left, -top);
        item.sizeDelta = new Vector2(width, height);
    }

    private static void placeRight(RectTransform item, float right, float top, float width, float height) {
        item.anchorMin = item.anchorMax = item.pivot = new Vector2(1f, 1f);
        item.anchoredPosition = new Vector2(-right, -top);
        item.sizeDelta = new Vector2(width, height);
    }

    private static TextMeshProUGUI[] columns(RectTransform parent, string host, string tag, string players, string ping, Color color, float size) {
        var hostText = column(parent, host, color, size, TextAlignmentOptions.MidlineLeft, 0f, 1f, 20f, -360f);
        var tagText = column(parent, tag, UiKit.yellow, size, TextAlignmentOptions.Center, 1f, 1f, -350f, -240f);
        var playersText = column(parent, players, color, size, TextAlignmentOptions.Center, 1f, 1f, -230f, -130f);
        var pingText = column(parent, ping, color, size, TextAlignmentOptions.MidlineRight, 1f, 1f, -120f, -20f);
        return new TextMeshProUGUI[] { hostText, tagText, playersText, pingText };
    }

    private static TextMeshProUGUI column(RectTransform parent, string value, Color color, float size, TextAlignmentOptions alignment, float minX, float maxX, float left, float right) {
        var text = UiKit.label(parent, value, size, color, alignment);
        var rect = text.rectTransform;
        rect.anchorMin = new Vector2(minX, 0f);
        rect.anchorMax = new Vector2(maxX, 1f);
        rect.offsetMin = new Vector2(left, 0f);
        rect.offsetMax = new Vector2(right, 0f);
        UiKit.fit(text, 12f, size);
        return text;
    }

    private void createRow(RectTransform area, int index) {
        Image fill;
        var rect = UiKit.frame(area, "Lobby " + index, UiKit.cardFill, 3f, out fill, 16, 13);
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(0f, -(index * (rowHeight + rowGap) + rowHeight));
        rect.offsetMax = new Vector2(0f, -index * (rowHeight + rowGap));
        var row = new Row();
        row.rect = rect;
        row.fill = fill;
        row.button = rect.gameObject.AddComponent<Button>();
        row.button.targetGraphic = fill;
        UiKit.tint(row.button, UiKit.cardFill);
        row.button.onClick.AddListener(() => {
            if (row.entry != null) join(row.entry);
            UiKit.deselect();
        });
        rect.gameObject.AddComponent<PressEffect>();
        rect.gameObject.AddComponent<RightClick>().press = () => {
            if (row.entry != null) SteamProfiles.open(row.entry.owner);
        };
        var texts = columns((RectTransform)fill.transform, "", "", "", "", Color.white, 26f);
        row.host = texts[0];
        row.tag = texts[1];
        row.players = texts[2];
        row.ping = texts[3];
        rect.gameObject.SetActive(false);
        rows.Add(row);
    }

    private void follow() {
        if (findText == null || lobbyRect == null) return;
        panel.GetWorldCorners(panelCorners);
        var y = findText.rectTransform.TransformPoint(findText.rectTransform.rect.center).y;
        lobbyRect.position = new Vector3(panelCorners[0].x + lobbyRect.TransformVector(new Vector3(typeWidth * 0.5f, 0f, 0f)).x, y, lobbyRect.position.z);
        leaveRect.position = new Vector3(panelCorners[2].x - leaveRect.TransformVector(new Vector3(typeWidth * 0.5f, 0f, 0f)).x, y, leaveRect.position.z);
        var start = handler != null ? handler.startButton : null;
        if (start != null && !start.horizontalInstead) start.transform.position = new Vector3((panelCorners[0].x + panelCorners[2].x) * 0.5f, start.transform.position.y, start.transform.position.z);
        if (codeRect == null) return;
        if (start == null) {
            codeRect.position = lobbyRect.TransformPoint(new Vector3(0f, (typeHeight + codeHeight) * 0.5f + codeGap, 0f));
            return;
        }
        ((RectTransform)start.transform).GetWorldCorners(startCorners);
        var lift = codeRect.TransformVector(new Vector3(0f, codeGap + codeHeight * 0.5f, 0f)).y;
        codeRect.position = new Vector3((startCorners[0].x + startCorners[2].x) * 0.5f, startCorners[1].y + lift, codeRect.position.z);
    }

    private void hideFind() {
        var find = findField.GetValue(handler) as Component;
        if (find == null) return;
        var group = find.GetComponent<CanvasGroup>();
        if (group == null) group = find.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    private void navigate() {
        var keyboard = Keyboard.current;
        if (!navOn) {
            if (typing || SettingsMenu.open || Chat.blocking || !togglePressed(keyboard)) return;
            navOn = true;
            line = visible().Count > 0 ? rowLine : topLine;
            slot = 0;
            selected = scroll;
            moveRepeat.reset();
            placeRing();
            return;
        }
        if (SettingsMenu.open) {
            stopNav();
            return;
        }
        if (typing) {
            placeRing();
            return;
        }
        if (editing) {
            edit();
            placeRing();
            return;
        }
        if (togglePressed(keyboard) || backPressed(keyboard)) {
            stopNav();
            return;
        }
        var key = keyOf(keyboard);
        if (key != heldKey) {
            heldKey = key;
            moveRepeat.reset();
        }
        if (moveRepeat.step(key != 0)) move(key);
        fixFocus();
        if (padPressed(pad => pad.buttonSouth)) press(false);
        else if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)) press(true);
        placeRing();
    }

    private void stopNav() {
        if (editing) endEdit();
        navOn = false;
        releasedFrame = Time.frameCount;
        ring.gameObject.SetActive(false);
    }

    private static bool togglePressed(Keyboard keyboard) {
        return keyboard != null && keyboard.lKey.wasPressedThisFrame || padPressed(pad => pad.buttonNorth);
    }

    private static bool backPressed(Keyboard keyboard) {
        return keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.backspaceKey.wasPressedThisFrame) || padPressed(pad => pad.buttonEast);
    }

    private static bool padPressed(Func<Gamepad, ButtonControl> button) {
        foreach (var pad in Gamepad.all) {
            if (button(pad).wasPressedThisFrame) return true;
        }
        return false;
    }

    private static int keyOf(Keyboard keyboard) {
        if (keyboard != null) {
            if (keyboard.upArrowKey.isPressed || keyboard.wKey.isPressed) return 3;
            if (keyboard.downArrowKey.isPressed || keyboard.sKey.isPressed) return 4;
            if (keyboard.leftArrowKey.isPressed || keyboard.aKey.isPressed) return 1;
            if (keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed) return 2;
        }
        return PadNav.readKey();
    }

    private void move(int key) {
        var count = visible().Count;
        var before = line * 1000 + slot * 100 + selected + typeSlot * 10;
        if (key == 1 || key == 2) {
            if (line == topLine) slot = Mathf.Clamp(slot + (key == 2 ? 1 : -1), 0, topRects.Length - 1);
            else if (line == typeLine && leaveRect.gameObject.activeSelf && lobbyButton.interactable) typeSlot = key == 2 ? 0 : 1;
        }
        else if (key == 3) {
            if (line == typeLine) {
                line = count > 0 ? rowLine : topLine;
                selected = Mathf.Min(count, scroll + rowCount) - 1;
            }
            else if (line == rowLine && selected > 0) {
                selected--;
                if (selected < scroll) scroll = selected;
            }
            else line = topLine;
        }
        else if (line == topLine) {
            if (count > 0) {
                line = rowLine;
                selected = scroll;
            }
            else if (typeAvailable()) line = typeLine;
        }
        else if (line == rowLine) {
            if (selected < count - 1) {
                selected++;
                if (selected >= scroll + rowCount) scroll = selected - rowCount + 1;
            }
            else if (typeAvailable()) line = typeLine;
        }
        if (line * 1000 + slot * 100 + selected + typeSlot * 10 == before) return;
        AudioManager.Get().Play("navigateMenu");
        refresh();
    }

    private void fixFocus() {
        var count = visible().Count;
        if (line == typeLine && !typeAvailable()) {
            line = count > 0 ? rowLine : topLine;
            selected = scroll;
        }
        if (!leaveRect.gameObject.activeSelf) typeSlot = 1;
        else if (!lobbyButton.interactable) typeSlot = 0;
        if (line != rowLine) return;
        if (count == 0) line = topLine;
        else selected = Mathf.Clamp(selected, scroll, Mathf.Min(count, scroll + rowCount) - 1);
    }

    private RectTransform focusRect() {
        if (line == topLine) return topRects[slot];
        if (line == typeLine) return typeSlot == 0 ? leaveRect : lobbyRect;
        var index = selected - scroll;
        return index >= 0 && index < rows.Count ? rows[index].rect : null;
    }

    private void press(bool fromKeyboard) {
        if (line == typeLine) {
            if (typeSlot == 0) leaveButton.onClick.Invoke();
            else if (lobbyButton.interactable) lobbyButton.onClick.Invoke();
            return;
        }
        if (line == rowLine) {
            var row = rows[selected - scroll];
            if (row.entry != null && row.button.interactable) row.button.onClick.Invoke();
            return;
        }
        if (slot > 0) {
            topButtons[slot].onClick.Invoke();
            return;
        }
        if (fromKeyboard) activateFrame = Time.frameCount + 1;
        else beginEdit();
    }

    private void placeRing() {
        var target = navOn ? focusRect() : null;
        if (target == null || !target.gameObject.activeInHierarchy) {
            ring.gameObject.SetActive(false);
            return;
        }
        ring.gameObject.SetActive(true);
        ring.SetAsLastSibling();
        target.GetWorldCorners(corners);
        var low = panel.InverseTransformPoint(corners[0]);
        var high = panel.InverseTransformPoint(corners[2]);
        ring.position = (corners[0] + corners[2]) * 0.5f;
        ring.sizeDelta = new Vector2(high.x - low.x + 2f * ringPad, high.y - low.y + 2f * ringPad);
    }

    private void beginEdit() {
        editing = true;
        field.text = PublicLobby.clean(field.text);
        cursor = Mathf.Min(field.text.Length, PublicLobby.codeLength - 1);
        moveRepeat.reset();
        heldKey = PadNav.readKey();
        codeText.alpha = 0f;
        codeHint.alpha = 0f;
        editText.gameObject.SetActive(true);
        showEdit();
    }

    private void endEdit() {
        editing = false;
        codeText.alpha = 1f;
        codeHint.alpha = hintAlpha;
        editText.gameObject.SetActive(false);
    }

    private void edit() {
        if (padPressed(pad => pad.buttonEast) || padPressed(pad => pad.buttonNorth)) {
            endEdit();
            return;
        }
        if (padPressed(pad => pad.buttonSouth)) {
            endEdit();
            joinCode();
            return;
        }
        var text = field.text;
        if (padPressed(pad => pad.buttonWest) && cursor < text.Length) text = text.Remove(cursor, 1);
        var key = PadNav.readKey();
        if (key != heldKey) {
            heldKey = key;
            moveRepeat.reset();
        }
        if (moveRepeat.step(key != 0)) {
            if (key == 1 || key == 2) cursor += key == 2 ? 1 : -1;
            else text = cycle(text, key == 3 ? 1 : -1);
        }
        cursor = Mathf.Clamp(cursor, 0, Mathf.Min(text.Length, PublicLobby.codeLength - 1));
        if (text != field.text) field.text = text;
        showEdit();
    }

    private string cycle(string text, int direction) {
        var alphabet = PublicLobby.alphabet;
        if (cursor >= text.Length) return text + (direction > 0 ? alphabet[0] : alphabet[alphabet.Length - 1]);
        var index = (alphabet.IndexOf(text[cursor]) + direction + alphabet.Length) % alphabet.Length;
        return text.Substring(0, cursor) + alphabet[index] + text.Substring(cursor + 1);
    }

    private void showEdit() {
        var text = field.text;
        var builder = new StringBuilder();
        var mark = ColorUtility.ToHtmlStringRGB(UiKit.hover);
        for (var i = 0; i < Mathf.Max(text.Length, cursor + 1); i++) {
            var value = i < text.Length ? text[i].ToString() : "_";
            if (i == cursor) builder.Append("<color=#" + mark + "><u>" + value + "</u></color>");
            else builder.Append(value);
        }
        editText.text = builder.ToString();
    }

    private void wheel() {
        var mouse = Mouse.current;
        if (mouse == null) return;
        var amount = mouse.scroll.ReadValue().y;
        if (amount == 0f) return;
        if (!overPanel) return;
        scroll = Mathf.Clamp(scroll + (amount < 0f ? 1 : -1), 0, Mathf.Max(0, visible().Count - rowCount));
        refresh();
    }

    private static bool inLobby {
        get {
            return SteamClient.IsValid && SteamManager.instance != null && SteamManager.instance.currentLobby.Id.IsValid;
        }
    }

    private static bool modsBlockVanilla() {
        if (checkMods == null || modsField == null) return true;
        checkMods.Invoke(null, null);
        return (bool)modsField.GetValue(null);
    }

    private void fitStart() {
        foreach (var hover in canvas.GetComponentsInChildren<CallOnHover>(true)) {
            if (hover.name != startName) continue;
            var image = hover.GetComponent<Image>();
            if (image == null || image.sprite == null || !image.preserveAspect || hover.transform.Find(hitboxName) != null) continue;
            var rect = (RectTransform)hover.transform;
            var size = image.sprite.rect.size;
            var hitbox = UiKit.rect(hitboxName, rect);
            hitbox.anchorMin = hitbox.anchorMax = hitbox.pivot = new Vector2(0.5f, 0.5f);
            hitbox.sizeDelta = new Vector2(Mathf.Min(rect.rect.width, rect.rect.height * size.x / size.y), rect.rect.height);
            hitbox.gameObject.AddComponent<Image>().color = Color.clear;
            image.raycastTarget = false;
        }
    }

    private bool lobbyChanged() {
        var lobby = inLobby ? SteamManager.instance.currentLobby.Id.Value : 0;
        var members = inLobby ? SteamManager.instance.currentLobby.MemberCount : 0;
        if (lobby == watchedLobby && members == watchedMembers && PublicLobby.listing == watchedListing) return false;
        watchedLobby = lobby;
        watchedMembers = members;
        watchedListing = PublicLobby.listing;
        return true;
    }

    private void toggleType() {
        if (!ownLobby()) return;
        PublicLobby.listing = !PublicLobby.listing;
        OnlineSync.changed();
        refresh();
    }

    private bool typeAvailable() {
        return lobbyButton.interactable || leaveRect.gameObject.activeSelf;
    }

    private static bool canLeave() {
        if (!inLobby) return false;
        return SteamManager.instance.currentLobby.MemberCount > 1 || !SteamManager.LocalPlayerIsLobbyOwner;
    }

    public static void leaveLobby() {
        var manager = SteamManager.instance;
        if (SteamManager.LocalPlayerIsLobbyOwner) manager.currentLobby.SetData(PublicLobby.vanillaSearchKey, "0");
        manager.LeaveLobby();
        foreach (var player in manager.connectedPlayers) {
            player.Close();
            player.Connected = false;
        }
        manager.connectedPlayers.Clear();
    }

    private void leave() {
        UiKit.deselect();
        if (!canLeave()) return;
        leaveLobby();
        joinTarget = 0;
        say("Left the lobby", true);
        search(false);
        refresh();
    }

    private static bool ownLobby() {
        if (!inLobby || !SteamManager.LocalPlayerIsLobbyOwner) return false;
        return !string.IsNullOrEmpty(SteamManager.instance.currentLobby.GetData(PublicLobby.codeKey));
    }

    private static void openInvite() {
        if (inLobby) SteamFriends.OpenGameInviteOverlay(SteamManager.instance.currentLobby.Id);
    }

    private async void search(bool reset) {
        searchClock = searchInterval;
        if (searching || !SteamClient.IsValid) return;
        searching = true;
        failed = false;
        refresh();
        var list = new List<Entry>();
        try {
            var modded = await SteamMatchmaking.LobbyList.FilterDistanceWorldwide().WithKeyValue(PublicLobby.versionKey, Plugin.version).WithMaxResults(searchLimit).RequestAsync();
            if (modded != null) {
                foreach (var lobby in modded) {
                    list.Add(entry(lobby, false));
                }
            }
            var vanilla = await vanillaQuery().FilterDistanceWorldwide().RequestAsync();
            if (vanilla != null && vanilla.Length > 0) {
                var tiers = new Dictionary<ulong, int>();
                await markTier(tiers, vanillaQuery().FilterDistanceClose(), 0);
                await markTier(tiers, vanillaQuery(), 1);
                await markTier(tiers, vanillaQuery().FilterDistanceFar(), 2);
                foreach (var lobby in vanilla) {
                    var item = entry(lobby, true);
                    int tier;
                    item.tier = tiers.TryGetValue(lobby.Id.Value, out tier) ? tier : tierNames.Length - 1;
                    list.Add(item);
                }
            }
        }
        catch (Exception error) {
            failed = true;
            Plugin.log.LogWarning("Lobby search failed: " + error.Message);
        }
        list.Sort((first, second) => {
            if (first.vanilla != second.vanilla) return first.vanilla.CompareTo(second.vanilla);
            if (first.vanilla) return first.tier.CompareTo(second.tier);
            var a = first.ping < 0 ? int.MaxValue : first.ping;
            var b = second.ping < 0 ? int.MaxValue : second.ping;
            return a.CompareTo(b);
        });
        found = list;
        if (reset) scroll = 0;
        searching = false;
        searched = true;
        if (this != null && panel != null) refresh();
    }

    private static LobbyQuery vanillaQuery() {
        return SteamMatchmaking.LobbyList.WithKeyValue(PublicLobby.gameVersionKey, Constants.version).WithKeyValue(PublicLobby.vanillaSearchKey, "1").WithMaxResults(searchLimit);
    }

    private static async Task markTier(Dictionary<ulong, int> tiers, LobbyQuery query, int tier) {
        var lobbies = await query.RequestAsync();
        if (lobbies == null) return;
        foreach (var lobby in lobbies) {
            if (!tiers.ContainsKey(lobby.Id.Value)) tiers[lobby.Id.Value] = tier;
        }
    }

    private static string pingText(Entry item) {
        if (item.vanilla && !item.current) return tierNames[item.tier];
        return item.ping < 0 ? "?" : item.ping + " ms";
    }

    private static Entry entry(Lobby lobby, bool vanilla) {
        var item = new Entry();
        item.lobby = lobby;
        item.vanilla = vanilla;
        item.limit = lobby.MaxMembers > 0 ? lobby.MaxMembers : 4;
        item.players = lobby.MemberCount;
        item.ping = vanilla ? -1 : PublicLobby.ping(lobby);
        uint account;
        ulong hostId;
        if (!vanilla && ulong.TryParse(lobby.GetData(PublicLobby.hostIdKey), out hostId)) item.owner = hostId;
        if (vanilla && uint.TryParse(lobby.GetData(PublicLobby.vanillaOwnerKey), out account) && account != 0) {
            item.owner = accountBase + account;
            SteamFriends.RequestUserInformation(item.owner, true);
        }
        return item;
    }

    private static Entry currentEntry() {
        var lobby = SteamManager.instance.currentLobby;
        var item = new Entry();
        item.lobby = lobby;
        item.current = true;
        item.vanilla = string.IsNullOrEmpty(lobby.GetData(PublicLobby.codeKey));
        item.limit = lobby.MaxMembers > 0 ? lobby.MaxMembers : 4;
        item.players = lobby.MemberCount;
        item.owner = lobby.Owner.Id.Value;
        item.ping = -1;
        if (item.owner == SteamClient.SteamId.Value) {
            item.ping = 0;
            return item;
        }
        foreach (var player in SteamManager.instance.connectedPlayers) {
            if (player.id.Value == item.owner && player.Connected) item.ping = (int)(player.Ping * 1000f);
        }
        return item;
    }

    private List<Entry> visible() {
        var own = inLobby ? SteamManager.instance.currentLobby.Id.Value : 0;
        var list = new List<Entry>();
        if (inLobby) list.Add(currentEntry());
        foreach (var item in found) {
            if (item.lobby.Id.Value != own) list.Add(item);
        }
        return list;
    }

    private static string hostName(Entry item) {
        if (!item.vanilla && !item.current) {
            var host = item.lobby.GetData(PublicLobby.hostKey);
            return string.IsNullOrEmpty(host) ? "Unknown host" : host;
        }
        if (item.owner == 0) return "Unknown host";
        var name = new Friend(item.owner).Name;
        return string.IsNullOrEmpty(name) || name == "[unknown]" ? "Unknown host" : name;
    }

    private void refresh() {
        if (panel == null) return;
        var blocked = modsBlockVanilla();
        var list = visible();
        scroll = Mathf.Clamp(scroll, 0, Mathf.Max(0, list.Count - rowCount));
        for (var i = 0; i < rows.Count; i++) {
            var row = rows[i];
            row.entry = scroll + i < list.Count ? list[scroll + i] : null;
            if (row.rect.gameObject.activeSelf != (row.entry != null)) row.rect.gameObject.SetActive(row.entry != null);
            if (row.entry == null) continue;
            var item = row.entry;
            if (!item.vanilla && !item.current && item.ping < 0) item.ping = PublicLobby.ping(item.lobby);
            var usable = !item.current && item.players < item.limit && !(item.vanilla && blocked);
            row.button.interactable = usable;
            var colors = row.button.colors;
            colors.disabledColor = item.current ? currentFill : greyFill;
            row.button.colors = colors;
            row.fill.color = item.current ? Color.white : UiKit.cardFill;
            row.host.text = hostName(item);
            row.tag.text = typeOf(item);
            row.tag.color = item.current ? Color.white : UiKit.yellow;
            row.players.text = item.players + "/" + item.limit;
            row.ping.text = pingText(item);
            row.ping.color = item.current ? Color.white : pingColor(item);
            var alpha = usable || item.current ? 1f : 0.6f;
            row.host.alpha = row.tag.alpha = row.players.alpha = row.ping.alpha = alpha;
        }
        bar.gameObject.SetActive(list.Count > rowCount);
        if (list.Count > rowCount) {
            thumb.anchorMin = new Vector2(0f, 1f - (float)(scroll + rowCount) / list.Count);
            thumb.anchorMax = new Vector2(1f, 1f - (float)scroll / list.Count);
            thumb.offsetMin = thumb.offsetMax = Vector2.zero;
        }
        checkJoin();
        status.text = statusText(list.Count - (inLobby ? 1 : 0));
        status.gameObject.SetActive(status.text.Length > 0);
        lobbyText.text = typeText();
        showCode();
        lobbyButton.interactable = ownLobby();
        var leaving = canLeave();
        if (leaveRect.gameObject.activeSelf != leaving) leaveRect.gameObject.SetActive(leaving);
    }

    private string statusText(int count) {
        if (!SteamClient.IsValid) return "Steam is not running";
        if (count > 0) return "";
        if (searching) return "Searching";
        if (failed) return "Search failed";
        if (!searched) return "";
        return "No public lobbies";
    }

    private void say(string text, bool timed) {
        notice = string.IsNullOrEmpty(text) ? null : Chat.escape(text);
        messageClock = timed ? messageTime : 0f;
    }

    private void fail(string text, float time) {
        notice = "<color=#" + ColorUtility.ToHtmlStringRGB(ModList.missingColor) + ">" + Chat.escape(text) + "</color>";
        messageClock = time;
    }

    public static bool showError(string text) {
        if (instance == null || instance.panel == null || SceneManager.GetActiveScene().name != lobbyScene || string.IsNullOrEmpty(text)) return false;
        instance.joinTarget = 0;
        instance.fail(text, errorTime);
        return true;
    }

    private void checkJoin() {
        if (joinTarget == 0 || !inLobby) return;
        if (SteamManager.instance.currentLobby.Id.Value == joinTarget) {
            joinTarget = 0;
            say("Joined", true);
        }
        else if (Time.unscaledTime - joinedAt > joinTimeout) {
            joinTarget = 0;
            fail("Could not join", messageTime);
            search(false);
        }
    }

    private static string typeOf(Entry item) {
        if (item.vanilla) return "Vanilla";
        if (item.current && string.IsNullOrEmpty(item.lobby.GetData(PublicLobby.versionKey))) return "Private";
        return "Public";
    }

    private static string typeText() {
        if (!inLobby) return "No lobby";
        var lobby = SteamManager.instance.currentLobby;
        if (string.IsNullOrEmpty(lobby.GetData(PublicLobby.codeKey))) return "Vanilla lobby";
        return string.IsNullOrEmpty(lobby.GetData(PublicLobby.versionKey)) ? "Private" : "Public";
    }

    private void showCode() {
        var code = inLobby ? SteamManager.instance.currentLobby.GetData(PublicLobby.codeKey) : "";
        var shown = !string.IsNullOrEmpty(code);
        if (codeRect.gameObject.activeSelf != shown) codeRect.gameObject.SetActive(shown);
        if (!shown) return;
        var text = "Code  <size=130%><color=#" + ColorUtility.ToHtmlStringRGB(UiKit.yellow) + "><cspace=0.12em>" + code + "</cspace></color></size>";
        if (codeLabel.text == text) return;
        codeLabel.text = text;
        codeRect.sizeDelta = new Vector2(codeLabel.GetPreferredValues().x + codeHeight, codeHeight);
    }

    private static Color pingColor(Entry item) {
        if (item.vanilla) return RollColors.at(tierSteps[item.tier]);
        return item.ping < 0 ? Color.white : pingColor(item.ping);
    }

    public static Color pingColor(int ping) {
        var step = 0;
        while (step < pingSteps.Length && ping >= pingSteps[step]) step++;
        return RollColors.at(step / (float)pingSteps.Length);
    }

    private void join(Entry item) {
        if (Time.unscaledTime - joinedAt < joinDelay || SteamManager.instance == null || joinMethod == null) return;
        if (item.vanilla && modsBlockVanilla()) return;
        joinedAt = Time.unscaledTime;
        joinTarget = item.lobby.Id.Value;
        say("Joining", false);
        joinMethod.Invoke(SteamManager.instance, new object[] { item.lobby });
    }

    private async void joinCode() {
        var code = PublicLobby.clean(field.text);
        field.text = code;
        UiKit.deselect();
        if (joiningCode || !SteamClient.IsValid) return;
        if (code.Length != PublicLobby.codeLength) {
            fail("Enter a " + PublicLobby.codeLength + " character code", messageTime);
            return;
        }
        if (inLobby && SteamManager.instance.currentLobby.GetData(PublicLobby.codeKey) == code) {
            say("You are in this lobby", true);
            return;
        }
        joiningCode = true;
        say("Searching", false);
        Lobby[] result = null;
        try {
            result = await SteamMatchmaking.LobbyList.FilterDistanceWorldwide().WithKeyValue(PublicLobby.codeKey, code).WithMaxResults(1).RequestAsync();
        }
        catch (Exception error) {
            Plugin.log.LogWarning("Code search failed: " + error.Message);
        }
        joiningCode = false;
        if (this == null || panel == null) return;
        if (result == null || result.Length == 0) {
            fail("No lobby with this code", messageTime);
            return;
        }
        var item = entry(result[0], false);
        if (item.players >= item.limit) {
            fail("Lobby is full", messageTime);
            return;
        }
        join(item);
    }
}

public static class OnlineScreenPatches {
    [HarmonyPatch(typeof(ErrorHandlingTextDisconnect), nameof(ErrorHandlingTextDisconnect.SetMainMenuLogMessage))]
    public static class LobbyError {
        [HarmonyPrefix]
        private static bool prefix(string msg) {
            OnlineScreen.mismatch(msg);
            return !OnlineScreen.showError(msg);
        }
    }

    [HarmonyPatch(typeof(CSBox_online), "updatePing")]
    public static class BoxPing {
        private static readonly AccessTools.FieldRef<CSBox_online, int> shown = AccessTools.FieldRefAccess<CSBox_online, int>("currentlyDisplayedPing");

        [HarmonyPostfix]
        private static void postfix(CSBox_online __instance) {
            var text = __instance.pingText;
            if (text == null) return;
            if (text.outlineWidth < 0.2f) {
                text.outlineWidth = 0.2f;
                text.outlineColor = new Color32(0, 0, 0, 255);
            }
            text.color = OnlineScreen.pingColor(shown(__instance));
        }
    }

    [HarmonyPatch(typeof(CharacterSelectHandler_online), "CanClickFindPlayers")]
    public static class Find {
        [HarmonyPrefix]
        private static bool prefix(ref bool __result) {
            __result = false;
            return false;
        }
    }

    [HarmonyPatch(typeof(CharacterSelectHandler_online), "HoverFindButton")]
    public static class Hover {
        [HarmonyPrefix]
        private static bool prefix(CharacterSelectHandler_online __instance, ref bool ___selectedStartButton) {
            Traverse.Create(__instance).Method("HoverStartButton").GetValue();
            ___selectedStartButton = true;
            return false;
        }
    }

    [HarmonyPatch(typeof(CharacterSelectHandler_online), "ClickFindButton")]
    public static class Click {
        [HarmonyPrefix]
        private static bool prefix(CharacterSelectHandler_online __instance) {
            Traverse.Create(__instance).Method("ClickStartButton").GetValue();
            return false;
        }
    }

    [HarmonyPatch(typeof(CharSelectClickToJoin), "LateUpdate")]
    public static class Join {
        [HarmonyPrefix]
        private static bool prefix() {
            return !OnlineScreen.overPanel;
        }
    }

    [HarmonyPatch(typeof(CharacterSelectHandler_online), "Update")]
    public static class Handler {
        private static bool swapped;
        private static Gamepad pad;
        private static bool occupied;

        [HarmonyPrefix]
        private static bool prefix(CharacterSelectHandler_online __instance) {
            if (OnlineScreen.typing || Chat.blocking || SettingsMenu.blocking && backPressed()) return false;
            var box = __instance.characterSelectBox;
            if (!OnlineScreen.navigating || box == null) return true;
            swapped = true;
            pad = box.currentGamePad;
            occupied = CharacterSelectBox.keyboardMouseIsOccupied;
            box.currentGamePad = null;
            CharacterSelectBox.keyboardMouseIsOccupied = true;
            return true;
        }

        private static bool backPressed() {
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.backspaceKey.wasPressedThisFrame)) return true;
            foreach (var gamepad in Gamepad.all) {
                if (gamepad.selectButton.wasPressedThisFrame) return true;
            }
            return false;
        }

        [HarmonyFinalizer]
        private static void finalizer(CharacterSelectHandler_online __instance) {
            if (!swapped) return;
            swapped = false;
            if (__instance.characterSelectBox != null) __instance.characterSelectBox.currentGamePad = pad;
            CharacterSelectBox.keyboardMouseIsOccupied = occupied;
            pad = null;
        }
    }
}
