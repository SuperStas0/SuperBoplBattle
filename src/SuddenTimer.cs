using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(GameSessionHandler), nameof(GameSessionHandler.UpdateSim))]
public static class SuddenTimer {
    private const float warning = 10f;
    private const float holdSeconds = 2.5f;
    private const float fadeSeconds = 1.5f;
    private const float margin = 20f;
    private const float avatarGap = 10f;
    private static readonly Color calm = new Color(1f, 0.86f, 0.25f, 1f);
    private static readonly Color urgent = new Color(1f, 0.3f, 0.25f, 1f);

    private static GameObject root;
    private static CanvasGroup group;
    private static TextMeshProUGUI text;
    private static RectTransform bar;
    private static Image barImage;
    private static float total;
    private static float startTime;
    private static bool countUp;
    private static int shownSeconds;
    private static bool fading;
    private static RectTransform box;
    private static RectTransform rail;
    private static Canvas canvas;
    private static SteamFrame frame;
    private static readonly Vector3[] corners = new Vector3[4];

    [HarmonyPostfix]
    private static void postfix(GameSessionHandler __instance, bool ___gameInProgress) {
        var limit = (float)__instance.TimeBeforeSuddenDeath;
        if (!Features.suddenTimer.Value || !___gameInProgress || limit > 3600f) {
            if (root != null) Object.Destroy(root);
            root = null;
            return;
        }
        var passed = (float)Updater.SimTimeSinceLevelLoaded;
        var remaining = limit - passed;
        if (root == null && (remaining <= -holdSeconds - fadeSeconds || !build(remaining, passed))) return;
        place();
        if (remaining > 0f) {
            if (countUp) showUp(passed - startTime);
            else show(remaining);
        }
        else fade(-remaining);
    }

    private static bool build(float remaining, float passed) {
        if (Settings.Get() == null || LocalizedText.localizationTable == null) return false;
        UiKit.font = LocalizedText.localizationTable.GetFont(Settings.Get().Language, false);
        total = Mathf.Max(remaining, 1f);
        startTime = passed;
        shownSeconds = -1;
        fading = false;
        countUp = !Round.exposeTime;
        root = new GameObject("SuperBoplBattleTimer", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        canvas = root.GetComponent<Canvas>();
        frame = Object.FindObjectOfType<SteamFrame>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        group = root.GetComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;

        box = UiKit.rect("Box", root.transform);
        box.anchorMin = box.anchorMax = box.pivot = new Vector2(0f, 1f);
        box.anchoredPosition = new Vector2(margin, -margin);
        box.sizeDelta = new Vector2(420f, 84f);
        UiKit.fill(box, new Color(0.03f, 0.1f, 0.2f, 0.55f), 28);

        text = UiKit.label(box, "", 40f, Color.white, TextAlignmentOptions.Center);
        text.rectTransform.anchorMin = new Vector2(0f, 1f);
        text.rectTransform.anchorMax = new Vector2(1f, 1f);
        text.rectTransform.pivot = new Vector2(0.5f, 1f);
        text.rectTransform.anchoredPosition = new Vector2(0f, -6f);
        text.rectTransform.sizeDelta = new Vector2(-24f, 48f);
        UiKit.fit(text, 18f, 40f);

        rail = UiKit.rect("Rail", box);
        rail.anchorMin = new Vector2(0f, 0f);
        rail.anchorMax = new Vector2(1f, 0f);
        rail.offsetMin = new Vector2(24f, 14f);
        rail.offsetMax = new Vector2(-24f, 28f);
        UiKit.fill(rail, new Color(0f, 0f, 0f, 0.4f), 7);
        bar = UiKit.rect("Fill", rail);
        barImage = UiKit.fill(bar, calm, 7);
        bar.anchorMin = Vector2.zero;
        bar.anchorMax = Vector2.one;
        bar.offsetMin = Vector2.zero;
        bar.offsetMax = Vector2.zero;
        if (countUp) {
            rail.gameObject.SetActive(false);
            box.sizeDelta = new Vector2(420f, 64f);
        }
        return true;
    }

    private static void place() {
        var top = margin;
        var square = frame == null ? null : frame.SelfSquare;
        if (square != null && square.isActiveAndEnabled && square.image != null && square.image.enabled && canvas.scaleFactor > 0f) {
            ((RectTransform)square.transform).GetWorldCorners(corners);
            top = Mathf.Max(top, (Screen.height - corners[0].y) / canvas.scaleFactor + avatarGap);
        }
        box.anchoredPosition = new Vector2(margin, -top);
    }

    private static string format(int seconds) {
        return seconds >= 60 ? seconds / 60 + ":" + (seconds % 60).ToString("00") : seconds.ToString();
    }

    private static void showUp(float elapsed) {
        group.alpha = 1f;
        var seconds = Mathf.FloorToInt(Mathf.Max(elapsed, 0f));
        if (seconds == shownSeconds) return;
        shownSeconds = seconds;
        text.text = format(seconds);
        text.color = Color.white;
        text.rectTransform.localScale = Vector3.one;
    }

    private static void show(float remaining) {
        group.alpha = 1f;
        var seconds = Mathf.CeilToInt(remaining);
        if (seconds != shownSeconds) {
            shownSeconds = seconds;
            text.text = format(seconds);
        }
        var low = remaining <= warning;
        text.color = low ? urgent : Color.white;
        barImage.color = low ? urgent : calm;
        bar.anchorMax = new Vector2(Mathf.Clamp01(remaining / total), 1f);
        var pulse = low ? 1f + 0.08f * Mathf.Abs(Mathf.Sin(remaining * Mathf.PI)) : 1f;
        text.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
    }

    private static void fade(float elapsed) {
        if (!fading) {
            fading = true;
            text.text = "SUDDEN DEATH";
            text.color = urgent;
            text.rectTransform.localScale = Vector3.one;
            barImage.color = urgent;
            bar.anchorMax = new Vector2(0f, 1f);
        }
        var alpha = Mathf.Clamp01(1f - (elapsed - holdSeconds) / fadeSeconds);
        group.alpha = alpha;
        if (alpha <= 0f) group.gameObject.SetActive(false);
    }
}
