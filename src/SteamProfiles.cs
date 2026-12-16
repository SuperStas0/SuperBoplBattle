using System;
using HarmonyLib;
using Steamworks;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SuperBoplBattle;

public class ProfileClick : MonoBehaviour, IPointerClickHandler {
    public Func<ulong> target;
    public Func<bool> leftOpens;

    public void OnPointerClick(PointerEventData data) {
        var right = data.button == PointerEventData.InputButton.Right;
        var left = data.button == PointerEventData.InputButton.Left && leftOpens();
        if (right || left) SteamProfiles.open(target());
    }
}

public static class SteamProfiles {
    public static void open(ulong id) {
        if (id == 0 || !SteamClient.IsValid) return;
        SteamFriends.OpenUserOverlay(id, "steamid");
    }

    private static ulong connected(int index) {
        var manager = SteamManager.instance;
        if (manager == null || index >= manager.connectedPlayers.Count) return 0;
        return manager.connectedPlayers[index].id.Value;
    }

    private static void attach(SteamFrameButton square, Func<ulong> target) {
        if (square == null || square.GetComponent<ProfileClick>() != null) return;
        var click = square.gameObject.AddComponent<ProfileClick>();
        click.target = target;
        click.leftOpens = () => square.button == null || !square.button.enabled;
    }

    [HarmonyPatch(typeof(SteamFrame), "Start")]
    public static class FramePatch {
        [HarmonyPostfix]
        private static void postfix(SteamFrame __instance) {
            attach(__instance.SelfSquare, () => SteamClient.IsValid ? SteamClient.SteamId.Value : 0);
            for (var i = 0; i < __instance.squares.Count; i++) {
                var index = i;
                attach(__instance.squares[i], () => connected(index));
            }
        }
    }
}
