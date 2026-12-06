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
        var enabled = Features.bans.Value;
        BanLayout layout;
        if (AbilityGridButtonsPatch.layouts.TryGetValue(__instance, out layout) && layout.bans != enabled) AbilityGridButtonsPatch.apply(__instance, ___grid, layout, enabled);
        var border = __instance.borderImage.color;
        var clicks = handlersOf(__instance, ___grid);
        for (var i = 1; i < ___grid.Length; i++) {
            var banned = enabled && BannedAbilities.contains(__instance.abilityIcons.sprites[i + 1].name);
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

public class BanLayout {
    public bool bans;
    public Vector2[] original;
    public Vector2[] shrunk;
    public float originalSize;
    public float shrunkSize;
    public GameObject row;
}

[HarmonyPatch(typeof(AbilityGrid), "Awake")]
public static class AbilityGridButtonsPatch {
    private const float buttonRow = 0.92f;

    public static readonly ConditionalWeakTable<AbilityGrid, BanLayout> layouts = new ConditionalWeakTable<AbilityGrid, BanLayout>();

    [HarmonyPostfix]
    private static void postfix(AbilityGrid __instance, AbilityGridEntry[] ___grid, float ___entrySize, int ___rows, RectTransform ___recTrans) {
        if (UiKit.font == null) UiKit.font = LocalizedText.localizationTable.GetFont(Settings.Get().Language, false);
        BannedAbilities.known = __instance.abilityIcons;
        var layout = new BanLayout();
        layout.bans = true;
        layout.originalSize = ___entrySize;
        layout.original = new Vector2[___grid.Length];
        layout.shrunk = new Vector2[___grid.Length];
        var half = ___rows - 0.5f;
        var size = half * ___entrySize / (half + buttonRow);
        layout.shrunkSize = size;
        var columns = __instance.columns;
        var width = ___recTrans.rect.width;
        var height = ___recTrans.rect.height;
        var centerX = 126f + (columns - 1) / 2f * ___entrySize - width / 2f;
        var shift = (___entrySize - size) * (columns - 1) / 2f;
        for (var i = 0; i < ___grid.Length; i++) {
            layout.original[i] = ___grid[i].rectTrans.anchoredPosition;
            layout.shrunk[i] = new Vector2(126f + i % columns * size - width / 2f + shift, -122f - i / columns * size + height / 2f);
        }
        var buttonSize = new Vector2(1.4f * size, 0.8f * size);
        var y = -122f - (___rows - 1) * size + height / 2f - size / 2f - 0.12f * size - buttonSize.y / 2f;
        var offset = buttonSize.x / 2f + 0.05f * size;
        var row = UiKit.rect("SuperBoplBattleBans", __instance.transform);
        row.anchorMin = row.anchorMax = row.pivot = new Vector2(0.5f, 0.5f);
        row.anchoredPosition = Vector2.zero;
        row.sizeDelta = Vector2.zero;
        layout.row = row.gameObject;
        addButton(row, "Unban all", UiKit.green, new Vector2(centerX - offset, y), buttonSize, () => BannedAbilities.setAllIn(__instance.abilityIcons, false));
        addButton(row, "Ban all", new Color(0.85f, 0.27f, 0.27f, 1f), new Vector2(centerX + offset, y), buttonSize, () => BannedAbilities.setAllIn(__instance.abilityIcons, true));
        layouts.Add(__instance, layout);
        apply(__instance, ___grid, layout, Features.bans.Value);
    }

    public static void apply(AbilityGrid grid, AbilityGridEntry[] entries, BanLayout layout, bool bans) {
        layout.bans = bans;
        var positions = bans ? layout.shrunk : layout.original;
        for (var i = 1; i < entries.Length; i++) {
            entries[i].rectTrans.anchoredPosition = positions[i];
        }
        Traverse.Create(grid).Field("entrySize").SetValue(bans ? layout.shrunkSize : layout.originalSize);
        layout.row.SetActive(bans);
    }

    private static void addButton(RectTransform parent, string label, Color color, Vector2 position, Vector2 size, UnityAction action) {
        var rect = UiKit.colorButton(parent, label, label, size.y * 0.42f, color, action);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
