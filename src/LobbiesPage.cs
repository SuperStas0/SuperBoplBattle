using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Steamworks;
using Lobby = Steamworks.Data.Lobby;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class LobbiesPage {
    private const float buttonWidth = 260f;
    private const float buttonHeight = 52f;
    private const float buttonGap = 12f;
    private const float rowHeight = 60f;
    private const float rowGap = 8f;
    private const float rowsTop = 120f;
    private const int rowCount = 8;

    private static readonly MethodInfo joinMethod = AccessTools.Method(typeof(SteamManager), "JoinLobby", new Type[] { typeof(Lobby) });

    private class Row {
        public RectTransform rect;
        public TextMeshProUGUI host;
        public TextMeshProUGUI players;
        public Lobby? lobby;
    }

    private readonly RectTransform page;
    private readonly RectTransform rowArea;
    private readonly TextMeshProUGUI status;
    private readonly TextMeshProUGUI publicText;
    private readonly List<Row> rows = new List<Row>();
    private readonly Action close;
    private List<Lobby> found = new List<Lobby>();
    private bool searching;
    private bool searched;
    private bool failed;
    private string shownStatus;
    private string shownPublic;

    public LobbiesPage(RectTransform parent, PadNav nav, Action close) {
        this.close = close;
        page = UiKit.rect("Lobbies", parent);
        UiKit.stretch(page, Vector2.zero, Vector2.one);
        page.offsetMin = new Vector2(40f, 66f);
        page.offsetMax = new Vector2(-40f, -96f);
        var toggle = topButton("Public lobby", 0, () => PublicLobby.enabled.Value = !PublicLobby.enabled.Value);
        publicText = toggle.GetComponentInChildren<TextMeshProUGUI>();
        nav.addButton(toggle, () => PublicLobby.enabled.Value = !PublicLobby.enabled.Value, "Public lobby", null, null);
        var invite = topButton("Invite friends", 1, openInvite);
        nav.addButton(invite, openInvite, "Invite friends", null, () => inLobby);
        var refresh = topButton("Refresh", 2, search);
        nav.addButton(refresh, search, "Refresh lobbies", null, () => !searching && SteamClient.IsValid);
        status = UiKit.label(page, "", 26f, Color.white, TextAlignmentOptions.MidlineLeft);
        status.rectTransform.anchorMin = new Vector2(0f, 1f);
        status.rectTransform.anchorMax = new Vector2(1f, 1f);
        status.rectTransform.pivot = new Vector2(0.5f, 1f);
        status.rectTransform.offsetMin = new Vector2(8f, -rowsTop + 8f);
        status.rectTransform.offsetMax = new Vector2(-8f, -buttonHeight - 8f);
        UiKit.fit(status, 14f, 26f);
        rowArea = UiKit.rect("Rows", page);
        UiKit.stretch(rowArea, Vector2.zero, Vector2.one);
        rowArea.offsetMax = new Vector2(0f, -rowsTop);
        for (var i = 0; i < rowCount; i++) {
            createRow(nav, i);
        }
    }

    public RectTransform area {
        get {
            return page;
        }
    }

    private static bool inLobby {
        get {
            return SteamClient.IsValid && SteamManager.instance != null && SteamManager.instance.currentLobby.Id.IsValid;
        }
    }

    public void setActive(bool value) {
        if (value && !page.gameObject.activeSelf && !searching) search();
        page.gameObject.SetActive(value);
    }

    private RectTransform topButton(string label, int index, Action action) {
        var item = UiKit.button(page, label, label, 26f, () => action());
        item.anchorMin = item.anchorMax = item.pivot = new Vector2(0f, 1f);
        item.anchoredPosition = new Vector2(index * (buttonWidth + buttonGap), 0f);
        item.sizeDelta = new Vector2(buttonWidth, buttonHeight);
        return item;
    }

    private void createRow(PadNav nav, int index) {
        Image fill;
        var rect = UiKit.frame(rowArea, "Lobby " + index, UiKit.cardFill, 3f, out fill, 16, 13);
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(0f, -(index * (rowHeight + rowGap) + rowHeight));
        rect.offsetMax = new Vector2(0f, -index * (rowHeight + rowGap));
        var row = new Row();
        row.rect = rect;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = fill;
        UiKit.tint(button, UiKit.cardFill);
        button.onClick.AddListener(() => {
            join(row);
            UiKit.deselect();
        });
        rect.gameObject.AddComponent<PressEffect>();
        row.host = UiKit.label(fill.transform, "", 28f, Color.white, TextAlignmentOptions.MidlineLeft);
        UiKit.stretch(row.host.rectTransform, Vector2.zero, Vector2.one);
        row.host.margin = new Vector4(20f, 0f, 160f, 0f);
        UiKit.fit(row.host, 14f, 28f);
        row.players = UiKit.label(fill.transform, "", 28f, Color.white, TextAlignmentOptions.MidlineRight);
        UiKit.stretch(row.players.rectTransform, Vector2.zero, Vector2.one);
        row.players.margin = new Vector4(20f, 0f, 20f, 0f);
        rect.gameObject.SetActive(false);
        rows.Add(row);
        nav.addButton(rect, () => join(row), "Lobby", null, () => row.lobby != null);
    }

    private static void openInvite() {
        if (inLobby) SteamFriends.OpenGameInviteOverlay(SteamManager.instance.currentLobby.Id);
    }

    private async void search() {
        if (searching || !SteamClient.IsValid) return;
        searching = true;
        failed = false;
        show();
        var list = new List<Lobby>();
        try {
            var query = SteamMatchmaking.LobbyList.FilterDistanceWorldwide().WithKeyValue(PublicLobby.versionKey, Plugin.version).WithSlotsAvailable(1).WithMaxResults(rowCount + 1);
            var result = await query.RequestAsync();
            var own = inLobby ? SteamManager.instance.currentLobby.Id.Value : 0;
            if (result != null) {
                foreach (var lobby in result) {
                    if (lobby.Id.Value != own && list.Count < rowCount) list.Add(lobby);
                }
            }
        }
        catch (Exception error) {
            failed = true;
            Plugin.log.LogWarning("Lobby search failed: " + error.Message);
        }
        found = list;
        searching = false;
        searched = true;
        show();
    }

    private void show() {
        for (var i = 0; i < rows.Count; i++) {
            var row = rows[i];
            row.lobby = !searching && i < found.Count ? found[i] : (Lobby?)null;
            if (row.rect.gameObject.activeSelf != (row.lobby != null)) row.rect.gameObject.SetActive(row.lobby != null);
            if (row.lobby == null) continue;
            var lobby = row.lobby.Value;
            var host = lobby.GetData(PublicLobby.hostKey);
            row.host.text = string.IsNullOrEmpty(host) ? "Unknown host" : host;
            row.players.text = lobby.MemberCount + " / " + lobby.MaxMembers;
        }
    }

    private void join(Row row) {
        if (row.lobby == null || SteamManager.instance == null || joinMethod == null) return;
        joinMethod.Invoke(SteamManager.instance, new object[] { row.lobby.Value });
        found = new List<Lobby>();
        searched = false;
        show();
        close();
    }

    private string statusText() {
        if (!SteamClient.IsValid) return "Steam is not running";
        if (!PublicLobby.inLobbyScene) return "Open online play to join a lobby";
        if (searching) return "Searching";
        if (failed) return "Search failed";
        if (!searched) return "";
        if (found.Count == 0) return "No public lobbies with SuperBoplBattle " + Plugin.version;
        return "Click a lobby to join it";
    }

    public void update() {
        var text = statusText();
        if (text != shownStatus) {
            shownStatus = text;
            status.text = text;
        }
        var value = "Public lobby: " + (PublicLobby.enabled.Value ? "On" : "Off");
        if (value != shownPublic) {
            shownPublic = value;
            publicText.text = value;
        }
        var joinable = PublicLobby.inLobbyScene;
        if (rowArea.gameObject.activeSelf != joinable) rowArea.gameObject.SetActive(joinable);
    }
}
