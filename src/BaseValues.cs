using System;
using System.Collections.Generic;
using System.Reflection;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

public static class BaseValues {
    private const int searchDepth = 2;
    private static readonly Dictionary<AbilityProperty, double> found = new Dictionary<AbilityProperty, double>();
    private static readonly AbilityProperty[] seconds = new AbilityProperty[] {
        AbilityProperty.EngineLifespan, AbilityProperty.BlinkDuration, AbilityProperty.RockDuration, AbilityProperty.BeamDuration,
        AbilityProperty.GrenadeBlowTime, AbilityProperty.RollWindUp, AbilityProperty.RollDuration, AbilityProperty.MineActivation,
        AbilityProperty.MineBlowTime, AbilityProperty.MagnetHold
    };

    public static bool known(AbilityProperty value) {
        return of(value) > 0.0;
    }

    public static double of(AbilityProperty value) {
        double number;
        if (found.TryGetValue(value, out number)) return number;
        number = read(value);
        if (number > 0.0 || AbilitySettings.prefabOf("Dash") != null) found[value] = number;
        return number;
    }

    public static string text(AbilityProperty value, double multiplier) {
        var origin = of(value);
        if (origin <= 0.0) return Numbers.text(Math.Round(multiplier, 2), 1.0) + "x";
        if (value == AbilityProperty.SmokeClouds) return Math.Max(1, Numbers.whole(origin * multiplier)).ToString();
        return Numbers.text(rounded(origin * multiplier), 1.0) + (Array.IndexOf(seconds, value) >= 0 ? "s" : "");
    }

    private static double rounded(double value) {
        if (value <= 0.0) return value;
        var digits = Math.Max(0, 2 - (int)Math.Floor(Math.Log10(value)));
        return Math.Round(value, Math.Min(digits, 15));
    }

    private static double read(AbilityProperty value) {
        switch (value) {
            case AbilityProperty.GustPower:
                var gust = part<Shockwave>("Gust");
                return gust != null && gust.isGustAbility ? fix(gust, "defaultForce") : -1.0;
            case AbilityProperty.DashLength:
                return fix(part<Dash>("Dash"), "dashLength");
            case AbilityProperty.DashSpeed:
                return fix(part<Dash>("Dash"), "leaveSpeed");
            case AbilityProperty.EnginePower:
                return peak(curve(part<RocketEngine>("Engine")));
            case AbilityProperty.EngineLifespan:
                return last(curve(part<RocketEngine>("Engine")));
            case AbilityProperty.BlinkDuration:
                return fix(part<ShootQuantum>("Blink gun"), "WallDuration");
            case AbilityProperty.RockDuration:
                return fix(part<BounceBall>("Rock"), "maxDuration");
            case AbilityProperty.RockScale:
                return fix(field(part<BounceBall>("Rock"), "collisionCircle"), "startRadius");
            case AbilityProperty.RockBounciness:
                var rock = part<BounceBall>("Rock");
                return fix(rock == null ? null : rock.GetComponent<BoplBody>(), "bounciness");
            case AbilityProperty.MeteorPower:
                return fix(field(part<MeteorSmash>("Meteor"), "ShockwavePrefab"), "defaultForce");
            case AbilityProperty.BeamSpeed:
                return fix(part<Beam>("Beam"), "angularAimSpeed");
            case AbilityProperty.BeamDuration:
                return fix(part<Beam>("Beam"), "maxTime");
            case AbilityProperty.GrenadeBlowTime:
                return fix(part<Grenade>("Grenade"), "detonationTime");
            case AbilityProperty.SmokeClouds:
                var offsets = field(part<SmokeGrenadeExplode2>("Smoke"), "cloudOffsets") as Vec2[];
                return offsets == null ? -1.0 : offsets.Length;
            case AbilityProperty.RollWindUp:
                return fix(part<Roll>("Roll"), "chargeTime");
            case AbilityProperty.RollDuration:
                return fix(part<Roll>("Roll"), "dashTime");
            case AbilityProperty.MineActivation:
                return fix(part<Mine>("Mine"), "TimeBeforeArmed");
            case AbilityProperty.MineBlowTime:
                var mine = part<Mine>("Mine");
                var chase = fix(mine, "chaseTime");
                var warning = fix(mine, "anticipationDuration");
                return chase < 0.0 || warning < 0.0 ? -1.0 : chase + warning;
            case AbilityProperty.MineArea:
                return fix(part<Mine>("Mine"), "scanRadius");
            case AbilityProperty.TeleportArea:
                return fix(part<TeleportIndicator>("Teleport"), "teleportRadius");
            case AbilityProperty.HookLength:
                var hook = part<HookshotInstant>("Grappling hook");
                var separation = fix(hook, "startingSegmentSeparation");
                var segments = field(field(hook, "ropePrefab"), "nrOfSegments");
                return separation < 0.0 || !(segments is int) ? -1.0 : separation * (int)segments;
            case AbilityProperty.MagnetHold:
                return fix(part<MagnetGun>("Magnet gun"), "maxPullDuration");
            case AbilityProperty.SpikeSize:
                var extents = field(field(field(part<Spike>("Spike"), "spikePrefab"), "hitbox"), "startExtents");
                if (!(extents is Vec2)) return -1.0;
                var size = (Vec2)extents;
                return 2.0 * Math.Max((float)size.x, (float)size.y);
        }
        return -1.0;
    }

    private static T part<T>(string ability) where T : Component {
        var prefab = AbilitySettings.prefabOf(ability);
        return prefab == null ? null : search<T>(prefab, searchDepth, new HashSet<GameObject>());
    }

    private static T search<T>(GameObject item, int depth, HashSet<GameObject> seen) where T : Component {
        if (item == null || !seen.Add(item)) return null;
        var own = item.GetComponentInChildren<T>(true);
        if (own != null || depth == 0) return own;
        foreach (var component in item.GetComponentsInChildren<MonoBehaviour>(true)) {
            if (component == null) continue;
            foreach (var info in component.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)) {
                var target = linked(info.GetValue(component));
                if (target == null) continue;
                var match = search<T>(target, depth - 1, seen);
                if (match != null) return match;
            }
        }
        return null;
    }

    private static GameObject linked(object value) {
        var item = value as GameObject;
        if (item != null) return item;
        var component = value as Component;
        return component != null ? component.gameObject : null;
    }

    private static object field(object owner, string name) {
        if (owner == null) return null;
        var unity = owner as UnityEngine.Object;
        if (!ReferenceEquals(unity, null) && unity == null) return null;
        var item = Traverse.Create(owner).Field(name);
        return item.FieldExists() ? item.GetValue() : null;
    }

    private static double fix(object owner, string name) {
        var value = field(owner, name);
        return value is Fix ? (float)(Fix)value : -1.0;
    }

    private static KeyFrameF[] curve(RocketEngine engine) {
        var animation = field(engine, "ForceAnim") as AnimationCurveFixed;
        return animation == null || animation.keys == null || animation.keys.Length == 0 ? null : animation.keys;
    }

    private static double peak(KeyFrameF[] keys) {
        if (keys == null) return -1.0;
        var best = 0.0;
        foreach (var key in keys) {
            best = Math.Max(best, (float)key.value);
        }
        return best;
    }

    private static double last(KeyFrameF[] keys) {
        return keys == null ? -1.0 : (float)keys[keys.Length - 1].time;
    }
}
