using UnityEngine;

namespace SuperBoplBattle;

public class Repeater {
    private readonly float delay;
    private readonly float interval;
    private bool holding;
    private float wait;

    public bool initial;

    public Repeater(float delay, float interval) {
        this.delay = delay;
        this.interval = interval;
    }

    public bool step(bool held) {
        if (!held) {
            holding = false;
            return false;
        }
        if (!holding) {
            holding = true;
            initial = true;
            wait = delay;
            return true;
        }
        wait -= Time.unscaledDeltaTime;
        if (wait > 0f) return false;
        initial = false;
        wait = interval;
        return true;
    }

    public void reset() {
        holding = false;
    }
}
