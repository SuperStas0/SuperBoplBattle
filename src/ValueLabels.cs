using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class ValueLabel : MonoBehaviour {
    private const float seconds = 2f;
    private const float baseOffset = 0.075f;
    private const float stackOffset = 0.04f;
    private const float barGap = 6f;

    public Transform target;
    public RectTransform rootRect;
    public RectTransform rect;
    public CanvasGroup group;
    public int player;
    public int stack;
    private float age;

    private void LateUpdate() {
        age += Time.deltaTime;
        if (age >= seconds || target == null || rootRect == null) {
            Destroy(gameObject);
            return;
        }
        group.alpha = 1f - age / seconds;
        var camera = Camera.main;
        if (camera == null) return;
        Vector2 screen = camera.WorldToScreenPoint(target.position);
        screen.y -= Screen.height * (baseOffset + stack * stackOffset);
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRect, screen, null, out local)) return;
        float bottom;
        if (TimerBars.bottom(player, out bottom)) local.y = Mathf.Min(local.y, bottom - barGap - rect.sizeDelta.y * 0.5f - stack * stackOffset * rootRect.rect.height);
        rect.anchoredPosition = local;
    }
}

public static class ValueLabels {
    private static readonly AccessTools.FieldRef<GameSessionHandler, SlimeController[]> slimes = AccessTools.FieldRefAccess<GameSessionHandler, SlimeController[]>("slimeControllers");
    private static readonly List<ValueLabel> active = new List<ValueLabel>();
    private static GameObject root;

    public static SlimeController slime(int playerId) {
        var handler = Round.current;
        if (handler == null) return null;
        var list = slimes(handler);
        if (list == null) return null;
        foreach (var item in list) {
            if (item != null && item.playerNumber == playerId) return item;
        }
        return null;
    }

    private static Transform find(int playerId) {
        var item = slime(playerId);
        return item == null ? null : item.transform;
    }

    private static bool ready() {
        if (Settings.Get() == null || LocalizedText.localizationTable == null) return false;
        if (UiKit.font == null) UiKit.font = LocalizedText.localizationTable.GetFont(Settings.Get().Language, false);
        if (root != null) return true;
        root = new GameObject("SuperBoplBattleValueLabels", typeof(Canvas), typeof(CanvasScaler));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 450;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return true;
    }

    public static void show(int playerId, params double[] values) {
        show(playerId, null, values);
    }

    public static void show(int playerId, bool[] better, params double[] values) {
        if (!Rando.display.Value || values.Length == 0 || !ready()) return;
        var target = find(playerId);
        if (target == null) return;
        active.RemoveAll(item => item == null);
        var stack = 0;
        foreach (var item in active) {
            if (item.player == playerId) stack++;
        }
        var text = "";
        for (var i = 0; i < values.Length; i++) {
            if (text.Length > 0) text += " ";
            var higher = better == null || i >= better.Length || better[i];
            text += "<color=#" + RollColors.hex(values[i], AbilityProperties.low, AbilityProperties.high, higher) + ">" + values[i].ToString("0.00") + "x</color>";
        }
        var holder = new GameObject("Label", typeof(RectTransform), typeof(CanvasGroup), typeof(ValueLabel));
        holder.transform.SetParent(root.transform, false);
        var rect = holder.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(400f, 50f);
        var group = holder.GetComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
        var label = UiKit.label(rect, text, 38f, Color.white, TextAlignmentOptions.Center);
        label.richText = true;
        label.outlineWidth = 0.25f;
        label.outlineColor = new Color32(0, 0, 0, 255);
        UiKit.stretch(label.rectTransform, Vector2.zero, Vector2.one);
        var component = holder.GetComponent<ValueLabel>();
        component.target = target;
        component.rootRect = root.GetComponent<RectTransform>();
        component.rect = rect;
        component.group = group;
        component.player = playerId;
        component.stack = stack;
        active.Add(component);
    }
}
