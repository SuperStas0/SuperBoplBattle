using System.Collections.Generic;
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
    [HarmonyPostfix]
    private static void postfix(AbilityGrid __instance, AbilityGridEntry[] ___grid) {
        var border = __instance.borderImage.color;
        for (var i = 1; i < ___grid.Length; i++) {
            var banned = BannedAbilities.contains(__instance.abilityIcons.sprites[i + 1].name);
            ___grid[i].SetColor(banned ? Color.red : border);
            ___grid[i].GetComponent<ClickHandler>().setFaded(banned);
        }
    }
}

[HarmonyPatch(typeof(AbilityGrid), "Awake")]
public static class AbilityGridButtonsPatch {
    private const float buttonRow = 0.92f;

    [HarmonyPostfix]
    private static void postfix(AbilityGrid __instance, AbilityGridEntry[] ___grid, float ___entrySize, int ___rows, RectTransform ___recTrans) {
        var half = ___rows - 0.5f;
        var size = half * ___entrySize / (half + buttonRow);
        var columns = __instance.columns;
        var width = ___recTrans.rect.width;
        var height = ___recTrans.rect.height;
        var centerX = 126f + (columns - 1) / 2f * ___entrySize - width / 2f;
        var shift = (___entrySize - size) * (columns - 1) / 2f;
        for (var i = 0; i < ___grid.Length; i++) {
            ___grid[i].rectTrans.anchoredPosition = new Vector2(126f + i % columns * size - width / 2f + shift, -122f - i / columns * size + height / 2f);
        }
        Traverse.Create(__instance).Field("entrySize").SetValue(size);
        var buttonSize = new Vector2(1.4f * size, 0.8f * size);
        var y = -122f - (___rows - 1) * size + height / 2f - size / 2f - 0.12f * size - buttonSize.y / 2f;
        var offset = buttonSize.x / 2f + 0.05f * size;
        addButton(__instance, "Unban all", new Color(0.25f, 0.65f, 0.3f, 1f), new Vector2(centerX - offset, y), buttonSize, () => BannedAbilities.setAllIn(__instance.abilityIcons, false));
        addButton(__instance, "Ban all", new Color(0.8f, 0.25f, 0.25f, 1f), new Vector2(centerX + offset, y), buttonSize, () => BannedAbilities.setAllIn(__instance.abilityIcons, true));
    }

    private static void addButton(AbilityGrid grid, string label, Color color, Vector2 position, Vector2 size, UnityAction action) {
        var item = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
        item.transform.SetParent(grid.transform, false);
        var rect = item.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var image = item.GetComponent<Image>();
        image.color = color;
        var button = item.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        var textItem = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textItem.transform.SetParent(item.transform, false);
        var textRect = textItem.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        var text = textItem.GetComponent<TextMeshProUGUI>();
        text.font = grid.text.font;
        text.text = label;
        text.fontSize = size.y * 0.45f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
    }
}
