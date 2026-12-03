using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class FlatFade : MonoBehaviour {
    private class Item {
        public Graphic graphic;
        public Color original;
        public Color applied;
    }

    public Color background;
    public float strength = 0.35f;
    private readonly List<Item> items = new List<Item>();
    private bool faded;

    public void set(bool value) {
        if (value == faded) return;
        faded = value;
        if (faded) {
            collect();
            apply();
        }
        else restore();
    }

    private void LateUpdate() {
        if (faded) apply();
    }

    private void collect() {
        items.Clear();
        foreach (var graphic in GetComponentsInChildren<Graphic>(true)) {
            var item = new Item();
            item.graphic = graphic;
            item.original = graphic.color;
            item.applied = graphic.color;
            items.Add(item);
        }
    }

    private Color blend(Color color) {
        return new Color(Mathf.Lerp(background.r, color.r, strength), Mathf.Lerp(background.g, color.g, strength), Mathf.Lerp(background.b, color.b, strength), color.a);
    }

    private void apply() {
        foreach (var item in items) {
            if (item.graphic == null) continue;
            if (item.graphic.color != item.applied) item.original = item.graphic.color;
            item.applied = blend(item.original);
            if (item.graphic.color != item.applied) item.graphic.color = item.applied;
        }
    }

    private void restore() {
        foreach (var item in items) {
            if (item.graphic != null && item.graphic.color == item.applied) item.graphic.color = item.original;
        }
        items.Clear();
    }
}
