using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine.InputSystem;

namespace SuperBoplBattle;

public static class PlayerMemory {
    private class Record {
        public int color;
        public int team;
        public string[] abilities = new string[3];
    }

    private static readonly FieldInfo selfRef = AccessTools.Field(typeof(CharacterSelectHandler), "selfRef");
    private const string onlineKey = "online";

    private static readonly FieldInfo onlineRef = AccessTools.Field(typeof(CharacterSelectHandler_online), "selfRef");
    private static readonly FieldInfo allReady = AccessTools.Field(typeof(CharacterSelectHandler), "allReadyForMoreThanOneFrame");
    private static ConfigEntry<string> stored;
    private static readonly Dictionary<string, Record> records = new Dictionary<string, Record>();
    private static readonly Dictionary<CharacterSelectBox, string> keys = new Dictionary<CharacterSelectBox, string>();
    private static readonly HashSet<CharacterSelectBox> remembered = new HashSet<CharacterSelectBox>();
    private static CharSelectMenu onlineState;
    private static List<Player> matchPlayers;

    public static void init(ConfigFile config) {
        stored = config.Bind("PlayerMemory", "Players", "", "Remembered character select choices per input device: device|color|team|ability,ability,ability entries separated by semicolons. Written on match start while Player memory is on.");
        load();
    }

    private static void load() {
        records.Clear();
        foreach (var part in stored.Value.Split(';')) {
            var fields = part.Split('|');
            if (fields.Length != 4 || fields[0].Length == 0) continue;
            int color;
            int team;
            if (!int.TryParse(fields[1], out color) || !int.TryParse(fields[2], out team)) continue;
            var record = new Record();
            record.color = color;
            record.team = team;
            var names = fields[3].Split(',');
            for (var i = 0; i < names.Length && i < 3; i++) {
                record.abilities[i] = names[i];
            }
            records[fields[0]] = record;
        }
    }

    private static void write() {
        var parts = new List<string>();
        foreach (var pair in records) {
            var names = new string[3];
            for (var i = 0; i < 3; i++) {
                names[i] = clean(pair.Value.abilities[i] ?? "");
            }
            parts.Add(pair.Key + "|" + pair.Value.color + "|" + pair.Value.team + "|" + string.Join(",", names));
        }
        stored.Value = string.Join(";", parts);
        Persist.saveConfig();
    }

    private static string clean(string text) {
        var chars = new List<char>();
        foreach (var item in text) {
            if (item == ';' || item == '|' || item == ',' || item < ' ') continue;
            chars.Add(item);
        }
        return new string(chars.ToArray());
    }

    private static bool local() {
        return !GameLobby.isOnlineGame && handler() != null;
    }

    private static CharacterSelectHandler handler() {
        return (CharacterSelectHandler)selfRef.GetValue(null);
    }

    private static CharacterSelectHandler_online onlineHandler() {
        return (CharacterSelectHandler_online)onlineRef.GetValue(null);
    }

    private static bool returning() {
        var players = PlayerHandler.Get();
        if (players == null || players.PlayerList() != matchPlayers) return false;
        foreach (var player in players.PlayerList()) {
            if (player.IsLocalPlayer) return true;
        }
        return false;
    }

    private static string baseKey(CharacterSelectBox box) {
        if (box.UseskeyboardMouse) return "keyboard";
        var pad = box.currentGamePad;
        if (pad == null) return null;
        var key = clean(pad.layout + "/" + pad.description.product);
        var serial = clean(pad.description.serial ?? "");
        return serial.Length > 0 ? key + "/" + serial : key + "#";
    }

    private static void assign(CharacterSelectBox box) {
        keys.Remove(box);
        var key = baseKey(box);
        if (key == null) return;
        if (key.EndsWith("#")) {
            var number = 1;
            while (keys.ContainsValue(key + number)) {
                number++;
            }
            key += number;
        }
        keys[box] = key;
    }

    private static SelectColor colorOf(CharacterSelectBox box) {
        foreach (var item in box.selectables) {
            var color = item as SelectColor;
            if (color != null) return color;
        }
        return null;
    }

    private static TeamSelector teamOf(CharacterSelectBox box) {
        foreach (var item in box.selectables) {
            var team = item as TeamSelector;
            if (team != null) return team;
        }
        return null;
    }

    private static void apply(CharacterSelectBox box) {
        string key;
        Record record;
        if (!keys.TryGetValue(box, out key) || !records.TryGetValue(key, out record)) return;
        remembered.Add(box);
        use(box, record, true);
    }

    private static void use(CharacterSelectBox box, Record record, bool withTeam) {
        var color = colorOf(box);
        if (color != null && record.color >= 0 && record.color < color.playerColors.Length) color.Select(record.color);
        var team = withTeam ? teamOf(box) : null;
        if (team != null && record.team >= 0 && record.team < team.teams.teamColors.Length) team.Select(record.team);
        if (!Features.autoRandom.Value) {
            for (var i = 0; i < 3; i++) {
                var slot = box.selectables[i + 2] as SelectAbility;
                if (slot == null || string.IsNullOrEmpty(record.abilities[i])) continue;
                var index = slot.abilityIcons.sprites.FindIndex(sprite => sprite.name == record.abilities[i]);
                if (index >= 0) slot.Select(index);
            }
        }
        box.UpdatePlayerInit();
    }

    private static void resolveColors(CharacterSelectBox joined) {
        var boxes = handler().characterSelectBoxes;
        var own = colorOf(joined);
        if (own != null && usedByRemembered(boxes, joined, own.selectedIndex)) moveColor(boxes, joined, own);
        foreach (var box in boxes) {
            if (box.menuState == CharSelectMenu.join || remembered.Contains(box)) continue;
            var color = colorOf(box);
            if (color == null || !usedByRemembered(boxes, box, color.selectedIndex)) continue;
            moveColor(boxes, box, color);
        }
    }

    private static void moveColor(CharacterSelectBox[] boxes, CharacterSelectBox box, SelectColor color) {
        var count = color.playerColors.Length;
        for (var step = 1; step < count; step++) {
            var index = (color.selectedIndex + step) % count;
            if (used(boxes, box, index)) continue;
            color.Select(index);
            box.UpdatePlayerInit();
            return;
        }
    }

    private static bool usedByRemembered(CharacterSelectBox[] boxes, CharacterSelectBox self, int index) {
        foreach (var box in boxes) {
            if (box == self || box.menuState == CharSelectMenu.join || !remembered.Contains(box)) continue;
            var color = colorOf(box);
            if (color != null && color.selectedIndex == index) return true;
        }
        return false;
    }

    private static bool used(CharacterSelectBox[] boxes, CharacterSelectBox self, int index) {
        foreach (var box in boxes) {
            if (box == self || box.menuState == CharSelectMenu.join) continue;
            var color = colorOf(box);
            if (color != null && color.selectedIndex == index) return true;
        }
        return false;
    }

    private static void save() {
        foreach (var box in handler().characterSelectBoxes) {
            string key;
            if (box.menuState != CharSelectMenu.ready || !keys.TryGetValue(box, out key)) continue;
            records[key] = recordOf(box);
        }
        write();
    }

    private static Record recordOf(CharacterSelectBox box) {
        var record = new Record();
        var color = colorOf(box);
        var team = teamOf(box);
        record.color = color != null ? color.selectedIndex : 0;
        record.team = team != null ? team.selectedIndex : 0;
        for (var i = 0; i < 3; i++) {
            var slot = box.selectables[i + 2] as SelectAbility;
            if (slot != null && slot.SelectedIndex >= 0 && slot.SelectedIndex < slot.abilityIcons.sprites.Count) record.abilities[i] = slot.abilityIcons.sprites[slot.SelectedIndex].name;
        }
        return record;
    }

    [HarmonyPatch(typeof(CharacterSelectHandler), "Awake")]
    private static class HandlerAwake {
        [HarmonyPostfix]
        private static void postfix() {
            keys.Clear();
            remembered.Clear();
        }
    }

    [HarmonyPatch(typeof(CharacterSelectBox), nameof(CharacterSelectBox.OnEnterSelect))]
    private static class EnterSelect {
        [HarmonyPrefix]
        private static void prefix(CharacterSelectBox __instance, out bool __state) {
            __state = __instance.menuState == CharSelectMenu.join;
        }

        [HarmonyPostfix]
        private static void postfix(CharacterSelectBox __instance, bool __state) {
            if (!__state) return;
            if (!local()) {
                online(__instance);
                return;
            }
            assign(__instance);
            remembered.Remove(__instance);
            if (!Features.playerMemory.Value) return;
            apply(__instance);
            resolveColors(__instance);
        }
    }

    private static void online(CharacterSelectBox box) {
        var handler = onlineHandler();
        Record record;
        if (!Features.playerMemory.Value || handler == null || handler.characterSelectBox != box || returning() || !records.TryGetValue(onlineKey, out record)) return;
        use(box, record, false);
    }

    [HarmonyPatch(typeof(CharacterSelectHandler_online), nameof(CharacterSelectHandler_online.ForceStartGame))]
    private static class OnlineStart {
        [HarmonyPostfix]
        private static void postfix() {
            var players = PlayerHandler.Get();
            matchPlayers = players != null ? players.PlayerList() : null;
        }
    }

    [HarmonyPatch(typeof(CharacterSelectHandler_online), "Update")]
    private static class OnlineUpdate {
        [HarmonyPostfix]
        private static void postfix(CharacterSelectHandler_online __instance) {
            var box = __instance.characterSelectBox;
            if (box == null || box.menuState == onlineState) return;
            onlineState = box.menuState;
            if (onlineState != CharSelectMenu.trueReady || !Features.playerMemory.Value) return;
            records[onlineKey] = recordOf(box);
            write();
        }
    }

    [HarmonyPatch(typeof(CharacterSelectBox), nameof(CharacterSelectBox.OnEnterJoin))]
    private static class EnterJoin {
        [HarmonyPostfix]
        private static void postfix(CharacterSelectBox __instance) {
            keys.Remove(__instance);
            remembered.Remove(__instance);
        }
    }

    [HarmonyPatch(typeof(CharacterSelectBox), "SetToPlayerChoices")]
    private static class Restore {
        [HarmonyPostfix]
        private static void postfix(CharacterSelectBox __instance) {
            if (GameLobby.isOnlineGame) {
                online(__instance);
                return;
            }
            if (!local()) return;
            assign(__instance);
            string key;
            if (keys.TryGetValue(__instance, out key) && records.ContainsKey(key)) remembered.Add(__instance);
        }
    }

    [HarmonyPatch(typeof(CharacterSelectHandler), "TryStartGame_inner")]
    private static class StartGame {
        [HarmonyPrefix]
        private static void prefix(out bool __state) {
            __state = Features.playerMemory.Value && local() && CharacterSelectHandler.startButtonAvailable && (bool)allReady.GetValue(null);
        }

        [HarmonyPostfix]
        private static void postfix(bool __state) {
            if (__state && !CharacterSelectHandler.startButtonAvailable) save();
        }
    }
}
