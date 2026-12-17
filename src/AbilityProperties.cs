using System;
using System.Collections.Generic;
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
    RockBounciness,
    MeteorPower,
    BeamSpeed,
    BeamDuration,
    BeamPush,
    GrenadeBlowTime,
    SmokeClouds,
    RollWindUp,
    RollDuration,
    MineActivation,
    MineBlowTime,
    MineArea,
    TeleportArea,
    HookLength,
    MagnetHold,
    SpikeSize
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
        public Fix bounciness;
    }

    public static readonly ConditionalWeakTable<BounceBall, Rolled> rolls = new ConditionalWeakTable<BounceBall, Rolled>();
    private static readonly AccessTools.FieldRef<PhysicsBodyList<Circle>, Dictionary<int, int>> colliderIndexes = AccessTools.FieldRefAccess<PhysicsBodyList<Circle>, Dictionary<int, int>>("instanceIdToColliderIndex");

    [HarmonyPrefix]
    private static void prefix(BounceBall __instance, Ability ___ability, DPhysicsCircle ___collisionCircle, BoplBody ___body) {
        var rolled = rolls.GetOrCreateValue(__instance);
        if (!rolled.known) {
            rolled.known = true;
            rolled.duration = __instance.maxDuration;
            if (___body != null) rolled.bounciness = ___body.bounciness;
        }
        var duration = Round.property(AbilityProperty.RockDuration);
        __instance.maxDuration = AbilityProperties.times(rolled.duration, duration);
        rolled.scale = Round.property(AbilityProperty.RockScale);
        RockSize.begin(__instance, ___ability, ___collisionCircle, rolled.scale);
        var bounciness = Round.property(AbilityProperty.RockBounciness);
        if (___body != null) bounce(___body, ___collisionCircle, AbilityProperties.times(rolled.bounciness, bounciness));
        if (Round.labelled(AbilityProperty.RockDuration)) ValueLabels.show(___ability.GetPlayerInfo().playerId, AbilityProperty.RockDuration, duration, rolled.scale, bounciness);
    }

    private static void bounce(BoplBody body, DPhysicsCircle circle, Fix value) {
        body.bounciness = value;
        if (circle == null || !circle.initHasBeenCalled || DetPhysics.Get() == null) return;
        var circles = DetPhysics.Get().circles;
        int index;
        if (circles == null || !colliderIndexes(circles).TryGetValue(circle.pp.instanceId, out index) || index < 0 || index >= circles.physicsBodies.Length) return;
        circles.physicsBodies[index].bounciness = value;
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
        var push = Round.property(AbilityProperty.BeamPush);
        BeamPush.set(___ability.GetPlayerInfo().playerId, push);
        __instance.angularAimSpeed = AbilityProperties.times(original.first, speed);
        if (Round.labelled(AbilityProperty.BeamSpeed)) ValueLabels.show(___ability.GetPlayerInfo().playerId, AbilityProperty.BeamSpeed, speed, duration, push);
        __instance.maxTime = duration == 1.0 ? original.second : original.second * (Fix)duration;
        __instance.maxTimeAir = duration == 1.0 ? original.third : original.third * (Fix)duration;
    }
}

public static class Once {
    private static readonly ConditionalWeakTable<object, object> seen = new ConditionalWeakTable<object, object>();
    private static readonly object marker = new object();

    public static bool first(object item) {
        object found;
        if (seen.TryGetValue(item, out found)) return false;
        seen.Add(item, marker);
        return true;
    }

    public static bool copy(Component item) {
        var transform = item.GetComponent<FixTransform>();
        return transform != null && transform.IsDuplicated;
    }
}

[HarmonyPatch(typeof(Grenade), "UpdateSim")]
public static class GrenadeBlowTime {
    [HarmonyPrefix]
    private static void prefix(Grenade __instance, bool ___timedExplosion, ref Fix ___selfDestructDelay, Item ___item) {
        if (!Once.first(__instance) || !___timedExplosion || __instance.GetComponent<GrenadeExplode>() == null || Once.copy(__instance)) return;
        var multiplier = Round.property(AbilityProperty.GrenadeBlowTime);
        ___selfDestructDelay = AbilityProperties.times(___selfDestructDelay, multiplier);
        if (Round.labelled(AbilityProperty.GrenadeBlowTime) && ___item != null) ValueLabels.show(___item.OwnerId, AbilityProperty.GrenadeBlowTime, multiplier);
    }
}

[HarmonyPatch(typeof(SmokeGrenadeExplode2), "SpawnCloud")]
public static class SmokeClouds {
    [HarmonyPrefix]
    private static void prefix(ref Vec2[] ___cloudOffsets, Item ___idHolder, out Vec2[] __state) {
        __state = null;
        var original = ___cloudOffsets;
        if (original == null || original.Length == 0) return;
        var multiplier = Round.property(AbilityProperty.SmokeClouds);
        if (Round.labelled(AbilityProperty.SmokeClouds) && ___idHolder != null) ValueLabels.show(___idHolder.OwnerId, AbilityProperty.SmokeClouds, multiplier);
        var count = Math.Max(1, (int)Math.Round(original.Length * multiplier));
        if (count == original.Length) return;
        __state = original;
        ___cloudOffsets = spread(original, count);
    }

    [HarmonyFinalizer]
    private static void finalizer(ref Vec2[] ___cloudOffsets, Vec2[] __state) {
        if (__state != null) ___cloudOffsets = __state;
    }

    private static Vec2[] spread(Vec2[] original, int count) {
        var result = new Vec2[count];
        if (count == 1) return result;
        var radius = 0.0;
        foreach (var item in original) {
            radius += Math.Sqrt((float)item.x * (float)item.x + (float)item.y * (float)item.y);
        }
        radius /= original.Length;
        var start = Math.Atan2((float)original[0].y, (float)original[0].x);
        for (var i = 0; i < count; i++) {
            var angle = start + Math.PI * 2.0 * i / count;
            result[i] = new Vec2((Fix)(Math.Cos(angle) * radius), (Fix)(Math.Sin(angle) * radius));
        }
        return result;
    }
}

[HarmonyPatch(typeof(Roll), "OnEnterAbility")]
public static class RollValues {
    private static readonly ConditionalWeakTable<Roll, AbilityProperties.Base> originals = new ConditionalWeakTable<Roll, AbilityProperties.Base>();

    [HarmonyPrefix]
    private static void prefix(Roll __instance, Ability ___ability, ref Fix ___chargeTime, ref Fix ___dashTime) {
        AbilityProperties.Base original;
        if (!originals.TryGetValue(__instance, out original)) {
            original = new AbilityProperties.Base();
            original.first = ___chargeTime;
            original.second = ___dashTime;
            originals.Add(__instance, original);
        }
        var windUp = Round.property(AbilityProperty.RollWindUp);
        var duration = Round.property(AbilityProperty.RollDuration);
        ___chargeTime = AbilityProperties.times(original.first, windUp);
        ___dashTime = AbilityProperties.times(original.second, duration);
        if (Round.labelled(AbilityProperty.RollWindUp)) ValueLabels.show(___ability.GetPlayerInfo().playerId, AbilityProperty.RollWindUp, windUp, duration);
    }
}

[HarmonyPatch(typeof(Invisibility), "CastInvisibility")]
public static class InvisibleRecharge {
    public static bool on {
        get {
            return Round.modded && AbilitySettings.invisibleRecharge.Value;
        }
    }

    [HarmonyPostfix]
    private static void postfix(InstantAbility ___ia, Fix ___cooldown) {
        if (on && ___ia != null) ___ia.SetCoolDown(___cooldown);
    }
}

[HarmonyPatch(typeof(Invisibility), "OnInvisibiltyEnded")]
public static class InvisibleRechargeEnd {
    [HarmonyPrefix]
    private static bool prefix() {
        return !InvisibleRecharge.on;
    }
}

[HarmonyPatch(typeof(Mine), "LateUpdateSim")]
public static class MineValues {
    [HarmonyPrefix]
    private static void prefix(Mine __instance, ref Fix ___TimeBeforeArmed, ref Fix ___chaseTime, ref Fix ___anticipationDuration, ref Fix ___scanRadius, Item ___item) {
        if (!Once.first(__instance) || Once.copy(__instance)) return;
        var activation = Round.property(AbilityProperty.MineActivation);
        var blow = Round.property(AbilityProperty.MineBlowTime);
        var area = Round.property(AbilityProperty.MineArea);
        ___TimeBeforeArmed = AbilityProperties.times(___TimeBeforeArmed, activation);
        ___chaseTime = AbilityProperties.times(___chaseTime, blow);
        ___anticipationDuration = AbilityProperties.times(___anticipationDuration, blow);
        ___scanRadius = AbilityProperties.times(___scanRadius, area);
        if (Round.labelled(AbilityProperty.MineActivation) && ___item != null) ValueLabels.show(___item.OwnerId, AbilityProperty.MineActivation, activation, blow, area);
    }
}

[HarmonyPatch(typeof(Teleport), "CastAbility")]
public static class TeleportMarker {
    public class Rolled {
        public double value = 1.0;
    }

    public static readonly ConditionalWeakTable<TeleportIndicator, Rolled> rolls = new ConditionalWeakTable<TeleportIndicator, Rolled>();

    [HarmonyPostfix]
    private static void postfix(TeleportIndicator ___teleportIndicator, InstantAbility ___instantAbility) {
        Rolled rolled;
        if (___teleportIndicator == null || rolls.TryGetValue(___teleportIndicator, out rolled)) return;
        rolled = new Rolled();
        rolled.value = Round.property(AbilityProperty.TeleportArea);
        rolls.Add(___teleportIndicator, rolled);
        if (Round.labelled(AbilityProperty.TeleportArea)) ValueLabels.show(___instantAbility.GetPlayerId(), AbilityProperty.TeleportArea, rolled.value);
        if (rolled.value != 1.0) widen(Traverse.Create(___teleportIndicator).Field("particle").GetValue<ParticleSystem>(), (float)rolled.value);
    }

    private static void widen(ParticleSystem system, float multiplier) {
        while (system != null) {
            var shape = system.shape;
            shape.radius = shape.radius * multiplier;
            system = system.transform.childCount > 0 ? system.transform.GetChild(0).GetComponent<ParticleSystem>() : null;
        }
    }
}

[HarmonyPatch(typeof(TeleportIndicator), "DoTeleport")]
public static class TeleportArea {
    [HarmonyPrefix]
    private static void prefix(TeleportIndicator __instance, ref Fix ___playerTeleportRadius, ref Fix ___teleportRadius, out AbilityProperties.Base __state) {
        __state = new AbilityProperties.Base();
        __state.first = ___playerTeleportRadius;
        __state.second = ___teleportRadius;
        TeleportMarker.Rolled rolled;
        var multiplier = TeleportMarker.rolls.TryGetValue(__instance, out rolled) ? rolled.value : Round.property(AbilityProperty.TeleportArea);
        ___playerTeleportRadius = AbilityProperties.times(___playerTeleportRadius, multiplier);
        ___teleportRadius = AbilityProperties.times(___teleportRadius, multiplier);
    }

    [HarmonyFinalizer]
    private static void finalizer(ref Fix ___playerTeleportRadius, ref Fix ___teleportRadius, AbilityProperties.Base __state) {
        if (__state == null) return;
        ___playerTeleportRadius = __state.first;
        ___teleportRadius = __state.second;
    }
}

[HarmonyPatch(typeof(HookshotInstant), "FireHook")]
public static class HookLength {
    [HarmonyPrefix]
    private static void prefix(ref Fix ___startingSegmentSeparation, PlayerInfo ___playerInfo, out Fix __state) {
        __state = ___startingSegmentSeparation;
        var multiplier = Round.property(AbilityProperty.HookLength);
        if (Round.labelled(AbilityProperty.HookLength)) ValueLabels.show(___playerInfo.playerId, AbilityProperty.HookLength, multiplier);
        ___startingSegmentSeparation = AbilityProperties.times(___startingSegmentSeparation, multiplier);
    }

    [HarmonyFinalizer]
    private static void finalizer(ref Fix ___startingSegmentSeparation, Fix __state) {
        ___startingSegmentSeparation = __state;
    }
}

[HarmonyPatch(typeof(MagnetGun), "OnEnterAbility")]
public static class MagnetHold {
    public class Rolled {
        public double value = 1.0;
    }

    public static readonly ConditionalWeakTable<MagnetGun, Rolled> rolls = new ConditionalWeakTable<MagnetGun, Rolled>();

    [HarmonyPostfix]
    private static void postfix(MagnetGun __instance, Ability ___ability) {
        var rolled = rolls.GetOrCreateValue(__instance);
        rolled.value = Round.property(AbilityProperty.MagnetHold);
        if (Round.labelled(AbilityProperty.MagnetHold)) ValueLabels.show(___ability.GetPlayerInfo().playerId, AbilityProperty.MagnetHold, rolled.value);
    }
}

[HarmonyPatch(typeof(MagnetGun), "UpdateSim")]
public static class MagnetHoldRun {
    private const int holding = 3;
    private static readonly System.Reflection.FieldInfo state = AccessTools.Field(typeof(MagnetGun), "state");

    [HarmonyPrefix]
    private static void prefix(MagnetGun __instance, ref Fix ___maxPullDuration, out Fix __state) {
        __state = ___maxPullDuration;
        MagnetHold.Rolled rolled;
        if (!MagnetHold.rolls.TryGetValue(__instance, out rolled) || rolled.value == 1.0 || Convert.ToInt32(state.GetValue(__instance)) != holding) return;
        ___maxPullDuration = AbilityProperties.times(___maxPullDuration, rolled.value);
    }

    [HarmonyFinalizer]
    private static void finalizer(ref Fix ___maxPullDuration, Fix __state) {
        ___maxPullDuration = __state;
    }
}

[HarmonyPatch(typeof(Spike), "CastSpike")]
public static class SpikeCast {
    public static int owner = -1;

    [HarmonyPrefix]
    private static void prefix(Ability ___ability) {
        owner = ___ability.GetPlayerInfo().playerId;
    }

    [HarmonyFinalizer]
    private static void finalizer() {
        owner = -1;
    }
}

[HarmonyPatch(typeof(SpikeAttack), nameof(SpikeAttack.Initialize))]
public static class SpikeSize {
    [HarmonyPrefix]
    private static void prefix(ref Fix scale) {
        if (SpikeCast.owner < 0) return;
        var multiplier = Round.property(AbilityProperty.SpikeSize);
        if (Round.labelled(AbilityProperty.SpikeSize)) ValueLabels.show(SpikeCast.owner, AbilityProperty.SpikeSize, multiplier);
        scale = AbilityProperties.times(scale, multiplier);
    }
}
