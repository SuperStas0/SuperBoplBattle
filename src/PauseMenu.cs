using System.Collections.Generic;
using BoplFixedMath;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SuperBoplBattle;

public enum PauseMode {
    match,
    score
}

public class PauseMenu : MonoBehaviour {
    private const float holdLimit = 3f;
    private static readonly Color lime = new Color(0.6f, 1f, 0.1f, 1f);
    private static readonly Color neutral = new Color(0.82f, 0.88f, 0.94f, 1f);

    private static PauseMenu instance;
    private static int closedFrame = -1;

    private GameObject root;
    private readonly List<Image> borders = new List<Image>();
    private readonly Dictionary<Player, bool> ignored = new Dictionary<Player, bool>();
    private List<Player> players = new List<Player>();
    private bool[] confirmed = new bool[0];
    private PauseMode mode;
    private int openedFrame;
    private bool holding;
    private float holdClock;

    public static bool open {
        get {
            return instance != null && instance.root != null;
        }
    }

    public static bool closedNow {
        get {
            return closedFrame == Time.frameCount;
        }
    }

    public static bool onlineOn {
        get {
            return Features.overwritePause.Value && GameLobby.isOnlineGame && !GameLobby.isPlayingAReplay;
        }
    }

    public static bool onlineHeld {
        get {
            return (open || closedNow) && GameLobby.isOnlineGame && !GameLobby.isPlayingAReplay;
        }
    }

    public static bool show(PauseMode mode) {
        if (instance == null) return false;
        if (open || closedNow) return true;
        return instance.begin(mode);
    }

    private void Awake() {
        instance = this;
        SceneManager.sceneLoaded += (scene, loadMode) => clear();
    }

    private bool begin(PauseMode value) {
        if (Settings.Get() == null || LocalizedText.localizationTable == null) return false;
        mode = value;
        var held = new List<Player>(PlayerHandler.Get().PlayerList());
        if (GameLobby.isOnlineGame) held.RemoveAll(player => !player.IsLocalPlayer);
        players = held.FindAll(player => player.UsesKeyboardAndMouse || player.inputDevice is Gamepad);
        if (players.Count == 0) return false;
        confirmed = new bool[players.Count];
        try {
            build();
        }
        catch (System.Exception error) {
            Plugin.log.LogError(error);
            if (root != null) Destroy(root);
            root = null;
            return false;
        }
        openedFrame = Time.frameCount;
        ScoreInput.disarm();
        if (mode == PauseMode.match) {
            if (!holding) {
                ignored.Clear();
                foreach (var player in held) {
                    ignored[player] = player.ignoreAllInputs;
                    player.ignoreAllInputs = true;
                }
                holding = true;
            }
            holdClock = 0f;
            if (!GameLobby.isOnlineGame) {
                Time.timeScale = 0f;
                InputUpdater.PauseAllRumble();
            }
        }
        AudioManager.Get().Play("return");
        return true;
    }

    private void build() {
        UiKit.font = LocalizedText.localizationTable.GetFont(Settings.Get().Language, false);
        root = new GameObject("SuperBoplBattlePause", typeof(Canvas), typeof(CanvasScaler));
        root.transform.SetParent(transform, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1100;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var shade = UiKit.rect("Shade", root.transform);
        UiKit.stretch(shade, Vector2.zero, Vector2.one);
        shade.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.5f);

        Image panelFill;
        var panel = UiKit.frame(root.transform, "Panel", UiKit.panelFill, 8f, out panelFill, 40, 32);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
        panel.anchoredPosition = Vector2.zero;
        panel.sizeDelta = new Vector2(Mathf.Max(1060f, players.Count * 190f + 200f), 470f);
        var inner = panelFill.rectTransform;

        var title = UiKit.label(inner, "Leave match?", 54f, Color.white, TextAlignmentOptions.Center);
        title.rectTransform.anchorMin = title.rectTransform.anchorMax = title.rectTransform.pivot = new Vector2(0.5f, 1f);
        title.rectTransform.anchoredPosition = new Vector2(0f, -34f);
        title.rectTransform.sizeDelta = new Vector2(800f, 76f);

        var sprite = characterSprite();
        var teams = Resources.FindObjectsOfTypeAll<TeamColors>();
        borders.Clear();
        for (var i = 0; i < players.Count; i++) {
            Image cardFill;
            var card = UiKit.frame(inner, "Card", UiKit.dark, 7f, out cardFill, 30, 24);
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = new Vector2((i - (players.Count - 1) / 2f) * 190f, 6f);
            card.sizeDelta = new Vector2(160f, 160f);
            var border = card.GetComponent<Image>();
            border.color = neutral;
            border.raycastTarget = false;
            borders.Add(border);
            var holder = UiKit.rect("Player", cardFill.rectTransform);
            UiKit.stretch(holder, Vector2.zero, Vector2.one);
            holder.offsetMin = new Vector2(20f, 20f);
            holder.offsetMax = new Vector2(-20f, -20f);
            if (sprite != null) {
                var picture = holder.gameObject.AddComponent<Image>();
                picture.sprite = sprite;
                picture.preserveAspect = true;
                picture.raycastTarget = false;
                if (players[i].Color != null) picture.material = players[i].Color;
            }
            else {
                var team = players[i].Team;
                var color = teams.Length > 0 && team >= 0 && team < teams[0].Length ? teams[0].teamColors[team].fill : Color.white;
                UiKit.fill(holder, color, 60);
            }
        }

        var hints = new string[] { "{A} / Space  confirm leave", "{B} / Esc  cancel confirmation", "Start / Esc  unpause" };
        for (var i = 0; i < hints.Length; i++) {
            var hint = UiKit.rect("Hint area", inner);
            hint.anchorMin = new Vector2(i / 3f, 0f);
            hint.anchorMax = new Vector2((i + 1) / 3f, 0f);
            hint.pivot = new Vector2(0.5f, 0f);
            hint.anchoredPosition = new Vector2(0f, 26f);
            hint.sizeDelta = new Vector2(-24f, 36f);
            Badges.line(hint, hints[i], 22f, UiKit.dark, 0.5f);
        }
        refresh();
    }

    private static Sprite characterSprite() {
        var ui = FindObjectOfType<HandleAbilitySelectUI>(true);
        if (ui == null) return null;
        var list = Traverse.Create(ui).Field("WinnerCharacters").GetValue<Sprite[]>();
        return list != null && list.Length > 0 ? list[0] : null;
    }

    private void refresh() {
        for (var i = 0; i < borders.Count; i++) {
            borders[i].color = confirmed[i] ? lime : neutral;
        }
    }

    private void Update() {
        if (holding && !open) {
            holdClock += Time.unscaledDeltaTime;
            if (!buttonsHeld() || holdClock > holdLimit) releaseInputs();
        }
        if (!open || Time.frameCount == openedFrame) return;
        if (mode == PauseMode.match && GameLobby.isOnlineGame && GameSessionHandler.GameIsPaused) {
            hide();
            return;
        }
        clickProfile();
        for (var i = 0; i < players.Count; i++) {
            bool confirm;
            bool cancel;
            bool start;
            read(players[i], out confirm, out cancel, out start);
            if (start) {
                unpause();
                return;
            }
            if (confirm && !confirmed[i]) {
                confirmed[i] = true;
                AudioManager.Get().Play("navigateMenu");
                refresh();
            }
            else if (cancel) {
                if (!confirmed[i]) {
                    unpause();
                    return;
                }
                confirmed[i] = false;
                AudioManager.Get().Play("navigateMenu");
                refresh();
            }
        }
        foreach (var value in confirmed) {
            if (!value) return;
        }
        leave();
    }

    private void clickProfile() {
        var mouse = Mouse.current;
        if (!GameLobby.isOnlineGame || mouse == null || !mouse.leftButton.wasPressedThisFrame && !mouse.rightButton.wasPressedThisFrame) return;
        var point = mouse.position.ReadValue();
        for (var i = 0; i < players.Count && i < borders.Count; i++) {
            if (!RectTransformUtility.RectangleContainsScreenPoint(borders[i].rectTransform, point, null)) continue;
            SteamProfiles.open(players[i].steamId.Value);
            return;
        }
    }

    private static void read(Player player, out bool confirm, out bool cancel, out bool start) {
        confirm = false;
        cancel = false;
        start = false;
        if (player.UsesKeyboardAndMouse) {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            confirm = keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame;
            cancel = keyboard.escapeKey.wasPressedThisFrame;
            return;
        }
        var pad = player.inputDevice as Gamepad;
        if (pad == null || !pad.IsUsable_()) return;
        confirm = pad.buttonSouth.wasPressedThisFrame;
        cancel = pad.buttonEast.wasPressedThisFrame;
        start = pad.startButton.wasPressedThisFrame;
    }

    private static bool pausePressed(Player player) {
        if (player.UsesKeyboardAndMouse) return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        var pad = player.inputDevice as Gamepad;
        return pad != null && pad.IsUsable_() && pad.startButton.wasPressedThisFrame;
    }

    public static bool scorePausePressed(Player player) {
        if (pausePressed(player)) return true;
        var pad = player.inputDevice as Gamepad;
        return !player.UsesKeyboardAndMouse && pad != null && pad.IsUsable_() && pad.buttonEast.wasPressedThisFrame;
    }

    private static bool buttonsHeld() {
        var keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.spaceKey.isPressed || keyboard.enterKey.isPressed || keyboard.escapeKey.isPressed)) return true;
        foreach (var pad in Gamepad.all) {
            if (pad.buttonSouth.isPressed || pad.buttonEast.isPressed || pad.startButton.isPressed || pad.selectButton.isPressed) return true;
        }
        return false;
    }

    private void hide() {
        if (root != null) Destroy(root);
        root = null;
        closedFrame = Time.frameCount;
        ScoreInput.disarm();
    }

    private void unpause() {
        hide();
        AudioManager.Get().Play("return");
        if (mode == PauseMode.match && !GameLobby.isOnlineGame) Time.timeScale = 1f;
    }

    private void leave() {
        hide();
        if (GameLobby.isOnlineGame) {
            GameSessionHandler.LeaveGame(false, true);
            return;
        }
        Time.timeScale = 1f;
        if (mode == PauseMode.match) {
            releaseInputs();
            var audio = AudioManager.Get();
            if (audio != null) audio.OnMatchEnded(true);
            GameTime.PlayerTimeScale = Fix.Zero;
            GameSessionHandler.GameIsPaused = true;
            GameSessionHandler.LoadAbilitySelectScene();
        }
        else GameSessionHandler.LeaveGame(false, true);
    }

    private void releaseInputs() {
        holding = false;
        foreach (var pair in ignored) {
            if (pair.Key != null) pair.Key.ignoreAllInputs = pair.Value;
        }
        ignored.Clear();
    }

    private void clear() {
        if (root != null) Destroy(root);
        root = null;
        Time.timeScale = 1f;
        releaseInputs();
    }

    [HarmonyPatch(typeof(ExitGameMenu), "Open")]
    public static class Open {
        [HarmonyPrefix]
        private static bool prefix() {
            if (SettingsMenu.blocking) return false;
            if (!ScoreInput.menuOn && !onlineOn) return true;
            return !show(PauseMode.match);
        }
    }

    [HarmonyPatch(typeof(CharacterStatsList), "TryReturnToAbilitySelect_online")]
    public static class Blocked {
        [HarmonyPrefix]
        private static bool prefix(bool __0) {
            if (__0 || !onlineOn) return true;
            var pressed = false;
            foreach (var player in PlayerHandler.Get().PlayerList()) {
                if (!player.IsLocalPlayer) continue;
                if (player.HasAbilitySelectOpenend) return true;
                if (ScoreInput.leaveDown(player)) pressed = true;
            }
            return !pressed;
        }
    }

    [HarmonyPatch(typeof(GameSessionHandler), "Update")]
    public static class AnyTime {
        [HarmonyPostfix]
        private static void postfix() {
            if (!ScoreInput.menuOn || open || closedNow || SettingsMenu.scoreScreen || SettingsMenu.blocking) return;
            foreach (var player in PlayerHandler.Get().PlayerList()) {
                if (pausePressed(player)) {
                    show(PauseMode.match);
                    return;
                }
            }
        }
    }
}
