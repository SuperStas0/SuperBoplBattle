using System.Collections.Generic;
using Steamworks;
using UnityEngine;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class LoadoutBubbles : MonoBehaviour {
    public RectTransform row;
    public Image[] icons;
    public string shown;
}

public static class Loadouts {
    private const string key = "SuperBoplBattle.loadout";
    private const int firstSlot = 2;
    private const int slotCount = 3;
    private const float bubbleShare = 0.4f;
    private const float stepShare = 1.12f;
    private const float centerShare = 0.27f;

    private static string published;
    private static ulong publishedLobby;

    public static void update(CharacterSelectHandler_online handler) {
        var manager = SteamManager.instance;
        if (handler == null || handler.characterSelectBox == null || manager == null || !SteamClient.IsValid || !manager.currentLobby.Id.IsValid) return;
        var box = handler.characterSelectBox;
        var template = box.selectables[firstSlot] as SelectAbility;
        if (template == null) return;
        publish(manager.currentLobby, box);
        foreach (var online in handler.networkPlayerBoxes) {
            show(online, template, loadoutOf(manager.currentLobby, online.connectedPlayer, template.abilityIcons));
        }
    }

    private static void publish(Steamworks.Data.Lobby lobby, CharacterSelectBox box) {
        var parts = new List<string>();
        if (box.menuState != CharSelectMenu.join && !Features.hideAbilities.Value) {
            for (var i = firstSlot; i < firstSlot + slotCount && i < box.selectables.Count; i++) {
                var select = box.selectables[i] as SelectAbility;
                if (select != null && select.gameObject.activeSelf) parts.Add(select.SelectedIndex.ToString());
            }
        }
        var text = string.Join(",", parts);
        if (text == published && lobby.Id.Value == publishedLobby) return;
        published = text;
        publishedLobby = lobby.Id.Value;
        lobby.SetMemberData(key, text);
    }

    private static List<int> loadoutOf(Steamworks.Data.Lobby lobby, SteamConnection player, NamedSpriteList list) {
        var result = new List<int>();
        if (player == null || !player.Connected) return result;
        var text = lobby.GetMemberData(new Friend(player.id), key);
        if (!string.IsNullOrEmpty(text)) {
            foreach (var part in text.Split(',')) {
                int index;
                if (result.Count < slotCount && int.TryParse(part, out index) && index >= 0 && index < list.sprites.Count) result.Add(index);
            }
            return result;
        }
        if (!player.lobby_isReady) return result;
        var count = GameLobby.nrOfAbilities < 1 || GameLobby.nrOfAbilities > slotCount ? slotCount : GameLobby.nrOfAbilities;
        var order = count == slotCount ? new int[] { player.lobby_ability1, player.lobby_ability3, player.lobby_ability2 } : new int[] { player.lobby_ability1, player.lobby_ability2 };
        for (var i = 0; i < count; i++) {
            if (order[i] < list.sprites.Count) result.Add(order[i]);
        }
        return result;
    }

    private static void show(CSBox_online online, SelectAbility template, List<int> loadout) {
        var bubbles = online.GetComponent<LoadoutBubbles>();
        if (bubbles == null) bubbles = build(online, template);
        var text = string.Join(",", loadout) + (Features.hideAbilities.Value ? "?" : "");
        if (text == bubbles.shown) return;
        bubbles.shown = text;
        var list = template.abilityIcons;
        var random = JoinRandomizer.indexIn(list);
        var area = (RectTransform)online.transform;
        for (var i = 0; i < bubbles.icons.Length; i++) {
            if (bubbles.icons[i] == null) continue;
            var bubble = (RectTransform)bubbles.icons[i].transform.parent;
            var step = bubble.rect.height * bubble.localScale.y * stepShare;
            var used = i < loadout.Count;
            if (bubble.gameObject.activeSelf != used) bubble.gameObject.SetActive(used);
            if (!used) continue;
            var index = Features.hideAbilities.Value && random >= 0 ? random : loadout[i];
            bubbles.icons[i].sprite = list.sprites[index].sprite;
            bubble.anchoredPosition = new Vector2((i - (loadout.Count - 1) * 0.5f) * step, 0f);
        }
        bubbles.row.anchoredPosition = new Vector2(0f, -area.rect.height * centerShare);
    }

    private static LoadoutBubbles build(CSBox_online online, SelectAbility template) {
        var bubbles = online.gameObject.AddComponent<LoadoutBubbles>();
        bubbles.row = UiKit.rect("Loadout", online.transform);
        bubbles.row.anchorMin = bubbles.row.anchorMax = new Vector2(0.5f, 0f);
        bubbles.row.pivot = new Vector2(0.5f, 0.5f);
        bubbles.row.sizeDelta = Vector2.zero;
        var source = template.abilityIconRenderer.transform.parent;
        var ratio = source.lossyScale.x / online.transform.lossyScale.x * bubbleShare;
        bubbles.icons = new Image[slotCount];
        for (var i = 0; i < slotCount; i++) {
            var copy = Object.Instantiate(source.gameObject, bubbles.row, false);
            copy.name = "Ability " + i;
            var rect = (RectTransform)copy.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.localScale = new Vector3(ratio, ratio, 1f);
            rect.localRotation = Quaternion.identity;
            foreach (var image in copy.GetComponentsInChildren<Image>(true)) {
                image.raycastTarget = false;
                if (image.name == template.abilityIconLockRenderer.name) image.gameObject.SetActive(false);
                if (image.name == template.abilityIconRenderer.name) bubbles.icons[i] = image;
            }
            copy.SetActive(false);
        }
        bubbles.shown = null;
        return bubbles;
    }
}
