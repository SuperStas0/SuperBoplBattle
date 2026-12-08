using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(AbilityGridEntry))]
public static class AbilityGridEntryPatch {
    [HarmonyPrefix]
    [HarmonyPatch(nameof(AbilityGridEntry.Click))]
    private static bool clickPrefix(AbilityGridEntry __instance) {
        __instance.Select();
        return false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(AbilityGridEntry.Init))]
    private static void initPostfix(AbilityGridEntry __instance, AbilityGrid grid, int index) {
        var handler = __instance.gameObject.AddComponent<ClickHandler>();
        handler.grid = grid;
        handler.index = index;
        var border = Traverse.Create(__instance).Field<Image>("borderRenderer").Value;
        var lockIcon = Traverse.Create(__instance).Field<Image>("lockRenderer").Value;
        var images = new List<Image>();
        foreach (var image in __instance.GetComponentsInChildren<Image>(true)) {
            if (image != border && image != lockIcon) images.Add(image);
        }
        handler.fadeImages = images.ToArray();
        handler.fadeDefaults = images.ConvertAll(image => image.color).ToArray();
    }
}

[HarmonyPatch(typeof(AbilityGrid), "Update")]
public static class AbilityGridUpdatePatch {
    private static readonly ConditionalWeakTable<AbilityGrid, ClickHandler[]> handlers = new ConditionalWeakTable<AbilityGrid, ClickHandler[]>();

    [HarmonyPostfix]
    private static void postfix(AbilityGrid __instance, AbilityGridEntry[] ___grid) {
        var border = __instance.borderImage.color;
        var clicks = handlersOf(__instance, ___grid);
        for (var i = 1; i < ___grid.Length; i++) {
            var banned = BannedAbilities.contains(__instance.abilityIcons.sprites[i + 1].name);
            ___grid[i].SetColor(banned ? Color.red : border);
            if (clicks[i] != null) clicks[i].setFaded(banned);
        }
    }

    private static ClickHandler[] handlersOf(AbilityGrid grid, AbilityGridEntry[] entries) {
        ClickHandler[] cached;
        if (handlers.TryGetValue(grid, out cached) && cached.Length == entries.Length) return cached;
        var found = new ClickHandler[entries.Length];
        var complete = true;
        for (var i = 1; i < entries.Length; i++) {
            found[i] = entries[i].GetComponent<ClickHandler>();
            if (found[i] == null) complete = false;
        }
        if (!complete) return found;
        handlers.Remove(grid);
        handlers.Add(grid, found);
        return found;
    }
}

[HarmonyPatch(typeof(AbilityGrid), "Awake")]
public static class AbilityGridButtonsPatch {
    private const float buttonRow = 0.92f;

    [HarmonyPostfix]
    private static void postfix(AbilityGrid __instance, AbilityGridEntry[] ___grid, float ___entrySize, int ___rows, RectTransform ___recTrans) {
        if (UiKit.font == null) UiKit.font = LocalizedText.localizationTable.GetFont(Settings.Get().Language, false);
        BannedAbilities.known = __instance.abilityIcons;
        var half = ___rows - 0.5f;
        var size = half * ___entrySize / (half + buttonRow);
        var columns = __instance.columns;
        var width = ___recTrans.rect.width;
        var height = ___recTrans.rect.height;
        var centerX = 126f + (columns - 1) / 2f * ___entrySize - width / 2f;
        var shift = (___entrySize - size) * (columns - 1) / 2f;
        for (var i = 1; i < ___grid.Length; i++) {
            ___grid[i].rectTrans.anchoredPosition = new Vector2(126f + i % columns * size - width / 2f + shift, -122f - i / columns * size + height / 2f);
        }
        Traverse.Create(__instance).Field("entrySize").SetValue(size);
        var buttonSize = new Vector2(1.4f * size, 0.8f * size);
        var y = -122f - (___rows - 1) * size + height / 2f - size / 2f - 0.12f * size - buttonSize.y / 2f;
        var offset = buttonSize.x / 2f + 0.05f * size;
        var row = UiKit.rect("SuperBoplBattleBans", __instance.transform);
        row.anchorMin = row.anchorMax = row.pivot = new Vector2(0.5f, 0.5f);
        row.anchoredPosition = Vector2.zero;
        row.sizeDelta = Vector2.zero;
        addButton(row, "Unban all", UiKit.green, new Vector2(centerX - offset, y), buttonSize, () => BannedAbilities.setAllIn(__instance.abilityIcons, false));
        addButton(row, "Ban all", new Color(0.85f, 0.27f, 0.27f, 1f), new Vector2(centerX + offset, y), buttonSize, () => BannedAbilities.setAllIn(__instance.abilityIcons, true));
    }

    private static void addButton(RectTransform parent, string label, Color color, Vector2 position, Vector2 size, UnityAction action) {
        var rect = UiKit.colorButton(parent, label, label, size.y * 0.42f, color, action);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
