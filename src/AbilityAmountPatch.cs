using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(CharacterSelectBox), "AdaptToNrOfAbilites")]
public static class AbilityAmountPatch {
    public class Snapshot {
        public bool animate;
        public bool[] skipped = new bool[3];
        public float[] heights = new float[3];
    }

    [HarmonyPrefix]
    private static void prefix(CharacterSelectBox __instance, ref bool animate, out Snapshot __state) {
        __state = new Snapshot();
        __state.animate = animate;
        for (var i = 0; i < 3; i++) {
            var slot = __instance.selectables[i + 2] as SelectAbility;
            __state.skipped[i] = slot != null && slot.Skip;
            if (slot != null) __state.heights[i] = slot.GetComponent<RectTransform>().anchoredPosition.y;
        }
        if (__instance.menuState == CharSelectMenu.join) animate = false;
    }

    [HarmonyPostfix]
    private static void postfix(CharacterSelectBox __instance, Snapshot __state) {
        var added = false;
        for (var i = 0; i < 3; i++) {
            var slot = __instance.selectables[i + 2] as SelectAbility;
            if (slot == null || slot.Skip) continue;
            slot.enabled = true;
            if (!__state.skipped[i] || !Features.autoRandom.Value) continue;
            var index = JoinRandomizer.randomIndex(slot);
            if (index >= 0) slot.Select(index);
            added = true;
        }
        if (__state.animate) {
            try {
                repair(__instance);
                AbilityAmountDebug.dump(__instance, "after change");
                SettingsMenu.later(1.5f, () => AbilityAmountDebug.dump(__instance, "1.5 s later"));
            }
            catch (System.Exception error) {
                Plugin.log.LogError(error);
            }
        }
        if (added) __instance.UpdatePlayerInit();
    }

    private static float height(CharacterSelectBox box, int count, int index) {
        if (count == 1) return box.AbilitySelectYPos1;
        if (count == 2) return box.AbilitySelectYPos2[index];
        return Traverse.Create(box).Field<float[]>("originalAbilitySelectPos").Value[index];
    }

    private static bool corrupt(float value, AnimateInOutUI animator) {
        return Mathf.Abs(value - animator.startHeight) < 1f;
    }

    private static void repair(CharacterSelectBox box) {
        var count = Mathf.Clamp(Settings.Get() == null ? 3 : Settings.Get().NumberOfAbilities, 1, 3);
        var state = box.menuState;
        var found = new List<Link>();
        for (var i = 0; i < count; i++) {
            var slot = box.selectables[i + 2] as SelectAbility;
            if (slot == null) continue;
            var rect = slot.GetComponent<RectTransform>();
            foreach (var animator in box.animateSelectables) {
                if (animator == null || animator.animatedTransforms == null) continue;
                var index = System.Array.IndexOf(animator.animatedTransforms, rect);
                if (index < 0) continue;
                var link = new Link();
                link.animator = animator;
                link.rect = rect;
                link.index = index;
                link.slot = i;
                link.heights = Traverse.Create(animator).Field<float[]>("originalHeights").Value;
                if (link.heights != null && index < link.heights.Length) found.Add(link);
            }
        }
        var hasReference = false;
        var reference = 0f;
        foreach (var link in found) {
            if (!link.animator.horizontalInstead || corrupt(link.heights[link.index], link.animator)) continue;
            hasReference = true;
            reference = link.heights[link.index];
            break;
        }
        foreach (var link in found) {
            var animator = link.animator;
            if (animator.horizontalInstead) {
                if (hasReference && corrupt(link.heights[link.index], animator)) link.heights[link.index] = reference;
            }
            else link.heights[link.index] = height(box, count, link.slot);
            if (state == CharSelectMenu.select) animator.AnimateIn();
            else if (state == CharSelectMenu.join) {
                var position = link.rect.anchoredPosition;
                link.rect.anchoredPosition = animator.horizontalInstead ? new Vector2(animator.startHeight, position.y) : new Vector2(position.x, animator.startHeight);
            }
        }
    }

    private class Link {
        public AnimateInOutUI animator;
        public RectTransform rect;
        public int index;
        public int slot;
        public float[] heights;
    }
}
