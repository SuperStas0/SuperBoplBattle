using System.Text;
using UnityEngine;

namespace SuperBoplBattle;

public static class AbilityAmountDebug {
    public static void dump(CharacterSelectBox box, string title) {
        var text = new StringBuilder();
        text.Append("[ability amount] " + title + ", state " + box.menuState + ", amount " + Settings.Get().NumberOfAbilities);
        for (var i = 2; i <= 4; i++) {
            var slot = box.selectables[i];
            var rect = slot.GetComponent<RectTransform>();
            text.Append("\n  slot " + i + " " + path(rect) + " active " + slot.gameObject.activeInHierarchy + " skip " + slot.Skip + " y " + rect.anchoredPosition.y + " scale " + rect.localScale.x);
        }
        for (var k = 0; k < box.animateSelectables.Length; k++) {
            var animator = box.animateSelectables[k];
            if (animator == null) continue;
            var heights = HarmonyLib.Traverse.Create(animator).Field<float[]>("originalHeights").Value;
            text.Append("\n  animator " + k + " " + path(animator.transform) + " horizontal " + animator.horizontalInstead + " start " + animator.startHeight + " original " + (heights == null ? "none" : string.Join(",", System.Array.ConvertAll(heights, value => value.ToString()))));
            if (animator.animatedTransforms == null) continue;
            foreach (var target in animator.animatedTransforms) {
                text.Append("\n    target " + (target == null ? "none" : path(target) + " x " + target.anchoredPosition.x + " y " + target.anchoredPosition.y));
            }
        }
        Plugin.log.LogInfo(text.ToString());
    }

    private static string path(Transform item) {
        var result = item.name;
        var parent = item.parent;
        for (var i = 0; i < 2 && parent != null; i++) {
            result = parent.name + "/" + result;
            parent = parent.parent;
        }
        return result;
    }
}
