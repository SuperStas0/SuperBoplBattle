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

    public const double low = 0.5;
    public const double high = 2.0;

    public static double enginePower = 1.0;

    public class Base {
        public Fix first;
        public Fix second;
        public Fix third;
    }

    public static Fix times(Fix original, double multiplier) {
        return multiplier == 1.0 ? original : original * (Fix)multiplier;
    }

    public static Fix scaled(Fix original, AbilityValue value) {
        return times(original, Round.value(value));
    }
}

[HarmonyPatch(typeof(Shockwave), nameof(Shockwave.Init))]
public static class GustPower {
    public class Pending {
        public double value;
        public bool rolled;
        public int owner = -1;
    }

    public static readonly ConditionalWeakTable<Shockwave, Pending> pending = new ConditionalWeakTable<Shockwave, Pending>();

    public static void flush(Pending item) {
        if (!item.rolled || item.owner < 0) return;
        item.rolled = false;
        ValueLabels.show(item.owner, item.value);
    }

    [HarmonyPrefix]
    private static void prefix(Shockwave __instance) {
        if (!__instance.isGustAbility) return;
        var multiplier = Round.value(AbilityValue.GustPower);
        if (Round.labelled(AbilityValue.GustPower)) {
            var item = pending.GetOrCreateValue(__instance);
            item.value = multiplier;
            item.rolled = true;
            flush(item);
        }
        if (multiplier == 1.0) return;
        __instance.platformForce = __instance.platformForce * (Fix)multiplier;
        __instance.defaultForce = __instance.defaultForce * (Fix)multiplier;
    }
}

[HarmonyPatch(typeof(Shockwave), nameof(Shockwave.SetPlayerId))]
public static class GustOwner {
    [HarmonyPostfix]
    private static void postfix(Shockwave __instance, int id) {
        if (!__instance.isGustAbility) return;
        var item = GustPower.pending.GetOrCreateValue(__instance);
        item.owner = id;
        GustPower.flush(item);
    }
}

[HarmonyPatch(typeof(Shockwave), nameof(Shockwave.AddObjectToIgnore))]
public static class MeteorPower {
    [HarmonyPostfix]
    private static void postfix(Shockwave __instance) {
        var multiplier = Round.value(AbilityValue.MeteorPower);
        if (Round.labelled(AbilityValue.MeteorPower)) ValueLabels.show(__instance.GetPlayerId(), multiplier);
        if (multiplier == 1.0) return;
        __instance.platformForce = __instance.platformForce * (Fix)multiplier;
        __instance.defaultForce = __instance.defaultForce * (Fix)multiplier;
    }
}

[HarmonyPatch(typeof(Dash), nameof(Dash.OnEnterAbility))]
public static class DashValues {
    private static readonly ConditionalWeakTable<Dash, AbilityValues.Base> originals = new ConditionalWeakTable<Dash, AbilityValues.Base>();

    [HarmonyPrefix]
    private static void prefix(Dash __instance, Ability ___ability) {
        AbilityValues.Base original;
        if (!originals.TryGetValue(__instance, out original)) {
            original = new AbilityValues.Base();
            original.first = __instance.dashLength;
            original.second = __instance.leaveSpeed;
            originals.Add(__instance, original);
        }
        var length = Round.value(AbilityValue.DashLength);
        var speed = Round.value(AbilityValue.DashSpeed);
        __instance.dashLength = AbilityValues.times(original.first, length);
        __instance.leaveSpeed = AbilityValues.times(original.second, speed);
        if (Round.labelled(AbilityValue.DashLength)) ValueLabels.show(___ability.GetPlayerInfo().playerId, length, speed);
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
    private static void postfix(RocketEngine __instance, int playerId) {
        var rolled = rolls.GetOrCreateValue(__instance);
        rolled.power = Round.value(AbilityValue.EnginePower);
        rolled.life = Round.value(AbilityValue.EngineLifespan);
        if (Round.labelled(AbilityValue.EnginePower)) ValueLabels.show(playerId, rolled.power, rolled.life);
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

[HarmonyPatch(typeof(ShootQuantum), "BlinkObject")]
public static class BlinkCaster {
    public static int current = -1;

    [HarmonyPrefix]
    private static void prefix(int playerId, out int __state) {
        __state = current;
        current = playerId;
    }

    [HarmonyFinalizer]
    private static void finalizer(int __state) {
        current = __state;
    }
}

[HarmonyPatch(typeof(QuantumTunnel), nameof(QuantumTunnel.DelayedInit))]
public static class BlinkDelayed {
    public class Owner {
        public int id = -1;
    }

    public static readonly ConditionalWeakTable<QuantumTunnel, Owner> owners = new ConditionalWeakTable<QuantumTunnel, Owner>();

    [HarmonyPrefix]
    private static void prefix(QuantumTunnel __instance) {
        owners.GetOrCreateValue(__instance).id = BlinkCaster.current;
    }
}

[HarmonyPatch(typeof(QuantumTunnel), nameof(QuantumTunnel.Init), new Type[] { typeof(GameObject), typeof(Fix), typeof(Material), typeof(bool) })]
public static class BlinkDuration {
    [HarmonyPrefix]
    private static void prefix(QuantumTunnel __instance, ref Fix lifeSpan) {
        var multiplier = Round.value(AbilityValue.BlinkDuration);
        if (Round.labelled(AbilityValue.BlinkDuration)) {
            BlinkDelayed.Owner owner;
            var id = BlinkCaster.current >= 0 ? BlinkCaster.current : BlinkDelayed.owners.TryGetValue(__instance, out owner) ? owner.id : -1;
            if (id >= 0) ValueLabels.show(id, multiplier);
        }
        lifeSpan = AbilityValues.times(lifeSpan, multiplier);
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
    private static void prefix(BounceBall __instance, Ability ___ability) {
        var rolled = rolls.GetOrCreateValue(__instance);
        if (!rolled.known) {
            rolled.known = true;
            rolled.duration = __instance.maxDuration;
        }
        var duration = Round.value(AbilityValue.RockDuration);
        __instance.maxDuration = AbilityValues.times(rolled.duration, duration);
        rolled.scale = Round.value(AbilityValue.RockScale);
        if (Round.labelled(AbilityValue.RockDuration)) ValueLabels.show(___ability.GetPlayerInfo().playerId, duration, rolled.scale);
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
    private static void prefix(Beam __instance, Ability ___ability) {
        AbilityValues.Base original;
        if (!originals.TryGetValue(__instance, out original)) {
            original = new AbilityValues.Base();
            original.first = __instance.angularAimSpeed;
            original.second = __instance.maxTime;
            original.third = __instance.maxTimeAir;
            originals.Add(__instance, original);
        }
        var speed = Round.value(AbilityValue.BeamSpeed);
        var duration = Round.value(AbilityValue.BeamDuration);
        __instance.angularAimSpeed = AbilityValues.times(original.first, speed);
        if (Round.labelled(AbilityValue.BeamSpeed)) ValueLabels.show(___ability.GetPlayerInfo().playerId, speed, duration);
        __instance.maxTime = duration == 1.0 ? original.second : original.second * (Fix)duration;
        __instance.maxTimeAir = duration == 1.0 ? original.third : original.third * (Fix)duration;
    }
}
