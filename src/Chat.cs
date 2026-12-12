using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using BoplFixedMath;
using HarmonyLib;
using Steamworks;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Lobby = Steamworks.Data.Lobby;

namespace SuperBoplBattle;

public class Chat : MonoBehaviour {
    private const string prefix = "SuperBoplBattle.chat:";
    private const string typingKey = "SuperBoplBattle.typing";
    private const string lobbyScene = "ChSelect_online";
    private const string shadow = "_ShadowColor";
    private const int maxLength = 120;
    private const int maxLines = 8;
    private const float fadeDelay = 8f;
    private const float fadeTime = 1f;
    private const float boxWidth = 620f;
    private const float margin = 24f;
    private const float pad = 10f;
    private const float textSize = 24f;
    private const float iconSize = 40f;
    private const float lineGap = 6f;
    private const float inputHeight = 40f;
    private const float backspaceDelay = 0.4f;
    private const float backspaceRate = 0.04f;
    private const float caretRate = 0.5f;
    private const float dotsSize = 36f;
    private const float dotsGap = 4f;
    private static readonly Color backFill = new Color(0f, 0f, 0f, 0.45f);
    private static readonly Color inputFill = new Color(0f, 0f, 0f, 0.35f);
    private static readonly Color hintColor = new Color(1f, 1f, 1f, 0.5f);
    private static readonly Regex closeTag = new Regex("</noparse>", RegexOptions.IgnoreCase);

    private class Line {
        public RectTransform rect;
        public TextMeshProUGUI label;
    }

    private static Chat instance;
    private static int closedFrame = -10;
    private static bool releaseWait;
    private static Sprite character;

    private readonly List<Line> lines = new List<Line>();
    private readonly StringBuilder draft = new StringBuilder();
    private readonly Dictionary<ulong, TextMeshProUGUI> dots = new Dictionary<ulong, TextMeshProUGUI>();
    private readonly HashSet<ulong> dotted = new HashSet<ulong>();
    private GameObject root;
    private RectTransform rootRect;
    private RectTransform box;
    private CanvasGroup group;
    private RectTransform input;
    private TextMeshProUGUI inputLabel;
    private RectTransform dotLayer;
    private Keyboard hooked;
    private bool typingNow;
    private bool failed;
    private float lastActive = -100f;
    private float backspaceClock;
    private int handledFrame = -1;
    private ulong lobbyId;
    private string publishedTyping;

    public static bool typing {
        get {
            return instance != null && instance.typingNow;
        }
    }

    public static float top {
        get {
            if (instance == null || instance.box == null || !instance.box.gameObject.activeInHierarchy) return 0f;
            return instance.box.anchoredPosition.y + instance.box.sizeDelta.y;
        }
    }

    public static bool blocking {
        get {
            return typing || closedFrame == Time.frameCount || releaseWait;
        }
    }

    private void Awake() {
        instance = this;
        SteamMatchmaking.OnChatMessage += received;
        InputSystem.onAfterUpdate += early;
    }

    private void OnDestroy() {
        SteamMatchmaking.OnChatMessage -= received;
        InputSystem.onAfterUpdate -= early;
        unhook();
    }

    private static bool available(out Lobby lobby) {
        lobby = default(Lobby);
        var manager = SteamManager.instance;
        if (manager == null || !SteamClient.IsValid || !manager.currentLobby.Id.IsValid || GameLobby.isPlayingAReplay) return false;
        lobby = manager.currentLobby;
        return !string.IsNullOrEmpty(lobby.GetData(PublicLobby.codeKey));
    }

    private static bool canOpen() {
        return !SettingsMenu.open && !PauseMenu.open && !OnlineScreen.typing && !OnlineScreen.navigating && !ValueField.busy;
    }

    private void early() {
        if (failed || InputState.currentUpdateType == InputUpdateType.BeforeRender || handledFrame == Time.frameCount) return;
        handledFrame = Time.frameCount;
        try {
            keys();
        }
        catch (Exception error) {
            failed = true;
            close();
            Plugin.log.LogError(error);
        }
    }

    private void keys() {
        var keyboard = Keyboard.current;
        if (releaseWait && (keyboard == null || !keyboard.enterKey.isPressed && !keyboard.numpadEnterKey.isPressed && !keyboard.escapeKey.isPressed)) releaseWait = false;
        Lobby lobby;
        var usable = available(out lobby);
        if (keyboard == null || !usable) {
            if (typingNow) close();
            return;
        }
        var enter = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
        if (!typingNow) {
            if (enter && !blocking && canOpen()) open(keyboard);
            return;
        }
        if (enter) {
            send(lobby);
            close();
            return;
        }
        if (keyboard.escapeKey.wasPressedThisFrame) {
            close();
            return;
        }
        if (!keyboard.backspaceKey.isPressed) return;
        if (keyboard.backspaceKey.wasPressedThisFrame) {
            erase();
            backspaceClock = backspaceDelay;
            return;
        }
        backspaceClock -= Time.unscaledDeltaTime;
        if (backspaceClock > 0f) return;
        erase();
        backspaceClock = backspaceRate;
    }

    private void erase() {
        if (draft.Length > 0) draft.Length--;
        lastActive = Time.unscaledTime;
    }

    private void open(Keyboard keyboard) {
        typingNow = true;
        draft.Clear();
        hooked = keyboard;
        hooked.onTextInput += textInput;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        lastActive = Time.unscaledTime;
    }

    private void close() {
        if (!typingNow) return;
        typingNow = false;
        closedFrame = Time.frameCount;
        releaseWait = true;
        unhook();
        lastActive = Time.unscaledTime;
    }

    private void unhook() {
        if (hooked != null) hooked.onTextInput -= textInput;
        hooked = null;
    }

    private void textInput(char character) {
        if (!typingNow || char.IsControl(character) || char.IsSurrogate(character) || draft.Length >= maxLength) return;
        draft.Append(character);
        lastActive = Time.unscaledTime;
    }

    private void send(Lobby lobby) {
        var text = draft.ToString().Trim();
        if (text.Length == 0) return;
        lobby.SendChatString(prefix + text);
        add(SteamClient.SteamId.Value, SteamClient.Name, text);
    }

    private void received(Lobby lobby, Friend sender, string message) {
        try {
            if (message == null || !message.StartsWith(prefix) || sender.Id.Value == SteamClient.SteamId.Value) return;
            Lobby current;
            if (!available(out current) || current.Id.Value != lobby.Id.Value) return;
            var text = message.Substring(prefix.Length).Trim();
            if (text.Length > maxLength) text = text.Substring(0, maxLength);
            if (text.Length > 0) add(sender.Id.Value, sender.Name, text);
        }
        catch (Exception error) {
            Plugin.log.LogError(error);
        }
    }

    private static string escape(string text) {
        return "<noparse>" + closeTag.Replace(text ?? "", "<\u200B/noparse>") + "</noparse>";
    }

    private void add(ulong sender, string name, string text) {
        if (!ready()) return;
        var line = new Line();
        line.rect = UiKit.rect("Line", box);
        line.rect.anchorMin = line.rect.anchorMax = line.rect.pivot = Vector2.zero;
        Material material;
        var color = lookOf(sender, out material);
        var icon = UiKit.rect("Character", line.rect);
        icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0f, 1f);
        icon.sizeDelta = new Vector2(iconSize, iconSize);
        icon.anchoredPosition = Vector2.zero;
        var sprite = characterSprite();
        if (sprite != null) {
            var picture = icon.gameObject.AddComponent<Image>();
            picture.sprite = sprite;
            picture.preserveAspect = true;
            picture.raycastTarget = false;
            if (material != null) picture.material = material;
        }
        else UiKit.fill(icon, color, 20).raycastTarget = false;
        line.label = UiKit.label(line.rect, "", textSize, Color.white, TextAlignmentOptions.TopLeft);
        line.label.richText = true;
        line.label.enableWordWrapping = true;
        line.label.text = "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + escape(string.IsNullOrEmpty(name) ? "Unknown" : name) + "</color>  " + escape(text);
        var textRect = line.label.rectTransform;
        textRect.anchorMin = textRect.anchorMax = textRect.pivot = new Vector2(0f, 1f);
        textRect.anchoredPosition = new Vector2(iconSize + pad, 0f);
        textRect.sizeDelta = new Vector2(boxWidth - pad * 3f - iconSize, 0f);
        lines.Add(line);
        while (lines.Count > maxLines) {
            Destroy(lines[0].rect.gameObject);
            lines.RemoveAt(0);
        }
        lastActive = Time.unscaledTime;
    }

    private static Sprite characterSprite() {
        if (character != null) return character;
        var ui = FindObjectOfType<HandleAbilitySelectUI>(true);
        var list = ui != null ? Traverse.Create(ui).Field("WinnerCharacters").GetValue<Sprite[]>() : null;
        if (list != null && list.Length > 0 && list[0] != null) character = list[0];
        if (character != null) return character;
        var select = FindObjectOfType<SelectColor>(true);
        if (select != null && select.character != null) character = select.character.sprite;
        return character;
    }

    private static Color lookOf(ulong id, out Material material) {
        material = null;
        var manager = SteamManager.instance;
        if (SceneManager.GetActiveScene().name == lobbyScene) {
            var handler = FindObjectOfType<CharacterSelectHandler_online>();
            if (handler == null || handler.playerColors == null) return Color.white;
            if (id == SteamClient.SteamId.Value) {
                var box = handler.characterSelectBox;
                if (box == null) return Color.white;
                foreach (var item in box.selectables) {
                    var select = item as SelectColor;
                    if (select != null && select.selectedIndex >= 0 && select.selectedIndex < select.playerColors.Length) return lookOf(select.playerColors[select.selectedIndex], out material);
                }
                return Color.white;
            }
            if (manager == null) return Color.white;
            foreach (var player in manager.connectedPlayers) {
                if (player.id.Value != id) continue;
                foreach (var color in handler.playerColors.playerColors) {
                    if (color.colorIndex == player.lobby_color) return lookOf(color, out material);
                }
            }
            return Color.white;
        }
        var players = PlayerHandler.Get();
        if (players == null) return Color.white;
        foreach (var player in players.PlayerList()) {
            if (player.steamId.Value != id || player.Color == null) continue;
            material = player.Color;
            return shadowOf(player.Color);
        }
        return Color.white;
    }

    private static Color lookOf(PlayerColor color, out Material material) {
        material = color.uiMaterial;
        return shadowOf(color.playerMaterial);
    }

    private static Color shadowOf(Material material) {
        if (material == null || !material.HasProperty(shadow)) return Color.white;
        var color = material.GetColor(shadow);
        color.a = 1f;
        return color;
    }

    private bool ready() {
        if (root != null) return true;
        if (Settings.Get() == null || LocalizedText.localizationTable == null) return false;
        UiKit.font = LocalizedText.localizationTable.GetFont(Settings.Get().Language, false);
        root = new GameObject("SuperBoplBattleChat", typeof(Canvas), typeof(CanvasScaler));
        root.transform.SetParent(transform, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1050;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        rootRect = root.GetComponent<RectTransform>();
        dotLayer = UiKit.rect("Typing", root.transform);
        UiKit.stretch(dotLayer, Vector2.zero, Vector2.one);
        box = UiKit.rect("Chat", root.transform);
        box.anchorMin = box.anchorMax = box.pivot = Vector2.zero;
        box.anchoredPosition = new Vector2(margin, margin);
        group = box.gameObject.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
        UiKit.fill(box, backFill, 16).raycastTarget = false;
        input = UiKit.rect("Input", box);
        input.anchorMin = input.anchorMax = input.pivot = Vector2.zero;
        input.anchoredPosition = new Vector2(pad, pad);
        input.sizeDelta = new Vector2(boxWidth - pad * 2f, inputHeight);
        UiKit.fill(input, inputFill, 10).raycastTarget = false;
        inputLabel = UiKit.label(input, "", textSize, Color.white, TextAlignmentOptions.MidlineLeft);
        UiKit.stretch(inputLabel.rectTransform, Vector2.zero, Vector2.one);
        inputLabel.rectTransform.offsetMin = new Vector2(pad, 0f);
        inputLabel.rectTransform.offsetMax = new Vector2(-pad, 0f);
        inputLabel.overflowMode = TextOverflowModes.Masking;
        return true;
    }

    private void Update() {
        if (failed) return;
        try {
            tick();
        }
        catch (Exception error) {
            failed = true;
            close();
            if (root != null) root.SetActive(false);
            Plugin.log.LogError(error);
        }
    }

    private void tick() {
        Lobby lobby;
        var usable = available(out lobby);
        var id = usable ? lobby.Id.Value : 0;
        if (id != lobbyId) {
            lobbyId = id;
            publishedTyping = null;
            foreach (var line in lines) {
                Destroy(line.rect.gameObject);
            }
            lines.Clear();
        }
        if (usable) {
            var state = busy() ? "1" : "";
            if (state != publishedTyping) {
                publishedTyping = state;
                lobby.SetMemberData(typingKey, state);
            }
        }
        if (!usable && root == null) return;
        if (!ready()) return;
        layout();
        updateDots(usable, lobby);
    }

    private void layout() {
        var y = pad;
        if (input.gameObject.activeSelf != typingNow) input.gameObject.SetActive(typingNow);
        if (typingNow) {
            var caret = Mathf.Repeat(Time.unscaledTime, caretRate * 2f) < caretRate ? "|" : " ";
            inputLabel.color = draft.Length == 0 ? hintColor : Color.white;
            inputLabel.text = draft.Length == 0 ? caret + " Type a message" : draft + caret;
            inputLabel.horizontalAlignment = inputLabel.preferredWidth > input.rect.width - pad * 2f ? HorizontalAlignmentOptions.Right : HorizontalAlignmentOptions.Left;
            y += inputHeight + lineGap;
        }
        for (var i = lines.Count - 1; i >= 0; i--) {
            var line = lines[i];
            var height = Mathf.Max(iconSize, line.label.preferredHeight);
            line.label.rectTransform.sizeDelta = new Vector2(line.label.rectTransform.sizeDelta.x, height);
            line.rect.sizeDelta = new Vector2(boxWidth - pad * 2f, height);
            line.rect.anchoredPosition = new Vector2(pad, y);
            y += height + lineGap;
        }
        box.sizeDelta = new Vector2(boxWidth, y - lineGap + pad);
        var alpha = 1f;
        if (!typingNow) {
            var idle = Time.unscaledTime - lastActive;
            alpha = lines.Count == 0 ? 0f : 1f - Mathf.Clamp01((idle - fadeDelay) / fadeTime);
        }
        group.alpha = alpha;
        if (box.gameObject.activeSelf != (alpha > 0f)) box.gameObject.SetActive(alpha > 0f);
    }

    private bool busy() {
        return typingNow || (SettingsMenu.open || PauseMenu.open) && SceneManager.GetActiveScene().name != lobbyScene;
    }

    private bool isTyping(Lobby lobby, ulong id) {
        if (id == SteamClient.SteamId.Value) return busy();
        return lobby.GetMemberData(new Friend(id), typingKey) == "1";
    }

    private void updateDots(bool usable, Lobby lobby) {
        dotted.Clear();
        if (usable) {
            if (SceneManager.GetActiveScene().name == lobbyScene) lobbyDots(lobby);
            else gameDots(lobby);
        }
        foreach (var pair in dots) {
            var shown = dotted.Contains(pair.Key);
            if (pair.Value.gameObject.activeSelf != shown) pair.Value.gameObject.SetActive(shown);
        }
    }

    private void lobbyDots(Lobby lobby) {
        var handler = FindObjectOfType<CharacterSelectHandler_online>();
        if (handler == null) return;
        var box = handler.characterSelectBox;
        if (box != null && box.menuState != CharSelectMenu.join) {
            RectTransform area = null;
            foreach (var item in box.selectables) {
                var select = item as SelectColor;
                if (select != null && select.character != null) area = select.character.rectTransform;
            }
            if (area != null) dotAbove(lobby, SteamClient.SteamId.Value, area);
        }
        foreach (var online in handler.networkPlayerBoxes) {
            if (online == null || !online.isActiveAndEnabled || online.connectedPlayer == null) continue;
            dotAbove(lobby, online.connectedPlayer.id.Value, (RectTransform)online.transform);
        }
    }

    private void dotAbove(Lobby lobby, ulong id, RectTransform area) {
        if (!isTyping(lobby, id)) return;
        var canvas = area.GetComponentInParent<Canvas>();
        if (canvas == null) return;
        var corners = new Vector3[4];
        area.GetWorldCorners(corners);
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var screen = RectTransformUtility.WorldToScreenPoint(camera, (corners[1] + corners[2]) * 0.5f);
        place(id, screen);
    }

    private void gameDots(Lobby lobby) {
        var stats = WinnerTriangleCanvas.instance;
        if (stats != null && stats.charStatsList != null && stats.charStatsList.isActiveAndEnabled) return;
        var camera = Camera.main;
        var players = PlayerHandler.Get();
        if (camera == null || players == null) return;
        foreach (var player in players.PlayerList()) {
            if (player == null || !isTyping(lobby, player.steamId.Value)) continue;
            var sprite = TimerBars.slime(player.Id);
            if (sprite == null || !sprite.isVisible) continue;
            var bounds = sprite.bounds;
            var top = bounds.max.y;
            var slime = ValueLabels.slime(player.Id);
            if (slime != null && slime.AbilityReadyIndicators != null) {
                foreach (var indicator in slime.AbilityReadyIndicators) {
                    var renderer = indicator == null ? null : indicator.GetComponent<SpriteRenderer>();
                    if (renderer != null && renderer.isVisible) top = Mathf.Max(top, renderer.bounds.max.y);
                }
            }
            place(player.steamId.Value, camera.WorldToScreenPoint(new Vector3(bounds.center.x, top, 0f)));
        }
    }

    private void place(ulong id, Vector2 screen) {
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRect, screen, null, out local)) return;
        TextMeshProUGUI label;
        if (!dots.TryGetValue(id, out label) || label == null) {
            label = UiKit.label(dotLayer, "...", dotsSize, Color.white, TextAlignmentOptions.Bottom);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            label.rectTransform.pivot = new Vector2(0.5f, 0f);
            label.rectTransform.sizeDelta = new Vector2(dotsSize * 2f, dotsSize);
            label.outlineWidth = 0.25f;
            label.outlineColor = new Color32(0, 0, 0, 255);
            dots[id] = label;
        }
        label.rectTransform.anchoredPosition = local + new Vector2(0f, dotsGap);
        dotted.Add(id);
    }
}

public static class ChatInputBlock {
    private static readonly AccessTools.FieldRef<InputUpdater, Player> linked = AccessTools.FieldRefAccess<InputUpdater, Player>("linkedPlayer");

    [HarmonyPatch(typeof(InputUpdater), "Update")]
    public static class Gameplay {
        [HarmonyPrefix]
        private static bool prefix(InputUpdater __instance) {
            if (!Chat.blocking && !SettingsMenu.onlineHeld && !PauseMenu.onlineHeld) return true;
            var player = linked(__instance);
            if (player != null && !player.ignoreAllInputs) player.ForceSetInputProfile(false, false, false, false, false, false, Player.InputProfile.JoyStickAngleByteFromVector(Vec2.zero), false, false, false, false);
            return false;
        }
    }

    [HarmonyPatch]
    public static class Menus {
        private static IEnumerable<System.Reflection.MethodBase> TargetMethods() {
            yield return AccessTools.Method(typeof(ExitGameMenu), "Update");
            yield return AccessTools.Method(typeof(ReadyButton), "Update");
            yield return AccessTools.Method(typeof(SelectColor), "Update");
            yield return AccessTools.Method(typeof(TeamSelector), "Update");
            yield return AccessTools.Method(typeof(AbilitySelectController), "Update");
            yield return AccessTools.Method(typeof(MidGameAbilitySelect), "Update");
            yield return AccessTools.Method(typeof(CharacterSelectBox), "Update");
        }

        [HarmonyPrefix]
        private static bool prefix() {
            return !Chat.blocking;
        }
    }
}
