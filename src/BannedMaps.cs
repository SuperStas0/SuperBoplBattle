using System.Collections.Generic;
using System.Reflection.Emit;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SuperBoplBattle;

public static class BannedMaps {
    public const int firstScene = 6;

    private static readonly HashSet<int> numbers = new HashSet<int>();
    private static readonly HashSet<string> ids = new HashSet<string>();
    private static ConfigEntry<string> entry;
    private static ConfigEntry<string> customEntry;
    private static string parsed;
    private static string customParsed;

    public static ConfigEntryBase stored {
        get {
            return entry;
        }
    }

    public static ConfigEntryBase customStored {
        get {
            return customEntry;
        }
    }

    public static int count {
        get {
            return Mathf.Max(0, SceneManager.sceneCountInBuildSettings - firstScene);
        }
    }

    public static void init(ConfigFile config) {
        entry = config.Bind("Maps", "Banned", "", "Banned map numbers, comma separated, starting at 1. Changed in game on the Maps page.");
        customEntry = config.Bind("Maps", "BannedCustom", "", "Banned Map Loader map IDs, comma separated. Changed in game on the Maps page.");
    }

    private static HashSet<int> current(string text) {
        if (text == parsed) return numbers;
        parsed = text;
        numbers.Clear();
        foreach (var part in text.Split(',')) {
            int number;
            if (int.TryParse(part.Trim(), out number) && number > 0) numbers.Add(number);
        }
        return numbers;
    }

    private static HashSet<string> customCurrent(string text) {
        if (text == customParsed) return ids;
        customParsed = text;
        ids.Clear();
        foreach (var part in text.Split(',')) {
            var id = part.Trim();
            if (id.Length > 0) ids.Add(id);
        }
        return ids;
    }

    public static bool contains(int number) {
        return current(entry.Value).Contains(number);
    }

    public static bool containsCustom(string id) {
        return customCurrent(customEntry.Value).Contains(id);
    }

    public static bool customBanned(string id) {
        return customCurrent((string)PendingSettings.latest(customEntry)).Contains(id);
    }

    public static void toggle(int number) {
        if (OnlineSync.following) return;
        var list = new HashSet<int>(current(entry.Value));
        if (!list.Remove(number)) list.Add(number);
        save(list);
    }

    public static void toggleCustom(string id) {
        if (OnlineSync.following) return;
        var list = new HashSet<string>(customCurrent(customEntry.Value));
        if (!list.Remove(id)) list.Add(id);
        saveCustom(list);
    }

    public static void set(List<int> maps, List<string> customs, bool banned) {
        if (OnlineSync.following) return;
        var list = new HashSet<int>(current(entry.Value));
        foreach (var map in maps) {
            if (banned) list.Add(map);
            else list.Remove(map);
        }
        save(list);
        var customList = new HashSet<string>(customCurrent(customEntry.Value));
        foreach (var id in customs) {
            if (banned) customList.Add(id);
            else customList.Remove(id);
        }
        saveCustom(customList);
    }

    private static void save(HashSet<int> list) {
        var sorted = new List<int>(list);
        sorted.Sort();
        entry.Value = string.Join(",", sorted);
    }

    private static void saveCustom(HashSet<string> list) {
        var sorted = new List<string>(list);
        sorted.Sort(System.StringComparer.Ordinal);
        customEntry.Value = string.Join(",", sorted);
    }

    public static List<int> allowed(int levels) {
        var banned = current((string)PendingSettings.latest(entry));
        var list = new List<int>();
        if (banned.Count == 0) return list;
        for (var level = 0; level < levels; level++) {
            if (!banned.Contains(level + 1)) list.Add(level);
        }
        return list;
    }

    public static void pickOnline() {
        var list = allowed(count);
        AccessTools.StaticFieldRefAccess<byte>(typeof(GameSession), "currentLevel") = (byte)(list.Count == 0 ? 0 : list[Random.Range(0, list.Count)]);
    }

    public static void loadOnline(string scene) {
        var level = SteamManager.startParameters.currentLevel;
        if (!OnlineSync.active || level == 0 || level >= count) {
            SceneManager.LoadScene(scene);
            return;
        }
        GameSession.SetCurrentLevel(level);
        SceneManager.LoadScene(firstScene + level);
    }

    public static void loadFirst(string scene) {
        var list = allowed(count);
        if (list.Count == 0 || list[0] == 0) {
            SceneManager.LoadScene(scene);
            return;
        }
        var level = list[Random.Range(0, list.Count)];
        GameSession.SetCurrentLevel((byte)level);
        SceneManager.LoadScene(firstScene + level);
    }
}

[HarmonyPatch(typeof(GameSession), nameof(GameSession.RandomBagLevel))]
public static class MapBagPatch {
    [HarmonyPrefix]
    private static bool prefix(ref int __result, ref byte ___currentLevel, bool[] ___playedLevelsBag) {
        if (___playedLevelsBag == null) return true;
        var list = BannedMaps.allowed(___playedLevelsBag.Length);
        if (list.Count == 0) return true;
        if (___currentLevel < ___playedLevelsBag.Length) ___playedLevelsBag[___currentLevel] = true;
        var open = new List<int>();
        foreach (var level in list) {
            if (!___playedLevelsBag[level]) open.Add(level);
        }
        if (open.Count == 0) {
            for (var i = 0; i < ___playedLevelsBag.Length; i++) {
                ___playedLevelsBag[i] = false;
            }
            open = list;
        }
        ___currentLevel = (byte)open[Random.Range(0, open.Count)];
        __result = ___currentLevel;
        return false;
    }
}

[HarmonyPatch(typeof(CharacterSelectHandler), "TryStartGame_inner")]
public static class FirstMapPatch {
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> transpiler(IEnumerable<CodeInstruction> instructions) {
        var target = AccessTools.Method(typeof(SceneManager), nameof(SceneManager.LoadScene), new System.Type[] { typeof(string) });
        var replacement = AccessTools.Method(typeof(BannedMaps), nameof(BannedMaps.loadFirst));
        var codes = new List<CodeInstruction>(instructions);
        for (var i = 1; i < codes.Count; i++) {
            if (!codes[i].Calls(target) || !codes[i - 1].Is(OpCodes.Ldstr, "Level1")) continue;
            codes[i] = new CodeInstruction(OpCodes.Call, replacement).MoveLabelsFrom(codes[i]);
            return codes;
        }
        throw new System.InvalidOperationException("CharacterSelectHandler.TryStartGame_inner: first level load not found");
    }
}

[HarmonyPatch(typeof(CharacterSelectHandler_online), nameof(CharacterSelectHandler_online.ForceStartGame))]
public static class OnlineFirstMapPatch {
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> transpiler(IEnumerable<CodeInstruction> instructions) {
        var target = AccessTools.Method(typeof(SceneManager), nameof(SceneManager.LoadScene), new System.Type[] { typeof(string) });
        var replacement = AccessTools.Method(typeof(BannedMaps), nameof(BannedMaps.loadOnline));
        var codes = new List<CodeInstruction>(instructions);
        for (var i = 1; i < codes.Count; i++) {
            if (!codes[i].Calls(target) || !codes[i - 1].Is(OpCodes.Ldstr, "Level1")) continue;
            codes[i] = new CodeInstruction(OpCodes.Call, replacement).MoveLabelsFrom(codes[i]);
            return codes;
        }
        throw new System.InvalidOperationException("CharacterSelectHandler_online.ForceStartGame: first level load not found");
    }
}

[HarmonyPatch(typeof(CharacterSelectHandler_online), nameof(CharacterSelectHandler_online.TryStartGame))]
public static class OnlineStartPatch {
    private static float lastSound = -10f;

    [HarmonyPrefix]
    private static bool prefix(bool errorSoundIfFail) {
        var manager = SteamManager.instance;
        if (GameLobby.isPlayingAReplay || manager == null) return true;
        var owner = SteamManager.LocalPlayerIsLobbyOwner;
        var modded = !string.IsNullOrEmpty(manager.currentLobby.GetData(PublicLobby.codeKey));
        if (!modded && !owner) return true;
        if (modded && !errorSoundIfFail) return false;
        if (!owner || OnlineSync.settling) {
            decline();
            return false;
        }
        if (OnlineSync.active) BannedMaps.pickOnline();
        return true;
    }

    public static void decline() {
        if (Time.unscaledTime - lastSound < 0.5f) return;
        lastSound = Time.unscaledTime;
        var audio = AudioManager.Get();
        if (audio != null) audio.Play("decline");
    }
}

[HarmonyPatch(typeof(CharacterStatsList), "TryStartNextLevel_online")]
public static class OnlineNextPatch {
    [HarmonyPrefix]
    private static bool prefix(bool allReady) {
        if (!allReady || GameLobby.isPlayingAReplay || !PublicLobby.currentModded) return true;
        if (SteamManager.LocalPlayerIsLobbyOwner && !OnlineSync.settling && !SettingsMenu.open) return true;
        OnlineStartPatch.decline();
        return false;
    }
}

[HarmonyPatch(typeof(CharacterStatsList), nameof(CharacterStatsList.OnNextLevelWasSuggested))]
public static class OnlineSuggestPatch {
    [HarmonyPrefix]
    private static bool prefix() {
        return GameLobby.isPlayingAReplay || !PublicLobby.currentModded;
    }
}
