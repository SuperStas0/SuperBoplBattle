using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Steamworks;
using Steamworks.Data;

namespace SuperBoplBattle;

public static class Foreground {
    private const int restore = 9;

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool BringWindowToTop(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr window, int command);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr window);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, IntPtr process);

    [DllImport("user32.dll")]
    private static extern bool AttachThreadInput(uint attach, uint to, bool enable);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    public static void init() {
        SteamMatchmaking.OnLobbyMemberJoined += joined;
    }

    private static void joined(Lobby lobby, Friend member) {
        try {
            var manager = SteamManager.instance;
            if (manager == null || !SteamClient.IsValid || lobby.Id.Value != manager.currentLobby.Id.Value || member.Id.Value == SteamClient.SteamId.Value) return;
            raise();
        }
        catch (Exception error) {
            Plugin.log.LogWarning("Bringing the game to the foreground failed: " + error.Message);
        }
    }

    private static void raise() {
        var window = Process.GetCurrentProcess().MainWindowHandle;
        if (window == IntPtr.Zero) return;
        var front = GetForegroundWindow();
        if (front == window) return;
        if (IsIconic(window)) ShowWindow(window, restore);
        var own = GetCurrentThreadId();
        var other = front == IntPtr.Zero ? 0u : GetWindowThreadProcessId(front, IntPtr.Zero);
        var attached = other != 0 && other != own && AttachThreadInput(own, other, true);
        BringWindowToTop(window);
        SetForegroundWindow(window);
        if (attached) AttachThreadInput(own, other, false);
    }
}
