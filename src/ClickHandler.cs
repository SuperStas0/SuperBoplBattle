using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class ClickHandler : MonoBehaviour, IPointerClickHandler {
    public AbilityGrid grid;
    public int index;
    public Image[] tintImages;
    public Color[] tintDefaults;
    private bool tinted;

    public void setTinted(bool value) {
        if (value == tinted) return;
        tinted = value;
        for (var i = 0; i < tintImages.Length; i++) {
            tintImages[i].color = value ? tint(tintDefaults[i]) : tintDefaults[i];
        }
    }

    private static Color tint(Color color) {
        var red = Color.Lerp(color, Color.red, 0.5f);
        red.a = color.a * 0.8f;
        return red;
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
