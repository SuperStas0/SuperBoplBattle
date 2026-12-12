using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Steamworks;
using Lobby = Steamworks.Data.Lobby;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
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
    private const float textInterval = 0.5f;
    private const float joinDelay = 2f;
    private const float joinTimeout = 6f;
    private const float messageTime = 4f;
    private const float searchInterval = 30f;
    private const ulong accountBase = 76561197960265728UL;
    private static readonly Color greyFill = new Color(0.42f, 0.55f, 0.68f, 1f);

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
        public int players;
        public int limit;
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

    private CharacterSelectHandler_online handler;
    private Canvas canvas;
    private RectTransform panel;
    private RectTransform lobbyRect;
    private TextMeshProUGUI findText;
    private Button lobbyButton;
    private TextMeshProUGUI lobbyText;
    private TMP_InputField field;
    private TextMeshProUGUI message;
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
    private int focusFrame = -10;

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

    private void Awake() {
        instance = this;
    }

    private void Update() {
        if (panel == null) {
            rows.Clear();
            handler = null;
            if (SceneManager.GetActiveScene().name != "ChSelect_online" || UiKit.font == null) return;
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
            PublicLobby.startRelay();
            search(true);
        }
        if (field != null && field.isFocused) focusFrame = Time.frameCount;
        hideFind();
        follow();
        wheel();
        if (messageClock > 0f) {
            messageClock -= Time.unscaledDeltaTime;
            if (messageClock <= 0f) message.text = "";
        }
        searchClock -= Time.unscaledDeltaTime;
        if (searchClock <= 0f) search(false);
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
        lobbyRect.sizeDelta = new Vector2(310f, 117f);
        lobbyRect.localScale = new Vector3(scale, scale, 1f);
        findText = (TextMeshProUGUI)findTextField.GetValue(handler);
        follow();
        lobbyButton = lobbyRect.GetComponent<Button>();
        lobbyText = lobbyRect.GetComponentInChildren<TextMeshProUGUI>();
        UiKit.fit(lobbyText, 14f, 30f);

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
        var hint = UiKit.label(viewport, "Code", 30f, new Color(UiKit.dark.r, UiKit.dark.g, UiKit.dark.b, 0.45f), TextAlignmentOptions.Center);
        UiKit.stretch(hint.rectTransform, Vector2.zero, Vector2.one);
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
        field.selectionColor = new Color(UiKit.yellow.r, UiKit.yellow.g, UiKit.yellow.b, 0.6f);
        field.onValidateInput = (value, index, character) => {
            var upper = char.ToUpperInvariant(character);
            return PublicLobby.clean(upper.ToString()).Length == 1 ? upper : '\0';
        };
        field.onSubmit.AddListener(value => joinCode());

        var join = UiKit.button(panel, "Join", "Join", 28f, joinCode);
        place(join, pad + 210f, pad, 120f, topHeight);
        message = UiKit.label(panel, "", 24f, UiKit.yellow, TextAlignmentOptions.MidlineLeft);
        place(message.rectTransform, pad + 344f, pad, 320f, topHeight);
        UiKit.fit(message, 14f, 24f);
        var refreshButton = UiKit.button(panel, "Refresh", "Refresh", 28f, () => search(true));
        placeRight(refreshButton, pad, pad, 160f, topHeight);
        var invite = UiKit.button(panel, "Invite", "Invite", 28f, openInvite);
        placeRight(invite, pad + 170f, pad, 150f, topHeight);

        var header = UiKit.rect("Header", panel);
        header.anchorMin = new Vector2(0f, 1f);
        header.anchorMax = new Vector2(1f, 1f);
        header.pivot = new Vector2(0.5f, 1f);
        header.offsetMin = new Vector2(pad, -headerTop - headerHeight);
        header.offsetMax = new Vector2(-pad, -headerTop);
        columns(header, "Host", "", "Players", "Ping", UiKit.yellow, 24f);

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
        lobbyRect.position = findText.rectTransform.TransformPoint(findText.rectTransform.rect.center);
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

    private void toggleType() {
        if (!ownLobby()) return;
        PublicLobby.enabled.Value = !PublicLobby.enabled.Value;
        OnlineSync.changed();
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
            var vanilla = await SteamMatchmaking.LobbyList.FilterDistanceWorldwide().WithKeyValue(PublicLobby.gameVersionKey, Constants.version).WithKeyValue(PublicLobby.vanillaSearchKey, "1").WithMaxResults(searchLimit).RequestAsync();
            if (vanilla != null) {
                foreach (var lobby in vanilla) {
                    list.Add(entry(lobby, true));
                }
            }
        }
        catch (Exception error) {
            failed = true;
            Plugin.log.LogWarning("Lobby search failed: " + error.Message);
        }
        list.Sort((first, second) => {
            var a = first.ping < 0 ? int.MaxValue : first.ping;
            var b = second.ping < 0 ? int.MaxValue : second.ping;
            if (a != b) return a.CompareTo(b);
            return first.vanilla.CompareTo(second.vanilla);
        });
        found = list;
        if (reset) scroll = 0;
        searching = false;
        searched = true;
        if (this != null && panel != null) refresh();
    }

    private static Entry entry(Lobby lobby, bool vanilla) {
        var item = new Entry();
        item.lobby = lobby;
        item.vanilla = vanilla;
        item.limit = lobby.MaxMembers > 0 ? lobby.MaxMembers : 4;
        item.players = lobby.MemberCount;
        item.ping = vanilla ? -1 : PublicLobby.ping(lobby);
        uint account;
        if (vanilla && uint.TryParse(lobby.GetData(PublicLobby.vanillaOwnerKey), out account) && account != 0) {
            item.owner = accountBase + account;
            SteamFriends.RequestUserInformation(item.owner, true);
        }
        return item;
    }

    private List<Entry> visible() {
        var own = inLobby ? SteamManager.instance.currentLobby.Id.Value : 0;
        var list = new List<Entry>();
        foreach (var item in found) {
            if (item.lobby.Id.Value != own) list.Add(item);
        }
        return list;
    }

    private static string hostName(Entry item) {
        if (!item.vanilla) {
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
            if (!item.vanilla && item.ping < 0) item.ping = PublicLobby.ping(item.lobby);
            var usable = item.players < item.limit && !(item.vanilla && blocked);
            row.button.interactable = usable;
            var colors = row.button.colors;
            colors.disabledColor = greyFill;
            row.button.colors = colors;
            row.host.text = hostName(item);
            row.tag.text = item.vanilla ? "Vanilla" : "";
            row.players.text = item.players + "/" + item.limit;
            row.ping.text = item.ping < 0 ? "?" : item.ping + " ms";
            var alpha = usable ? 1f : 0.6f;
            row.host.alpha = row.tag.alpha = row.players.alpha = row.ping.alpha = alpha;
        }
        bar.gameObject.SetActive(list.Count > rowCount);
        if (list.Count > rowCount) {
            thumb.anchorMin = new Vector2(0f, 1f - (float)(scroll + rowCount) / list.Count);
            thumb.anchorMax = new Vector2(1f, 1f - (float)scroll / list.Count);
            thumb.offsetMin = thumb.offsetMax = Vector2.zero;
        }
        checkJoin();
        status.text = statusText(list.Count);
        status.gameObject.SetActive(status.text.Length > 0);
        lobbyText.text = typeText();
        lobbyButton.interactable = ownLobby();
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
        message.text = text;
        messageClock = timed ? messageTime : 0f;
    }

    private void checkJoin() {
        if (joinTarget == 0 || !inLobby) return;
        if (SteamManager.instance.currentLobby.Id.Value == joinTarget) {
            joinTarget = 0;
            say("Joined", true);
        }
        else if (Time.unscaledTime - joinedAt > joinTimeout) {
            joinTarget = 0;
            say("Could not join", true);
            search(false);
        }
    }

    private static string typeText() {
        if (!inLobby) return "No lobby";
        var lobby = SteamManager.instance.currentLobby;
        var code = lobby.GetData(PublicLobby.codeKey);
        if (string.IsNullOrEmpty(code)) return "Vanilla lobby";
        var type = string.IsNullOrEmpty(lobby.GetData(PublicLobby.versionKey)) ? "Private" : "Public";
        return type + "\nCode " + code;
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
            say("Enter a " + PublicLobby.codeLength + " character code", true);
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
            say("No lobby with this code", true);
            return;
        }
        var item = entry(result[0], false);
        if (item.players >= item.limit) {
            say("Lobby is full", true);
            return;
        }
        join(item);
    }
}

public static class OnlineScreenPatches {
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
    public static class Typing {
        [HarmonyPrefix]
        private static bool prefix() {
            return !OnlineScreen.typing;
        }
    }
}
