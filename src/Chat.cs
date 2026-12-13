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
    private static readonly Vector2 iconOffset = new Vector2(2f, -3f);
    private const float lineGap = 6f;
    private const float inputHeight = 40f;
    private const float backspaceDelay = 0.4f;
    private const float backspaceRate = 0.04f;
    private const float caretRate = 0.5f;
    private const float dotsSize = 36f;
    private const float dotsGap = 4f;
    private const int dotsOrder = 460;
    private const ulong noticeSender = 0UL;
    private const float typingInterval = 0.1f;
    private const float lookInterval = 0.25f;
    private static readonly Color backFill = new Color(0f, 0f, 0f, 0.45f);
    private static readonly Color inputFill = new Color(0f, 0f, 0f, 0.35f);
    private static readonly Color darkBackdrop = new Color(1f, 1f, 1f, 0.35f);
    private const float darkLimit = 0.3f;
    private const float darkStroke = 0.3f;
    private static readonly Color darkStrokeColor = new Color(1f, 1f, 1f, 0.85f);
    private static readonly Color hintColor = new Color(1f, 1f, 1f, 0.5f);
    private static readonly Regex closeTag = new Regex("</noparse>", RegexOptions.IgnoreCase);
    private static readonly System.Reflection.FieldInfo onlineSelf = AccessTools.Field(typeof(CharacterSelectHandler_online), "selfRef");
    private static readonly Vector3[] corners = new Vector3[4];
    private static readonly System.Reflection.FieldInfo localSelf = AccessTools.Field(typeof(CharacterSelectHandler), "selfRef");
    private static readonly System.Reflection.FieldInfo sessionSelf = AccessTools.Field(typeof(GameSessionHandler), "selfRef");
    private static bool ownKnown;
    private static Color ownColor;
    private static Material ownMaterial;

    private class Line {
        public RectTransform rect;
        public TextMeshProUGUI label;
        public float height;
    }

    private static Chat instance;
    private static int closedFrame = -10;
    private static bool releaseWait;
    private static Sprite character;

    private readonly List<Line> lines = new List<Line>();
    private readonly StringBuilder draft = new StringBuilder();
    private readonly Dictionary<ulong, TextMeshProUGUI> dots = new Dictionary<ulong, TextMeshProUGUI>();
    private readonly HashSet<ulong> dotted = new HashSet<ulong>();
    private readonly Dictionary<ulong, bool> typingStates = new Dictionary<ulong, bool>();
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
    private float typingRead = -1f;
    private float lookClock = -1f;
    private int handledFrame = -1;
    private ulong lobbyId;
    private string publishedTyping;

    public static void notice(string text) {
        if (instance != null) instance.add(noticeSender, "SuperBoplBattle", text);
    }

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
        return PublicLobby.currentModded;
    }

    private static CharacterSelectHandler_online lobbyHandler() {
        var handler = (CharacterSelectHandler_online)onlineSelf.GetValue(null);
        return handler != null && handler.isActiveAndEnabled ? handler : null;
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

    public static string escape(string text) {
        return "<noparse>" + closeTag.Replace(text ?? "", "<\u200B/noparse>") + "</noparse>";
    }

    private void add(ulong sender, string name, string text) {
        if (!ready()) return;
        var line = new Line();
        line.rect = UiKit.rect("Line", box);
        line.rect.anchorMin = line.rect.anchorMax = line.rect.pivot = Vector2.zero;
        Material material = null;
        var notice = sender == noticeSender;
        var color = notice ? UiKit.yellow : lookOf(sender, out material);
        var dark = brightness(color) < darkLimit;
        if (dark) {
            var backdrop = UiKit.rect("Backdrop", line.rect);
            backdrop.anchorMin = backdrop.anchorMax = backdrop.pivot = new Vector2(0f, 1f);
            backdrop.sizeDelta = new Vector2(iconSize, iconSize);
            backdrop.anchoredPosition = iconOffset;
            UiKit.fill(backdrop, darkBackdrop, 12).raycastTarget = false;
        }
        var icon = UiKit.rect("Character", line.rect);
        icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0f, 1f);
        icon.sizeDelta = new Vector2(iconSize, iconSize);
        icon.anchoredPosition = iconOffset;
        var sprite = notice ? null : characterSprite();
        if (sprite != null) {
            var picture = icon.gameObject.AddComponent<Image>();
            picture.sprite = sprite;
            picture.preserveAspect = true;
            picture.raycastTarget = false;
            if (material != null) picture.material = material;
        }
        else if (!notice) UiKit.fill(icon, color, 20).raycastTarget = false;
        var shown = escape(string.IsNullOrEmpty(name) ? "Unknown" : name);
        var message = escape(text);
        TextMeshProUGUI stroke = null;
        if (dark) {
            stroke = UiKit.label(line.rect, "", textSize, Color.white, TextAlignmentOptions.TopLeft);
            stroke.richText = true;
            stroke.enableWordWrapping = true;
            stroke.text = shown + "<alpha=#00>  " + message;
            stroke.outlineWidth = darkStroke;
            stroke.outlineColor = darkStrokeColor;
        }
        line.label = UiKit.label(line.rect, "", textSize, Color.white, TextAlignmentOptions.TopLeft);
        line.label.richText = true;
        line.label.enableWordWrapping = true;
        line.label.text = "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + shown + "</color>  " + message;
        var width = boxWidth - pad * 3f - iconSize;
        line.height = Mathf.Max(iconSize, line.label.GetPreferredValues(line.label.text, width, 0f).y);
        foreach (var item in stroke != null ? new TextMeshProUGUI[] { stroke, line.label } : new TextMeshProUGUI[] { line.label }) {
            var textRect = item.rectTransform;
            textRect.anchorMin = textRect.anchorMax = textRect.pivot = new Vector2(0f, 1f);
            textRect.anchoredPosition = new Vector2(iconSize + pad, 0f);
            textRect.sizeDelta = new Vector2(width, line.height);
        }
        line.rect.sizeDelta = new Vector2(boxWidth - pad * 2f, line.height);
        lines.Add(line);
        while (lines.Count > maxLines) {
            Destroy(lines[0].rect.gameObject);
            lines.RemoveAt(0);
        }
        lastActive = Time.unscaledTime;
    }

    private static float brightness(Color color) {
        return color.r * 0.2126f + color.g * 0.7152f + color.b * 0.0722f;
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
        var own = id == SteamClient.SteamId.Value;
        Color color;
        if (sceneLook(id, own, out color, out material)) {
            if (own) {
                ownKnown = true;
                ownColor = color;
                ownMaterial = material;
            }
            return color;
        }
        material = own && ownKnown ? ownMaterial : null;
        return own && ownKnown ? ownColor : Color.white;
    }

    private static bool sceneLook(ulong id, bool own, out Color color, out Material material) {
        color = Color.white;
        material = null;
        if (SceneManager.GetActiveScene().name == lobbyScene) {
            var handler = lobbyHandler();
            if (handler == null || handler.playerColors == null) return false;
            if (own) {
                var choice = boxChoice(handler.characterSelectBox);
                if (choice == null) return false;
                color = lookOf(choice.Value, out material);
                return true;
            }
            var manager = SteamManager.instance;
            if (manager == null) return false;
            foreach (var player in manager.connectedPlayers) {
                if (player.id.Value != id) continue;
                foreach (var entry in handler.playerColors.playerColors) {
                    if (entry.colorIndex != player.lobby_color) continue;
                    color = lookOf(entry, out material);
                    return true;
                }
            }
            return false;
        }
        var players = PlayerHandler.Get();
        if (GameLobby.isOnlineGame && players != null) {
            foreach (var player in players.PlayerList()) {
                if (player.steamId.Value != id || player.Color == null) continue;
                material = player.Color;
                color = shadowOf(player.Color);
                return true;
            }
        }
        return own && localLook(out color, out material);
    }

    private static bool localLook(out Color color, out Material material) {
        color = Color.white;
        material = null;
        var select = (CharacterSelectHandler)localSelf.GetValue(null);
        if (select != null && select.isActiveAndEnabled && select.characterSelectBoxes != null) {
            PlayerColor? chosen = null;
            foreach (var box in select.characterSelectBoxes) {
                if (box == null || box.menuState == CharSelectMenu.join) continue;
                var choice = boxChoice(box);
                if (choice == null) continue;
                if (chosen == null || box.UseskeyboardMouse) chosen = choice;
                if (box.UseskeyboardMouse) break;
            }
            if (chosen == null) return false;
            color = lookOf(chosen.Value, out material);
            return true;
        }
        var players = PlayerHandler.Get();
        if ((GameSessionHandler)sessionSelf.GetValue(null) == null || players == null) return false;
        Player picked = null;
        foreach (var player in players.PlayerList()) {
            if (player.Color == null) continue;
            if (picked == null || player.UsesKeyboardAndMouse) picked = player;
            if (player.UsesKeyboardAndMouse) break;
        }
        if (picked == null) return false;
        material = picked.Color;
        color = shadowOf(picked.Color);
        return true;
    }

    private static PlayerColor? boxChoice(CharacterSelectBox box) {
        if (box == null || box.selectables == null) return null;
        foreach (var item in box.selectables) {
            var select = item as SelectColor;
            if (select != null && select.selectedIndex >= 0 && select.selectedIndex < select.playerColors.Length) return select.playerColors[select.selectedIndex];
        }
        return null;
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
        canvas.sortingOrder = 980;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        rootRect = root.GetComponent<RectTransform>();
        dotLayer = UiKit.rect("Typing", root.transform);
        UiKit.stretch(dotLayer, Vector2.zero, Vector2.one);
        var dotCanvas = dotLayer.gameObject.AddComponent<Canvas>();
        dotCanvas.overrideSorting = true;
        dotCanvas.sortingOrder = dotsOrder;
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
        if (SteamClient.IsValid && Time.unscaledTime - lookClock >= lookInterval) {
            lookClock = Time.unscaledTime;
            Material material;
            lookOf(SteamClient.SteamId.Value, out material);
        }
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
            var position = new Vector2(pad, y);
            if (line.rect.anchoredPosition != position) line.rect.anchoredPosition = position;
            y += line.height + lineGap;
        }
        var size = new Vector2(boxWidth, y - lineGap + pad);
        if (box.sizeDelta != size) box.sizeDelta = size;
        var alpha = 1f;
        if (!typingNow) {
            var idle = Time.unscaledTime - lastActive;
            alpha = lines.Count == 0 ? 0f : 1f - Mathf.Clamp01((idle - fadeDelay) / fadeTime);
        }
        if (group.alpha != alpha) group.alpha = alpha;
        if (box.gameObject.activeSelf != (alpha > 0f)) box.gameObject.SetActive(alpha > 0f);
    }

    private bool busy() {
        return typingNow || (SettingsMenu.open || PauseMenu.open) && SceneManager.GetActiveScene().name != lobbyScene;
    }

    private bool isTyping(Lobby lobby, ulong id) {
        if (id == SteamClient.SteamId.Value) return busy();
        bool state;
        if (typingStates.TryGetValue(id, out state)) return state;
        state = lobby.GetMemberData(new Friend(id), typingKey) == "1";
        typingStates[id] = state;
        return state;
    }

    private void updateDots(bool usable, Lobby lobby) {
        dotted.Clear();
        if (Time.unscaledTime - typingRead >= typingInterval) {
            typingRead = Time.unscaledTime;
            typingStates.Clear();
        }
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
        var handler = lobbyHandler();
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
