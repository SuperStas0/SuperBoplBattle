using System;
using System.Runtime.CompilerServices;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

public enum AbilityValue {
    GustPower,
    DashLength,
    DashSpeed,
    EnginePower,
    EngineLifespan,
    BlinkDuration,
    RockDuration,
    RockScale,
    MeteorPower,
    BeamSpeed,
    BeamDuration
}

public static class AbilityValues {
    public static readonly int[] group = new int[] { 0, 1, 1, 2, 2, 3, 4, 4, 5, 6, 6 };

    public static readonly string[] names = new string[] {
        "Gust power", "Dash length", "Dash speed", "Engine power", "Engine lifespan", "Blink gun duration",
        "Rock duration", "Rock scale", "Meteor power", "Beam rotation speed", "Beam duration"
    };

    public static double enginePower = 1.0;

    public class Base {
        public Fix first;
        public Fix second;
        public Fix third;
    }

    public static Fix scaled(Fix original, AbilityValue value) {
        var multiplier = Round.value(value);
        return multiplier == 1.0 ? original : original * (Fix)multiplier;
    }
}

[HarmonyPatch(typeof(Shockwave), nameof(Shockwave.Init))]
public static class GustPower {
    [HarmonyPrefix]
    private static void prefix(Shockwave __instance) {
        if (!__instance.isGustAbility) return;
        var multiplier = Round.value(AbilityValue.GustPower);
        if (multiplier == 1.0) return;
        __instance.platformForce = __instance.platformForce * (Fix)multiplier;
        __instance.defaultForce = __instance.defaultForce * (Fix)multiplier;
    }
}

[HarmonyPatch(typeof(Shockwave), nameof(Shockwave.AddObjectToIgnore))]
public static class MeteorPower {
    [HarmonyPostfix]
    private static void postfix(Shockwave __instance) {
        var multiplier = Round.value(AbilityValue.MeteorPower);
        if (multiplier == 1.0) return;
        __instance.platformForce = __instance.platformForce * (Fix)multiplier;
        __instance.defaultForce = __instance.defaultForce * (Fix)multiplier;
    }
}

[HarmonyPatch(typeof(Dash), nameof(Dash.OnEnterAbility))]
public static class DashValues {
    private static readonly ConditionalWeakTable<Dash, AbilityValues.Base> originals = new ConditionalWeakTable<Dash, AbilityValues.Base>();

    [HarmonyPrefix]
    private static void prefix(Dash __instance) {
        AbilityValues.Base original;
        if (!originals.TryGetValue(__instance, out original)) {
            original = new AbilityValues.Base();
            original.first = __instance.dashLength;
            original.second = __instance.leaveSpeed;
            originals.Add(__instance, original);
        }
        __instance.dashLength = AbilityValues.scaled(original.first, AbilityValue.DashLength);
        __instance.leaveSpeed = AbilityValues.scaled(original.second, AbilityValue.DashSpeed);
    }
}

[HarmonyPatch(typeof(RocketEngine), nameof(RocketEngine.RocketEngineInit))]
public static class EngineRoll {
    public class Rolled {
        public double life = 1.0;
        public double power = 1.0;
    }

    public static readonly ConditionalWeakTable<RocketEngine, Rolled> rolls = new ConditionalWeakTable<RocketEngine, Rolled>();

    [HarmonyPostfix]
    private static void postfix(RocketEngine __instance) {
        var rolled = rolls.GetOrCreateValue(__instance);
        rolled.life = Round.value(AbilityValue.EngineLifespan);
        rolled.power = Round.value(AbilityValue.EnginePower);
    }
}

[HarmonyPatch(typeof(RocketEngine), nameof(RocketEngine.UpdateSim))]
public static class EngineRun {
    [HarmonyPrefix]
    private static void prefix(RocketEngine __instance, Fix ___timeSinceEngineStarted, out Fix __state) {
        __state = ___timeSinceEngineStarted;
        EngineRoll.Rolled rolled;
        AbilityValues.enginePower = EngineRoll.rolls.TryGetValue(__instance, out rolled) ? rolled.power : 1.0;
    }

    [HarmonyPostfix]
    private static void postfix(RocketEngine __instance, ref Fix ___timeSinceEngineStarted, Fix __state) {
        EngineRoll.Rolled rolled;
        if (!EngineRoll.rolls.TryGetValue(__instance, out rolled) || rolled.life == 1.0) return;
        var passed = ___timeSinceEngineStarted - __state;
        if (passed > Fix.Zero) ___timeSinceEngineStarted = __state + passed / (Fix)rolled.life;
    }

    [HarmonyFinalizer]
    private static void finalizer() {
        AbilityValues.enginePower = 1.0;
    }
}

[HarmonyPatch(typeof(BoplBody), nameof(BoplBody.AddForceAtPosition))]
public static class EnginePush {
    [HarmonyPrefix]
    private static void prefix(ref Vec2 f) {
        if (AbilityValues.enginePower != 1.0) f = f * (Fix)AbilityValues.enginePower;
    }
}

[HarmonyPatch(typeof(QuantumTunnel), nameof(QuantumTunnel.Init), new Type[] { typeof(GameObject), typeof(Fix), typeof(Material), typeof(bool) })]
public static class BlinkDuration {
    [HarmonyPrefix]
    private static void prefix(ref Fix lifeSpan) {
        lifeSpan = AbilityValues.scaled(lifeSpan, AbilityValue.BlinkDuration);
    }
}

[HarmonyPatch(typeof(BounceBall), nameof(BounceBall.OnEnterAbility))]
public static class RockStart {
    public class Rolled {
        public Fix duration;
        public bool known;
        public double scale = 1.0;
    }

    public static readonly ConditionalWeakTable<BounceBall, Rolled> rolls = new ConditionalWeakTable<BounceBall, Rolled>();

    [HarmonyPrefix]
    private static void prefix(BounceBall __instance) {
        var rolled = rolls.GetOrCreateValue(__instance);
        if (!rolled.known) {
            rolled.known = true;
            rolled.duration = __instance.maxDuration;
        }
        __instance.maxDuration = AbilityValues.scaled(rolled.duration, AbilityValue.RockDuration);
        rolled.scale = Round.value(AbilityValue.RockScale);
    }
}

[HarmonyPatch(typeof(BounceBall), nameof(BounceBall.LateUpdateSim))]
public static class RockGrow {
    [HarmonyPrefix]
    private static void prefix(Fix ___scaleSum, out Fix __state) {
        __state = ___scaleSum;
    }

    [HarmonyPostfix]
    private static void postfix(BounceBall __instance, bool ___IsExiting, ref Fix ___scaleSum, ref Fix ___scaleLastFrame, DPhysicsCircle ___collisionCircle, Fix __state) {
        if (___IsExiting) return;
        RockStart.Rolled rolled;
        if (!RockStart.rolls.TryGetValue(__instance, out rolled) || rolled.scale == 1.0) return;
        var grown = ___scaleSum - __state;
        if (grown == Fix.Zero) return;
        var before = ___collisionCircle.Scale;
        ___collisionCircle.Scale = before + grown * (Fix)(rolled.scale - 1.0);
        ___scaleSum += ___collisionCircle.Scale - before;
        ___scaleLastFrame = ___collisionCircle.Scale;
    }
}

[HarmonyPatch(typeof(Beam), nameof(Beam.OnEnterAbility))]
public static class BeamValues {
    private static readonly ConditionalWeakTable<Beam, AbilityValues.Base> originals = new ConditionalWeakTable<Beam, AbilityValues.Base>();

    [HarmonyPrefix]
    private static void prefix(Beam __instance) {
        AbilityValues.Base original;
        if (!originals.TryGetValue(__instance, out original)) {
            original = new AbilityValues.Base();
            original.first = __instance.angularAimSpeed;
            original.second = __instance.maxTime;
            original.third = __instance.maxTimeAir;
            originals.Add(__instance, original);
        }
        __instance.angularAimSpeed = AbilityValues.scaled(original.first, AbilityValue.BeamSpeed);
        var duration = Round.value(AbilityValue.BeamDuration);
        __instance.maxTime = duration == 1.0 ? original.second : original.second * (Fix)duration;
        __instance.maxTimeAir = duration == 1.0 ? original.third : original.third * (Fix)duration;
    }
}
