using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class ClickHandler : MonoBehaviour, IPointerClickHandler {
    public AbilityGrid grid;
    public int index;
    public Image[] fadeImages;
    public Color[] fadeDefaults;
    private bool faded;

    public void setFaded(bool value) {
        if (value == faded) return;
        faded = value;
        for (var i = 0; i < fadeImages.Length; i++) {
            fadeImages[i].color = value ? fade(fadeDefaults[i]) : fadeDefaults[i];
        }
    }

    private static Color fade(Color color) {
        var gray = color.grayscale;
        return new Color(dim(color.r, gray), dim(color.g, gray), dim(color.b, gray), color.a * 0.6f);
    }

    private static float dim(float channel, float gray) {
        return Mathf.Lerp(channel, gray, 0.3f) * 0.8f;
    }

    public void OnPointerClick(PointerEventData eventData) {
        if (eventData.button == PointerEventData.InputButton.Left) {
            if (!grid.csb.UseskeyboardMouse) return;
            grid.SelectedIcon = index;
            grid.CloseGrid();
        }
        else if (eventData.button == PointerEventData.InputButton.Right) {
            var sprites = grid.abilityIcons.sprites;
            if (index == 0) {
                var names = new List<string>();
                for (var i = 2; i < sprites.Count; i++) {
                    names.Add(sprites[i].name);
                }
                BannedAbilities.setAll(names, !names.TrueForAll(BannedAbilities.contains));
                return;
            }
            BannedAbilities.toggle(sprites[index + 1].name);
        }
    }
}
