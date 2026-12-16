using System.Collections.Generic;
using System.Reflection.Emit;
using System.Security.Cryptography;
using HarmonyLib;
using Steamworks;
using Steamworks.Data;
using UnityEngine.SceneManagement;

namespace SuperBoplBattle;

public static class PublicLobby {
    public const string versionKey = "SuperBoplBattle.public";
    public const string hostKey = "SuperBoplBattle.host";
    public const string hostIdKey = "SuperBoplBattle.hostId";
    public const string codeKey = "SuperBoplBattle.code";
    public const string pingKey = "SuperBoplBattle.ping";
    public const string gameVersionKey = "version";
    public const string vanillaSearchKey = "LFM";
    public const string vanillaOwnerKey = "accId";
    public const string suffix = "+SuperBoplBattle";
    public const int codeLength = 6;
    public const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const string lobbyScene = "ChSelect_online";
    private const int listed = 1;
    private const int unlisted = 2;

    public static bool listing;

    private static ulong appliedLobby;
    private static int applied = -1;
    private static ulong pingLobby;
    private static bool relayStarted;
    private static int moddedFrame = -1;
    private static bool moddedNow;

    public static bool inLobbyScene {
        get {
            return SceneManager.GetActiveScene().name == lobbyScene;
        }
    }

    public static bool currentModded {
        get {
            if (moddedFrame == UnityEngine.Time.frameCount) return moddedNow;
            moddedFrame = UnityEngine.Time.frameCount;
            var manager = SteamManager.instance;
            moddedNow = manager != null && SteamClient.IsValid && manager.currentLobby.Id.IsValid && !string.IsNullOrEmpty(manager.currentLobby.GetData(codeKey));
            return moddedNow;
        }
    }

    public static string ownVersion {
        get {
            return Constants.version + suffix;
        }
    }

    public static bool isModded(Lobby lobby) {
        return lobby.GetData(gameVersionKey) == ownVersion;
    }

    public static bool versionMatches(string lobbyVersion, string gameVersion) {
        return lobbyVersion == gameVersion || lobbyVersion == gameVersion + suffix;
    }

    public static void startRelay() {
        if (relayStarted || !SteamClient.IsValid) return;
        relayStarted = true;
        SteamNetworkingUtils.InitRelayNetworkAccess();
    }

    public static string newCode() {
        var bytes = new byte[codeLength];
        using (var random = RandomNumberGenerator.Create()) {
            random.GetBytes(bytes);
        }
        var characters = new char[codeLength];
        for (var i = 0; i < codeLength; i++) {
            characters[i] = alphabet[bytes[i] % alphabet.Length];
        }
        return new string(characters);
    }

    public static string clean(string text) {
        var characters = new List<char>();
        foreach (var character in (text ?? "").ToUpperInvariant()) {
            if (alphabet.IndexOf(character) >= 0 && characters.Count < codeLength) characters.Add(character);
        }
        return new string(characters.ToArray());
    }

    private static bool managed(Lobby lobby) {
        return !string.IsNullOrEmpty(lobby.GetData(codeKey)) || lobby.MemberCount <= 1;
    }

    public static void update(Lobby lobby, bool owner) {
        if (!owner || !managed(lobby)) {
            appliedLobby = 0;
            return;
        }
        publishPing(lobby);
        var state = listing && inLobbyScene ? listed : unlisted;
        if (lobby.Id.Value == appliedLobby && state == applied) return;
        appliedLobby = lobby.Id.Value;
        applied = state;
        if (lobby.GetData(gameVersionKey) != ownVersion) lobby.SetData(gameVersionKey, ownVersion);
        if (string.IsNullOrEmpty(lobby.GetData(codeKey))) lobby.SetData(codeKey, newCode());
        lobby.SetData(hostKey, SteamClient.Name);
        lobby.SetData(hostIdKey, SteamClient.SteamId.Value.ToString());
        if (state == unlisted) {
            lobby.DeleteData(versionKey);
            lobby.SetInvisible();
            return;
        }
        lobby.SetData(versionKey, Plugin.version);
        lobby.SetPublic();
    }

    private static void publishPing(Lobby lobby) {
        if (pingLobby == lobby.Id.Value) return;
        var location = SteamNetworkingUtils.LocalPingLocation;
        if (!location.HasValue) return;
        pingLobby = lobby.Id.Value;
        lobby.SetData(pingKey, location.Value.ToString());
    }

    public static int ping(Lobby lobby) {
        var text = lobby.GetData(pingKey);
        if (string.IsNullOrEmpty(text)) return -1;
        var location = NetPingLocation.TryParseFromString(text);
        if (!location.HasValue) return -1;
        return SteamNetworkingUtils.EstimatePingTo(location.Value);
    }
}

[HarmonyPatch]
public static class JoinVersionPatch {
    private static bool Prepare() {
        return TargetMethod() != null;
    }

    private static System.Reflection.MethodBase TargetMethod() {
        var type = AccessTools.Inner(typeof(SteamManager), "<JoinLobby>d__14");
        return type == null ? null : AccessTools.Method(type, "MoveNext");
    }

    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> transpiler(IEnumerable<CodeInstruction> instructions) {
        var version = AccessTools.Field(typeof(Constants), nameof(Constants.version));
        var equality = AccessTools.Method(typeof(string), "op_Equality", new System.Type[] { typeof(string), typeof(string) });
        var replacement = AccessTools.Method(typeof(PublicLobby), nameof(PublicLobby.versionMatches));
        var codes = new List<CodeInstruction>(instructions);
        for (var i = 1; i < codes.Count; i++) {
            if (!codes[i].Calls(equality) || !codes[i - 1].LoadsField(version)) continue;
            codes[i] = new CodeInstruction(OpCodes.Call, replacement).MoveLabelsFrom(codes[i]);
            return codes;
        }
        throw new System.InvalidOperationException("SteamManager.JoinLobby: version check not found");
    }
}
