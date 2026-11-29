using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class ClickHandler : MonoBehaviour, IPointerClickHandler {
    public AbilityGrid grid;
    public int index;
    public Image icon;
    public Color iconDefault;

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
