using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class NetStats : MonoBehaviour {
    private const float interval = 0.5f;
    private const float textSize = 24f;
    private const float cornerRight = 136f;
    private const float cornerTop = 24f;
    private const string labelName = "SuperBoplBattlePing";

    private static readonly AccessTools.FieldRef<Host, List<Client>> clientsField = AccessTools.FieldRefAccess<Host, List<Client>>("clients");
    private static readonly AccessTools.FieldRef<HandleAbilitySelectUI, AbilitySelectCircle[]> selectorsField = AccessTools.FieldRefAccess<HandleAbilitySelectUI, AbilitySelectCircle[]>("Selectors");

    private GameObject root;
    private TextMeshProUGUI corner;
    private HandleAbilitySelectUI selectUi;
    private readonly Dictionary<AbilitySelectCircle, TextMeshProUGUI> labels = new Dictionary<AbilitySelectCircle, TextMeshProUGUI>();
    private readonly List<AbilitySelectCircle> gone = new List<AbilitySelectCircle>();
    private float clock;
    private int frames;

    private void Update() {
        frames++;
        clock += Time.unscaledDeltaTime;
        if (!Features.displayStats.Value) {
            if (root != null && root.activeSelf) root.SetActive(false);
            hideLabels();
            frames = 0;
            clock = 0f;
            return;
        }
        if (clock < interval) return;
        var fps = Mathf.RoundToInt(frames / clock);
        frames = 0;
        clock = 0f;
        if (!ready()) return;
        if (!root.activeSelf) root.SetActive(true);
        var online = GameLobby.isOnlineGame && !GameLobby.isPlayingAReplay && SteamManager.instance != null;
        var text = fps + " FPS";
        if (online) {
            var ping = ownPing();
            text += "\n" + (ping < 0 ? "-" : ping.ToString()) + " ms";
        }
        corner.text = text;
        updateLabels(online);
    }

    private bool ready() {
        if (root != null) return true;
        if (UiKit.font == null) return false;
        root = new GameObject("SuperBoplBattleStats", typeof(Canvas), typeof(CanvasScaler));
        root.transform.SetParent(transform, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 990;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        corner = UiKit.label(root.transform, "", textSize, Color.white, TextAlignmentOptions.TopRight);
        corner.rectTransform.anchorMin = corner.rectTransform.anchorMax = corner.rectTransform.pivot = new Vector2(1f, 1f);
        corner.rectTransform.anchoredPosition = new Vector2(-cornerRight, -cornerTop);
        corner.rectTransform.sizeDelta = new Vector2(240f, textSize * 2.6f);
        corner.outlineWidth = 0.25f;
        corner.outlineColor = new Color32(0, 0, 0, 255);
        return true;
    }

    private static int ownPing() {
        var highest = -1;
        var host = SteamManager.networkClientHandle;
        if (!GameSession.inMenus && host != null) {
            var clients = clientsField(host);
            if (clients != null) {
                foreach (var client in clients) {
                    if (client != null && client.ping >= 0.0) highest = Mathf.Max(highest, Mathf.RoundToInt((float)client.ping));
                }
            }
            return highest;
        }
        foreach (var connection in SteamManager.instance.connectedPlayers) {
            if (connection != null && connection.Ping > 0f) highest = Mathf.Max(highest, Mathf.RoundToInt(connection.Ping * 1000f));
        }
        return highest;
    }

    private static int pingOf(int playerId) {
        var host = SteamManager.networkClientHandle;
        var clients = host == null ? null : clientsField(host);
        if (clients == null) return -1;
        foreach (var client in clients) {
            if (client != null && client.PlayerId == playerId) return client.ping < 0.0 ? -1 : Mathf.RoundToInt((float)client.ping);
        }
        return -1;
    }

    private void updateLabels(bool online) {
        if (!online || GameSession.inMenus) {
            hideLabels();
            return;
        }
        if (selectUi == null) selectUi = FindObjectOfType<HandleAbilitySelectUI>();
        var selectors = selectUi == null ? null : selectorsField(selectUi);
        var players = PlayerHandler.Get();
        if (selectors == null || players == null) {
            hideLabels();
            return;
        }
        foreach (var selector in selectors) {
            if (selector == null) continue;
            var player = players.GetPlayer(selector.GetPlayerId());
            var shown = selector.isActiveAndEnabled && !selector.IsDisabled() && player != null && !player.IsLocalPlayer;
            TextMeshProUGUI label;
            labels.TryGetValue(selector, out label);
            if (!shown) {
                if (label != null && label.gameObject.activeSelf) label.gameObject.SetActive(false);
                continue;
            }
            if (label == null) {
                label = create(selector.trans);
                labels[selector] = label;
            }
            var ping = pingOf(player.Id);
            label.text = (ping < 0 ? "-" : ping.ToString()) + " ms";
            if (!label.gameObject.activeSelf) label.gameObject.SetActive(true);
        }
        gone.Clear();
        foreach (var pair in labels) {
            if (pair.Key == null || pair.Value == null) gone.Add(pair.Key);
        }
        foreach (var key in gone) {
            labels.Remove(key);
        }
    }

    private static TextMeshProUGUI create(RectTransform parent) {
        var height = Mathf.Max(parent.rect.height, 1f);
        var label = UiKit.label(parent, "", height * 0.28f, Color.white, TextAlignmentOptions.Top);
        label.name = labelName;
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        label.rectTransform.pivot = new Vector2(0.5f, 1f);
        label.rectTransform.anchoredPosition = new Vector2(0f, -height * 0.04f);
        label.rectTransform.sizeDelta = new Vector2(parent.rect.width * 1.5f, height * 0.36f);
        label.outlineWidth = 0.25f;
        label.outlineColor = new Color32(0, 0, 0, 255);
        return label;
    }

    private void hideLabels() {
        foreach (var pair in labels) {
            if (pair.Value != null && pair.Value.gameObject.activeSelf) pair.Value.gameObject.SetActive(false);
        }
    }
}
