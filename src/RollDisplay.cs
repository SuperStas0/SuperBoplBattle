using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(GameSessionHandler), nameof(GameSessionHandler.UpdateSim))]
public static class RollDisplay {
    private const float holdSeconds = 5f;
    private const float fadeSeconds = 1f;

    private static GameObject root;
    private static CanvasGroup group;
    private static GameSessionHandler shownFor;
    private static float startTime;

    [HarmonyPostfix]
    private static void postfix(GameSessionHandler __instance, bool ___gameInProgress) {
        if (!Rando.display.Value || !___gameInProgress || !Round.cooldownRolled || Round.current != __instance) {
            if (root != null) Object.Destroy(root);
            root = null;
            return;
        }
        if (root == null) {
            if (shownFor == __instance || !build()) return;
            shownFor = __instance;
            startTime = Time.unscaledTime;
        }
        var age = Time.unscaledTime - startTime;
        if (age >= holdSeconds + fadeSeconds) {
            Object.Destroy(root);
            root = null;
            return;
        }
        group.alpha = Mathf.Clamp01(1f - (age - holdSeconds) / fadeSeconds);
    }

    private static bool build() {
        if (Settings.Get() == null || LocalizedText.localizationTable == null) return false;
        UiKit.font = LocalizedText.localizationTable.GetFont(Settings.Get().Language, false);
        var lines = new List<string>();
        if (Rando.cooldownUnique.Value) {
            var count = Mathf.Clamp(Settings.Get().NumberOfAbilities, 1, 3);
            for (var i = 0; i < count; i++) {
                lines.Add("Slot " + (i + 1) + ": " + Round.cooldownMultiplier(i).ToString("0.00") + "x");
            }
        }
        else lines.Add(Round.cooldownMultiplier(0).ToString("0.00") + "x");
        root = new GameObject("SuperBoplBattleRolls", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        group = root.GetComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;

        var box = UiKit.rect("Box", root.transform);
        box.anchorMin = box.anchorMax = box.pivot = Vector2.zero;
        box.anchoredPosition = new Vector2(24f, 24f);
        box.sizeDelta = new Vector2(380f, 58f + 40f * lines.Count);
        UiKit.fill(box, new Color(0.03f, 0.1f, 0.2f, 0.55f), 24);
        var title = UiKit.label(box, "Ability cooldown multiplier", 26f, UiKit.yellow, TextAlignmentOptions.MidlineLeft);
        title.rectTransform.anchorMin = new Vector2(0f, 1f);
        title.rectTransform.anchorMax = new Vector2(1f, 1f);
        title.rectTransform.pivot = new Vector2(0.5f, 1f);
        title.rectTransform.anchoredPosition = new Vector2(0f, -10f);
        title.rectTransform.sizeDelta = new Vector2(-32f, 36f);
        UiKit.fit(title, 14f, 26f);
        for (var i = 0; i < lines.Count; i++) {
            var line = UiKit.label(box, lines[i], 30f, Color.white, TextAlignmentOptions.MidlineLeft);
            line.rectTransform.anchorMin = new Vector2(0f, 1f);
            line.rectTransform.anchorMax = new Vector2(1f, 1f);
            line.rectTransform.pivot = new Vector2(0.5f, 1f);
            line.rectTransform.anchoredPosition = new Vector2(0f, -50f - 40f * i);
            line.rectTransform.sizeDelta = new Vector2(-32f, 36f);
        }
        return true;
    }
}
