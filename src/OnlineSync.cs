using System.Collections.Generic;
using System.Text;
using BepInEx.Configuration;
using UnityEngine;

namespace SuperBoplBattle;

public static class OnlineSync {
    public const string hostReason = "Set by the lobby host";
    public const string vanillaReason = "Modded lobbies only";

    private const string key = "SuperBoplBattle";
    private const string modsKey = "SuperBoplBattle.mods";
    private const string ackKey = "SuperBoplBattle.applied";
    private const int chunkSize = 4000;
    private const int chunkLimit = 64;
    private const float interval = 0.5f;
    private const float changeDelay = 0.2f;
    private const float joinGrace = 5f;

    private static float lastPoll = -interval;
    private static ulong lobbyId;
    private static string published;
    private static string applied;
    private static Dictionary<ConfigEntryBase, string> own;
    private static bool shared;
    private static bool failed;
    private static bool pending;
    private static string acked;
    private static string snapshot;
    private static string readHeader;
    private static string readBody;

    public static bool settling;
    public static readonly List<string> versionIssues = new List<string>();
    public static readonly List<string> modIssues = new List<string>();
    private static readonly Dictionary<ulong, float> seen = new Dictionary<ulong, float>();

    public static bool following {
        get {
            return own != null;
        }
    }

    public static bool active {
        get {
            return shared;
        }
    }

    public static bool vanilla {
        get {
            return SettingsMenu.onlineScene && !PublicLobby.currentModded;
        }
    }

    public static void init(ConfigFile config) {
        config.SettingChanged += (sender, args) => {
            snapshot = null;
            changed();
        };
    }

    public static void changed() {
        pending = true;
    }

    public static void release() {
        restore();
    }

    private static List<ConfigEntryBase> entries() {
        var list = new List<ConfigEntryBase>();
        list.AddRange(Features.matchEntries());
        list.Add(Features.preventSwap);
        list.Add(Features.fairDraw);
        list.AddRange(Rando.all);
        list.Remove(Rando.display);
        list.AddRange(AbilitySettings.all);
        list.Add(BannedAbilities.stored);
        list.Add(BannedMaps.stored);
        list.Add(BannedMaps.customStored);
        return list;
    }

    private static string keyOf(ConfigEntryBase entry) {
        return entry.Definition.Section + "." + entry.Definition.Key;
    }

    private static string hash(string text) {
        var value = 2166136261u;
        foreach (var character in text) {
            value = (value ^ character) * 16777619u;
        }
        return value.ToString();
    }

    public static void tick() {
        if (failed || Time.unscaledTime - lastPoll < (pending ? changeDelay : interval)) return;
        lastPoll = Time.unscaledTime;
        pending = false;
        try {
            poll();
        }
        catch (System.Exception error) {
            failed = true;
            shared = false;
            settling = false;
            versionIssues.Clear();
            modIssues.Clear();
            Plugin.log.LogError(error);
        }
    }

    private static void poll() {
        var manager = SteamManager.instance;
        if (manager == null || !Steamworks.SteamClient.IsValid || !manager.currentLobby.Id.IsValid) {
            restore();
            shared = false;
            settling = false;
            versionIssues.Clear();
            modIssues.Clear();
            return;
        }
        var lobby = manager.currentLobby;
        if (lobby.Id.Value != lobbyId) {
            lobbyId = lobby.Id.Value;
            published = null;
            acked = null;
            readHeader = null;
            readBody = null;
            seen.Clear();
        }
        var owner = SteamManager.LocalPlayerIsLobbyOwner;
        PublicLobby.update(lobby, owner);
        if (owner) {
            restore();
            publish(lobby);
            sendAmount(manager);
        }
        else if (!(lobby.GetData(key) ?? "").StartsWith(Plugin.version + "|")) {
            restore();
            acknowledge(lobby, "");
        }
        else {
            var body = read(lobby);
            if (body != null) {
                follow(body);
                acknowledge(lobby, hash(body));
            }
        }
        shared = everyone(lobby, owner) && (owner || following);
    }

    private static void acknowledge(Steamworks.Data.Lobby lobby, string value) {
        if (value == acked) return;
        lobby.SetMemberData(ackKey, value);
        acked = value;
    }

    private static bool everyone(Steamworks.Data.Lobby lobby, bool owner) {
        var all = true;
        var waiting = false;
        var expected = owner && published != null ? hash(published) : null;
        var vanilla = string.IsNullOrEmpty(lobby.GetData(PublicLobby.codeKey));
        versionIssues.Clear();
        modIssues.Clear();
        foreach (var member in lobby.Members) {
            var version = lobby.GetMemberData(member, key);
            if (member.Id.Value == Steamworks.SteamClient.SteamId.Value) {
                if (lobby.GetMemberData(member, modsKey) != ModList.text) lobby.SetMemberData(modsKey, ModList.text);
                if (version == Plugin.version) continue;
                lobby.SetMemberData(key, Plugin.version);
                all = false;
                continue;
            }
            float since;
            if (!seen.TryGetValue(member.Id.Value, out since)) {
                since = Time.unscaledTime;
                seen[member.Id.Value] = since;
            }
            if (version != Plugin.version) {
                all = false;
                if (vanilla) continue;
                if (!string.IsNullOrEmpty(version)) versionIssues.Add(Chat.escape(member.Name) + ": version " + Chat.escape(version));
                else if (Time.unscaledTime - since >= joinGrace) versionIssues.Add(Chat.escape(member.Name) + ": no SuperBoplBattle");
                continue;
            }
            if (expected != null && lobby.GetMemberData(member, ackKey) != expected) waiting = true;
            var difference = ModList.compare(lobby.GetMemberData(member, modsKey));
            if (difference != null && !vanilla) modIssues.Add(Chat.escape(member.Name) + "\n" + difference);
        }
        settling = waiting;
        return all;
    }

    private static void sendAmount(SteamManager manager) {
        var settings = Settings.Get();
        if (!GameLobby.isOnlineGame || Round.current != null || settings == null) return;
        var amount = settings.TrueNumberOfAbilities;
        if (amount <= 0 || GameLobby.nrOfAbilities <= 0 || GameLobby.nrOfAbilities == amount) return;
        GameLobby.nrOfAbilities = amount;
        manager.BroadcastLobbyInitPacket();
    }

    private static string current() {
        if (snapshot != null) return snapshot;
        var builder = new StringBuilder();
        foreach (var entry in entries()) {
            if (Equals(entry.BoxedValue, entry.DefaultValue)) continue;
            builder.Append(keyOf(entry)).Append('=').Append(entry.GetSerializedValue()).Append('\n');
        }
        snapshot = builder.ToString();
        return snapshot;
    }

    private static void publish(Steamworks.Data.Lobby lobby) {
        var body = current();
        if (body == published) return;
        var count = (body.Length + chunkSize - 1) / chunkSize;
        for (var i = 0; i < count; i++) {
            var start = i * chunkSize;
            lobby.SetData(key + "." + i, body.Substring(start, System.Math.Min(chunkSize, body.Length - start)));
        }
        lobby.SetData(key, Plugin.version + "|" + count + "|" + hash(body));
        published = body;
    }

    private static string read(Steamworks.Data.Lobby lobby) {
        var header = lobby.GetData(key);
        if (header == readHeader) return readBody;
        var parts = header.Split('|');
        int count;
        if (parts.Length != 3 || !int.TryParse(parts[1], out count) || count < 0 || count > chunkLimit) return null;
        var builder = new StringBuilder();
        for (var i = 0; i < count; i++) {
            builder.Append(lobby.GetData(key + "." + i) ?? "");
        }
        var body = builder.ToString();
        if (hash(body) != parts[2]) return null;
        readHeader = header;
        readBody = body;
        return body;
    }

    private static void follow(string body) {
        if (body == applied && current() == body) return;
        var list = entries();
        if (own == null) {
            own = new Dictionary<ConfigEntryBase, string>();
            foreach (var entry in list) {
                own[entry] = entry.GetSerializedValue();
            }
        }
        var values = new Dictionary<string, string>();
        foreach (var line in body.Split('\n')) {
            var split = line.IndexOf('=');
            if (split > 0) values[line.Substring(0, split)] = line.Substring(split + 1);
        }
        foreach (var entry in list) {
            string value;
            if (!values.TryGetValue(keyOf(entry), out value) || !set(entry, value)) entry.BoxedValue = entry.DefaultValue;
        }
        applied = body;
        BannedAbilities.reload();
    }

    private static bool set(ConfigEntryBase entry, string value) {
        try {
            entry.SetSerializedValue(value);
        }
        catch (System.Exception) {
            return false;
        }
        var number = entry.BoxedValue as double?;
        return number == null || !double.IsNaN(number.Value) && !double.IsInfinity(number.Value);
    }

    private static void restore() {
        if (own == null) return;
        foreach (var pair in own) {
            pair.Key.SetSerializedValue(pair.Value);
        }
        own = null;
        applied = null;
        BannedAbilities.reload();
    }
}
