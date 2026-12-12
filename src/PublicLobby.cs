using BepInEx.Configuration;
using Steamworks.Data;
using UnityEngine.SceneManagement;

namespace SuperBoplBattle;

public static class PublicLobby {
    public const string versionKey = "SuperBoplBattle.public";
    public const string hostKey = "SuperBoplBattle.host";
    private const string hiddenKey = "oldLobby";
    private const string lobbyScene = "ChSelect_online";
    private const int off = 0;
    private const int listed = 1;
    private const int unlisted = 2;

    public static ConfigEntry<bool> enabled;

    private static ulong appliedLobby;
    private static int applied = -1;

    public static void init(ConfigFile config) {
        enabled = config.Bind("Online", "Public lobby", false, "Lists your online lobby on the Lobbies page of other SuperBoplBattle players. Changed in game on the Lobbies page.");
    }

    public static bool inLobbyScene {
        get {
            return SceneManager.GetActiveScene().name == lobbyScene;
        }
    }

    public static void update(Lobby lobby, bool owner) {
        if (!owner) {
            appliedLobby = 0;
            return;
        }
        var state = !enabled.Value ? off : inLobbyScene ? listed : unlisted;
        if (lobby.Id.Value == appliedLobby && state == applied) return;
        appliedLobby = lobby.Id.Value;
        applied = state;
        if (state == off) {
            lobby.DeleteData(versionKey);
            lobby.SetFriendsOnly();
            return;
        }
        lobby.SetData(hiddenKey, "1");
        lobby.SetPublic();
        if (state == unlisted) {
            lobby.DeleteData(versionKey);
            return;
        }
        lobby.SetData(hostKey, Steamworks.SteamClient.Name);
        lobby.SetData(versionKey, Plugin.version);
    }
}
