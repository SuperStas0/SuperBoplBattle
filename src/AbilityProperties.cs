using System;
using System.Runtime.CompilerServices;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

public enum AbilityProperty {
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

public static class AbilityProperties {
    public static double enginePower = 1.0;

    public class Base {
        public Fix first;
        public Fix second;
        public Fix third;
    }

    public static Fix times(Fix original, double multiplier) {
        return multiplier == 1.0 ? original : original * (Fix)multiplier;
    }

    public static Fix scaled(Fix original, AbilityProperty value) {
        return times(original, Round.property(value));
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
        ValueLabels.show(item.owner, AbilityProperty.GustPower, item.value);
    }

    [HarmonyPrefix]
    private static void prefix(Shockwave __instance) {
        if (!__instance.isGustAbility) return;
        var multiplier = Round.property(AbilityProperty.GustPower);
        if (Round.labelled(AbilityProperty.GustPower)) {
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
        var multiplier = Round.property(AbilityProperty.MeteorPower);
        if (Round.labelled(AbilityProperty.MeteorPower)) ValueLabels.show(__instance.GetPlayerId(), AbilityProperty.MeteorPower, multiplier);
        if (multiplier == 1.0) return;
        __instance.platformForce = __instance.platformForce * (Fix)multiplier;
        __instance.defaultForce = __instance.defaultForce * (Fix)multiplier;
    }
}

[HarmonyPatch(typeof(Dash), nameof(Dash.OnEnterAbility))]
public static class DashValues {
    private static readonly ConditionalWeakTable<Dash, AbilityProperties.Base> originals = new ConditionalWeakTable<Dash, AbilityProperties.Base>();

    [HarmonyPrefix]
    private static void prefix(Dash __instance, Ability ___ability) {
        AbilityProperties.Base original;
        if (!originals.TryGetValue(__instance, out original)) {
            original = new AbilityProperties.Base();
            original.first = __instance.dashLength;
            original.second = __instance.leaveSpeed;
            originals.Add(__instance, original);
        }
        var length = Round.property(AbilityProperty.DashLength);
        var speed = Round.property(AbilityProperty.DashSpeed);
        __instance.dashLength = AbilityProperties.times(original.first, length);
        __instance.leaveSpeed = AbilityProperties.times(original.second, speed);
        if (Round.labelled(AbilityProperty.DashLength)) ValueLabels.show(___ability.GetPlayerInfo().playerId, AbilityProperty.DashLength, length, speed);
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
        rolled.power = Round.property(AbilityProperty.EnginePower);
        rolled.life = Round.property(AbilityProperty.EngineLifespan);
        if (Round.labelled(AbilityProperty.EnginePower)) ValueLabels.show(playerId, AbilityProperty.EnginePower, rolled.power, rolled.life);
    }
}

[HarmonyPatch(typeof(RocketEngine), nameof(RocketEngine.UpdateSim))]
public static class EngineRun {
    [HarmonyPrefix]
    private static void prefix(RocketEngine __instance, Fix ___timeSinceEngineStarted, out Fix __state) {
        __state = ___timeSinceEngineStarted;
        EngineRoll.Rolled rolled;
        AbilityProperties.enginePower = EngineRoll.rolls.TryGetValue(__instance, out rolled) ? rolled.power : 1.0;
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
        AbilityProperties.enginePower = 1.0;
    }
}

[HarmonyPatch(typeof(BoplBody), nameof(BoplBody.AddForceAtPosition))]
public static class EnginePush {
    [HarmonyPrefix]
    private static void prefix(ref Vec2 f) {
        if (AbilityProperties.enginePower != 1.0) f = f * (Fix)AbilityProperties.enginePower;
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
        var multiplier = Round.property(AbilityProperty.BlinkDuration);
        if (Round.labelled(AbilityProperty.BlinkDuration)) {
            BlinkDelayed.Owner owner;
            var id = BlinkCaster.current >= 0 ? BlinkCaster.current : BlinkDelayed.owners.TryGetValue(__instance, out owner) ? owner.id : -1;
            if (id >= 0) ValueLabels.show(id, AbilityProperty.BlinkDuration, multiplier);
        }
        lifeSpan = AbilityProperties.times(lifeSpan, multiplier);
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
    private static void prefix(BounceBall __instance, Ability ___ability, DPhysicsCircle ___collisionCircle) {
        var rolled = rolls.GetOrCreateValue(__instance);
        if (!rolled.known) {
            rolled.known = true;
            rolled.duration = __instance.maxDuration;
        }
        var duration = Round.property(AbilityProperty.RockDuration);
        __instance.maxDuration = AbilityProperties.times(rolled.duration, duration);
        rolled.scale = Round.property(AbilityProperty.RockScale);
        RockSize.begin(__instance, ___ability, ___collisionCircle, rolled.scale);
        if (Round.labelled(AbilityProperty.RockDuration)) ValueLabels.show(___ability.GetPlayerInfo().playerId, AbilityProperty.RockDuration, duration, rolled.scale);
    }
}

[HarmonyPatch(typeof(BounceBall), "LateUpdateSim")]
public static class RockSize {
    public class State {
        public bool active;
        public bool applied;
        public double scale = 1.0;
        public DPhysicsCircle circle;
        public Fix original;
        public Fix result;
    }

    public static readonly ConditionalWeakTable<BounceBall, State> states = new ConditionalWeakTable<BounceBall, State>();
    public static readonly ConditionalWeakTable<Ability, State> abilities = new ConditionalWeakTable<Ability, State>();

    public static void begin(BounceBall ball, Ability ability, DPhysicsCircle circle, double scale) {
        var state = states.GetOrCreateValue(ball);
        state.active = true;
        state.applied = false;
        state.scale = scale;
        state.circle = circle;
        abilities.Remove(ability);
        abilities.Add(ability, state);
    }

    public static void end(BounceBall ball) {
        State state;
        if (!states.TryGetValue(ball, out state)) return;
        restore(state);
        state.active = false;
    }

    public static void apply(State state) {
        if (!state.active || state.scale == 1.0) return;
        state.original = state.circle.Scale;
        state.circle.Scale = state.original * (Fix)state.scale;
        state.result = state.circle.Scale;
        state.applied = true;
    }

    private static void restore(State state) {
        if (!state.applied) return;
        state.applied = false;
        if (state.circle.Scale == state.result) state.circle.Scale = state.original;
    }

    [HarmonyPrefix]
    private static void prefix(BounceBall __instance) {
        State state;
        if (!states.TryGetValue(__instance, out state) || !state.active) return;
        restore(state);
    }

    [HarmonyPostfix]
    private static void postfix(BounceBall __instance) {
        State state;
        if (!states.TryGetValue(__instance, out state)) return;
        apply(state);
    }
}

[HarmonyPatch(typeof(Ability), "UpdateSim")]
public static class RockSizeSync {
    [HarmonyPostfix]
    private static void postfix(Ability __instance) {
        RockSize.State state;
        if (!RockSize.abilities.TryGetValue(__instance, out state) || !state.active) return;
        state.applied = false;
        RockSize.apply(state);
    }
}

[HarmonyPatch(typeof(BounceBall), "ExitAbility")]
public static class RockExit {
    [HarmonyPrefix]
    private static void prefix(BounceBall __instance) {
        RockSize.end(__instance);
    }
}

[HarmonyPatch(typeof(Beam), nameof(Beam.OnEnterAbility))]
public static class BeamValues {
    private static readonly ConditionalWeakTable<Beam, AbilityProperties.Base> originals = new ConditionalWeakTable<Beam, AbilityProperties.Base>();

    [HarmonyPrefix]
    private static void prefix(Beam __instance, Ability ___ability) {
        AbilityProperties.Base original;
        if (!originals.TryGetValue(__instance, out original)) {
            original = new AbilityProperties.Base();
            original.first = __instance.angularAimSpeed;
            original.second = __instance.maxTime;
            original.third = __instance.maxTimeAir;
            originals.Add(__instance, original);
        }
        var speed = Round.property(AbilityProperty.BeamSpeed);
        var duration = Round.property(AbilityProperty.BeamDuration);
        __instance.angularAimSpeed = AbilityProperties.times(original.first, speed);
        if (Round.labelled(AbilityProperty.BeamSpeed)) ValueLabels.show(___ability.GetPlayerInfo().playerId, AbilityProperty.BeamSpeed, speed, duration);
        __instance.maxTime = duration == 1.0 ? original.second : original.second * (Fix)duration;
        __instance.maxTimeAir = duration == 1.0 ? original.third : original.third * (Fix)duration;
    }
}
