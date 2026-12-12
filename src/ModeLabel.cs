using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SuperBoplBattle;

public static class ModeLabel {
    private const string labelName = "localGame_text";
    private const int rescanFrames = 30;

    private static int scene = -1;
    private static int scanned = -100;
    private static bool hidden;

    public static void hide() {
        var handle = SceneManager.GetActiveScene().handle;
        if (handle != scene) {
            scene = handle;
            hidden = false;
        }
        else if (hidden || Time.frameCount - scanned < rescanFrames) return;
        scanned = Time.frameCount;
        foreach (var text in Object.FindObjectsOfType<TMP_Text>()) {
            if (text.name != labelName) continue;
            text.gameObject.SetActive(false);
            hidden = true;
        }
    }
}
