using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SuperBoplBattle;

public static class Round {
    public const int unlimited = 0;
    public const int highestUses = 5;

    private static System.Random random = new System.Random();
    private static GameSessionHandler owner;
    private static bool synced;
    private static bool ended;
    private static bool cooldownOn;
    private static bool amountOn;
    private static bool usesOn;
    private static bool scaleOn;
    private static bool scaleUnique;
    private static bool hideOn;
    private static bool reroll;
    private static bool jumpOn;
    private static bool jumpsOn;
    private static int jumps = 1;
    private static bool castOn;
    private static bool projScaleOn;
    private static bool projSpeedOn;
    private static double jump = 1.0;
    private static double cast = 1.0;
    private static double projScale = 1.0;
    private static double projSpeed = 1.0;
    private static bool propertiesUnique;
    private static readonly double[] cooldowns = new double[3];
    private static readonly bool[] hidden = new bool[3];
    private static int count;
    private static int uses;
    private static int scale;
    private static bool playerScaleOn;
    private static bool playerScaleUnique;
    private static bool spawnOn;
    private static int spawnEvery = 40;
    private static int spawnCount = 3;
    private static double playerScaleShared;
    private static readonly Dictionary<int, double> playerScales = new Dictionary<int, double>();

    public static int rollCount;

    private const string tutorialScene = "Tutorial";
    private static bool tutorial;

    static Round() {
        tutorial = SceneManager.GetActiveScene().name == tutorialScene;
        SceneManager.sceneLoaded += (scene, mode) => {
            if (mode == LoadSceneMode.Single) tutorial = scene.name == tutorialScene;
        };
    }

    public static bool local {
        get {
            return !GameLobby.isOnlineGame && !GameLobby.isPlayingAReplay;
        }
    }

    public static bool modded {
        get {
            return !tutorial && (GameLobby.isPlayingAReplay || !GameLobby.isOnlineGame || synced);
        }
    }

    private static bool live {
        get {
            return owner != null;
        }
    }

    public static bool exposeTime {
        get {
            return !(live && modded && Rando.suddenOn.Value) || Rando.suddenExpose.Value;
        }
    }

    public static int next(int min, int max) {
        if (max < min) return next(max, min);
        return random.Next(min, max + 1);
    }

    public static double roll(double min, double max) {
        var whole = min == System.Math.Floor(min) && max == System.Math.Floor(max) && System.Math.Abs(min) < int.MaxValue && System.Math.Abs(max) < int.MaxValue;
        return whole ? next((int)min, (int)max) : nextDouble(min, max);
    }

    private static int rollUses(int first, int second) {
        if (first != unlimited && second != unlimited) return next(first, second);
        var low = first == unlimited ? second : first;
        if (low == unlimited) return unlimited;
        var top = System.Math.Max(low, highestUses) + 1;
        var value = next(low, top);
        return value == top ? unlimited : value;
    }

    private static bool chance(double percent) {
        return random.NextDouble() * 100.0 < percent;
    }

    private static double nextDouble(double min, double max) {
        if (max < min) return nextDouble(max, min);
        return min + random.NextDouble() * (max - min);
    }

    public static double property(PropertySetting setting) {
        if (!live || !modded) return 1.0;
        if (!setting.rolledOn) return setting.tenths.Value / 10.0;
        return propertiesUnique && !setting.perRound ? multiplier(setting.min.Value, setting.max.Value) : setting.rolled;
    }

    public static double property(AbilityProperty value) {
        return property(AbilitySettings.specific[(int)value]);
    }

    public static double ownCooldown(AbilityMonoBehaviour ability) {
        if (!live || !modded) return 1.0;
        var info = AbilitySettings.find(AbilitySettings.nameOf(ability));
        return info == null || info.cooldown == null ? 1.0 : property(info.cooldown);
    }

    public static double ownCast(AbilityMonoBehaviour ability) {
        if (!live || !modded || ability == null) return 1.0;
        var info = AbilitySettings.find(AbilitySettings.nameOf(ability));
        return info == null || info.cast == null ? 1.0 : property(info.cast);
    }

    private static double multiplier(double minTenths, double maxTenths) {
        if (minTenths <= 0 || maxTenths <= 0) return nextDouble(minTenths / 10.0, maxTenths / 10.0);
        return System.Math.Exp(nextDouble(System.Math.Log(minTenths / 10.0), System.Math.Log(maxTenths / 10.0)));
    }

    public static bool labelled(AbilityProperty value) {
        return live && propertiesUnique && AbilitySettings.specific[(int)value].rolledOn && Features.displayRandomizations.Value;
    }

    public static void roll(GameSessionHandler handler) {
        owner = handler;
        rollCount++;
        ended = false;
        synced = OnlineSync.active;
        var enabled = modded;
        if (enabled && (GameLobby.isOnlineGame || GameLobby.isPlayingAReplay)) random = new System.Random(Updater.RandomInt(0, int.MaxValue));
        cooldownOn = enabled && Rando.cooldownOn.Value;
        amountOn = enabled && Rando.amountOn.Value;
        usesOn = enabled && AbilitySettings.holeUsesRandom.Value;
        scaleOn = enabled && AbilitySettings.holeScaleRandom.Value;
        scaleUnique = AbilitySettings.holeScaleUnique.Value;
        hideOn = enabled && Rando.hideOn.Value;
        reroll = enabled && (Rando.rerollOn.Value ? chance(Rando.rerollChance.Value) : Features.rerollAfterUse.Value);
        propertiesUnique = AbilitySettings.uniqueProperties.Value;
        foreach (var setting in AbilitySettings.settings) {
            setting.rolledOn = enabled && setting.random.Value;
            setting.rolled = setting.rolledOn ? multiplier(setting.min.Value, setting.max.Value) : 1.0;
        }
        jumpOn = enabled && Rando.jumpOn.Value;
        castOn = enabled && Rando.castOn.Value;
        projScaleOn = enabled && Rando.projScaleOn.Value;
        projSpeedOn = enabled && Rando.projSpeedOn.Value;
        jump = jumpOn ? multiplier(Rando.jumpMin.Value, Rando.jumpMax.Value) : 1.0;
        jumpsOn = enabled && Rando.jumpsOn.Value;
        if (jumpsOn) jumps = next(steps(Rando.jumpsMin.Value), steps(Rando.jumpsMax.Value));
        cast = castOn ? multiplier(Rando.castMin.Value, Rando.castMax.Value) : 1.0;
        projScale = projScaleOn ? multiplier(Rando.projScaleMin.Value, Rando.projScaleMax.Value) : 1.0;
        projSpeed = projSpeedOn ? multiplier(Rando.projSpeedMin.Value, Rando.projSpeedMax.Value) : 1.0;
        if (cooldownOn) {
            var shared = multiplier(Rando.cooldownMin.Value, Rando.cooldownMax.Value);
            for (var i = 0; i < cooldowns.Length; i++) {
                cooldowns[i] = Rando.cooldownUnique.Value ? multiplier(Rando.cooldownMin.Value, Rando.cooldownMax.Value) : shared;
            }
        }
        if (amountOn) {
            var value = random.NextDouble() * 100.0;
            count = value < Rando.amountOne.Value ? 1 : value < Rando.amountOne.Value + Rando.amountTwo.Value ? 2 : 3;
        }
        if (usesOn) uses = rollUses(AbilitySettings.holeUsesMin.Value, AbilitySettings.holeUsesMax.Value);
        if (scaleOn) scale = next(AbilitySettings.holeScaleMin.Value, AbilitySettings.holeScaleMax.Value);
        playerScaleOn = enabled && Rando.playerScaleOn.Value;
        playerScaleUnique = Rando.playerScaleUnique.Value;
        playerScales.Clear();
        if (playerScaleOn) playerScaleShared = roll(Rando.playerScaleMin.Value, Rando.playerScaleMax.Value);
        if (playerScaleOn && playerScaleUnique && PlayerHandler.Get() != null) {
            foreach (var player in PlayerHandler.Get().PlayerList()) {
                playerScale(player.Id);
            }
        }
        if (hideOn) {
            var shared = chance(Rando.hideChance.Value);
            for (var i = 0; i < hidden.Length; i++) {
                hidden[i] = Rando.hideUnique.Value ? chance(Rando.hideChance.Value) : shared;
            }
        }
        spawnOn = enabled && Rando.spawnOn.Value;
        if (spawnOn) {
            spawnEvery = next(whole(Rando.spawnIntervalMin.Value), whole(Rando.spawnIntervalMax.Value));
            spawnCount = next(whole(Rando.spawnAmountMin.Value), whole(Rando.spawnAmountMax.Value));
        }
    }

    private static int whole(double value) {
        return (int)System.Math.Round(value, System.MidpointRounding.AwayFromZero);
    }

    public static int spawnInterval {
        get {
            if (live && spawnOn) return spawnEvery;
            return modded ? whole(Features.spawnInterval.Value) : 40;
        }
    }

    public static int spawnAmount {
        get {
            if (live && spawnOn) return spawnCount;
            return modded ? whole(Features.spawnAmount.Value) : 3;
        }
    }

    public static void end() {
        ended = true;
    }

    public static int abilityCount {
        get {
            return live && !ended && amountOn ? count : 0;
        }
    }

    public static GameSessionHandler current {
        get {
            return owner;
        }
    }

    public static double playerScale(int id) {
        if (!live || !playerScaleOn) return modded ? Features.playerScale.Value : 0.0;
        if (!playerScaleUnique) return playerScaleShared;
        double value;
        if (!playerScales.TryGetValue(id, out value)) {
            value = roll(Rando.playerScaleMin.Value, Rando.playerScaleMax.Value);
            playerScales[id] = value;
        }
        return value;
    }

    public static double cooldownMultiplier(int slot) {
        if (!live || !cooldownOn) return -1.0;
        return cooldowns[Mathf.Clamp(slot, 0, 2)];
    }

    public static bool rerollActive {
        get {
            return live && reroll;
        }
    }

    public static double jumpMultiplier {
        get {
            if (live && jumpOn) return jump;
            return modded ? Features.jumpTenths.Value / 10.0 : 1.0;
        }
    }

    private static int steps(double value) {
        return Mathf.Clamp((int)System.Math.Round(value, System.MidpointRounding.AwayFromZero), 1, 3);
    }

    public static int jumpCount {
        get {
            if (live && jumpsOn) return jumps;
            return modded ? steps(Features.jumps.Value) : 1;
        }
    }

    public static double castMultiplier {
        get {
            if (live && castOn) return cast;
            return modded ? Features.castTenths.Value / 10.0 : 1.0;
        }
    }

    public static double projectileScale {
        get {
            if (live && projScaleOn) return projScale;
            return modded ? Features.projScaleTenths.Value / 10.0 : 1.0;
        }
    }

    public static double projectileSpeed {
        get {
            if (live && projSpeedOn) return projSpeed;
            return modded ? Features.projSpeedTenths.Value / 10.0 : 1.0;
        }
    }

    private static RollRow row(string label, double low, double high, bool higherBetter, params double[] values) {
        var item = new RollRow();
        item.label = label;
        foreach (var value in values) {
            item.add(value, RollColors.hex(value, low, high, higherBetter));
        }
        return item;
    }

    public static List<RollRow> rolledRows() {
        var rows = new List<RollRow>();
        if (!live) return rows;
        if (cooldownOn) {
            var low = Rando.cooldownMin.Value / 10.0;
            var high = Rando.cooldownMax.Value / 10.0;
            if (Rando.cooldownUnique.Value) {
                var count = Mathf.Clamp(Settings.Get().NumberOfAbilities, 1, 3);
                var values = new double[count];
                for (var i = 0; i < count; i++) {
                    values[i] = cooldowns[i];
                }
                rows.Add(row(count > 1 ? "Cooldowns" : "Cooldown", low, high, false, values));
            }
            else rows.Add(row("Cooldown", low, high, false, cooldowns[0]));
        }
        if (jumpOn) rows.Add(row("Jump height", Rando.jumpMin.Value / 10.0, Rando.jumpMax.Value / 10.0, true, jump));
        if (jumpsOn) {
            var item = new RollRow();
            item.label = "Jumps";
            item.add(jumps.ToString(), RollColors.hex(jumps, steps(Rando.jumpsMin.Value), steps(Rando.jumpsMax.Value), true));
            rows.Add(item);
        }
        if (castOn) rows.Add(row("Cast time", Rando.castMin.Value / 10.0, Rando.castMax.Value / 10.0, false, cast));
        if (projScaleOn) rows.Add(row("Projectile scale", Rando.projScaleMin.Value / 10.0, Rando.projScaleMax.Value / 10.0, true, projScale));
        if (projSpeedOn) rows.Add(row("Projectile speed", Rando.projSpeedMin.Value / 10.0, Rando.projSpeedMax.Value / 10.0, true, projSpeed));
        if (spawnOn) {
            var item = new RollRow();
            item.label = "Ability drops";
            var off = spawnCount <= 0 || spawnEvery <= 0;
            var rate = off ? 0.0 : spawnCount / (double)spawnEvery;
            var most = whole(Rando.spawnAmountMax.Value) / System.Math.Max(Rando.spawnIntervalMin.Value, 1.0);
            item.add(off ? "OFF" : spawnCount + " every " + spawnEvery + "s", RollColors.hex(rate, 0.0, most, true));
            rows.Add(item);
        }
        if (playerScaleOn) {
            var item = new RollRow();
            var players = PlayerHandler.Get().PlayerList();
            item.label = playerScaleUnique && players.Count > 1 ? "Player scales" : "Player scale";
            if (playerScaleUnique) {
                foreach (var player in players) {
                    addScale(item, playerScale(player.Id));
                }
            }
            else addScale(item, playerScaleShared);
            rows.Add(item);
        }
        return rows;
    }

    private static void addScale(RollRow item, double tenths) {
        var size = System.Math.Abs(tenths);
        var digits = size == System.Math.Floor(size) && size < int.MaxValue ? (int)size / 10 + "." + (int)size % 10 : Numbers.text(size, 10.0);
        var text = tenths == 0.0 ? "0" : (tenths > 0.0 ? "+" : "-") + digits;
        var low = System.Math.Exp(Rando.playerScaleMin.Value / 10.0);
        var high = System.Math.Exp(Rando.playerScaleMax.Value / 10.0);
        item.add(text, RollColors.hex(System.Math.Exp(tenths / 10.0), low, high, true));
    }

    public static int holeUses {
        get {
            if (live && usesOn) return uses;
            return AbilitySettings.holeUses.Value;
        }
    }

    public static int holeScale {
        get {
            if (!live || !scaleOn) return AbilitySettings.holeScale.Value;
            return scaleUnique ? next(AbilitySettings.holeScaleMin.Value, AbilitySettings.holeScaleMax.Value) : scale;
        }
    }

    public static bool isHidden(int slot) {
        if (live && hideOn) return hidden[Mathf.Clamp(slot, 0, 2)];
        return modded && Features.hideAbilities.Value;
    }

    public static bool anyHidden {
        get {
            if (live && hideOn) return hidden[0] || hidden[1] || hidden[2];
            return modded && Features.hideAbilities.Value;
        }
    }
}

[HarmonyPatch(typeof(GameSessionHandler), "WinGame")]
public static class RoundWinPatch {
    [HarmonyPrefix]
    private static void prefix() {
        Round.end();
    }
}

[HarmonyPatch(typeof(GameSessionHandler), "DeclareGameUndecided")]
public static class RoundUndecidedPatch {
    [HarmonyPrefix]
    private static void prefix() {
        Round.end();
    }
}

public class RollRow {
    public string label;
    private readonly List<string> texts = new List<string>();
    private readonly List<string> colors = new List<string>();

    public void add(double value, string color) {
        add(value.ToString("0.00") + "x", color);
    }

    public void add(string value, string color) {
        texts.Add(value);
        colors.Add(color);
    }

    public string text {
        get {
            var result = label;
            for (var i = 0; i < texts.Count; i++) {
                result += " <color=#" + colors[i] + ">" + texts[i] + "</color>";
            }
            return result;
        }
    }

    public int length {
        get {
            var result = label.Length;
            foreach (var item in texts) {
                result += item.Length + 1;
            }
            return result;
        }
    }
}
