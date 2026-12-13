using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SuperBoplBattle;

public static class ModeLabel {
    private const string labelName = "localGame_text";
    private const int rescanFrames = 30;

    private static int scene = -1;
    private static int scanned = -100;
    private static readonly List<GameObject> found = new List<GameObject>();

    public static void hide() {
        var handle = SceneManager.GetActiveScene().handle;
        if (handle != scene) {
            scene = handle;
            found.Clear();
            scan(true);
        }
        else if (found.Count == 0 && Time.frameCount - scanned >= rescanFrames) scan(false);
        for (var i = found.Count - 1; i >= 0; i--) {
            if (found[i] == null) found.RemoveAt(i);
            else if (found[i].activeSelf) found[i].SetActive(false);
        }
    }

    private static void scan(bool inactive) {
        scanned = Time.frameCount;
        foreach (var text in Object.FindObjectsOfType<TMP_Text>(inactive)) {
            if (text.name == labelName) found.Add(text.gameObject);
        }
    }
}
