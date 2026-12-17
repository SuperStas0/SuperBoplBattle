using System.Collections.Generic;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

public class TrajectoryLine : MonoBehaviour {
    private const int maxSteps = 300;
    private const float width = 0.3f;
    private const float alpha = 0.85f;
    private const float saturation = 1.3f;
    private const float brightness = 0.85f;
    private const int missileSpeed = 60;
    private const string shadow = "_ShadowColor";

    private static readonly AccessTools.FieldRef<BowTransform, Vec2> bowInput = AccessTools.FieldRefAccess<BowTransform, Vec2>("inputVector");
    private static readonly AccessTools.FieldRef<BowTransform, bool> bowFired = AccessTools.FieldRefAccess<BowTransform, bool>("hasFired");
    private static readonly AccessTools.FieldRef<BowTransform, int> bowFrame = AccessTools.FieldRefAccess<BowTransform, int>("loadingFrame");
    private static readonly AccessTools.FieldRef<BowTransform, Fix> bowSpeed = AccessTools.FieldRefAccess<BowTransform, Fix>("ArrowSpeed");
    private static readonly AccessTools.FieldRef<BowTransform, PlayerBody> bowBody = AccessTools.FieldRefAccess<BowTransform, PlayerBody>("body");
    private static readonly AccessTools.FieldRef<BowTransform, BoplBody> bowArrow = AccessTools.FieldRefAccess<BowTransform, BoplBody>("Arrow");
    private static readonly AccessTools.FieldRef<BowTransform, Player> bowPlayer = AccessTools.FieldRefAccess<BowTransform, Player>("player");
    private static readonly AccessTools.FieldRef<ThrowItem2, Vec2> throwDir = AccessTools.FieldRefAccess<ThrowItem2, Vec2>("dir");
    private static readonly AccessTools.FieldRef<ThrowItem2, bool> throwFired = AccessTools.FieldRefAccess<ThrowItem2, bool>("hasFired");
    private static readonly AccessTools.FieldRef<ThrowItem2, bool> throwReleased = AccessTools.FieldRefAccess<ThrowItem2, bool>("hasInputtedFire");
    private static readonly AccessTools.FieldRef<ThrowItem2, Fix> throwStamp = AccessTools.FieldRefAccess<ThrowItem2, Fix>("FireInputTimeStamp");
    private static readonly AccessTools.FieldRef<ThrowItem2, Fix> throwTime = AccessTools.FieldRefAccess<ThrowItem2, Fix>("timePassed");
    private static readonly AccessTools.FieldRef<ThrowItem2, bool> throwGrounded = AccessTools.FieldRefAccess<ThrowItem2, bool>("isGroundedThrow");
    private static readonly AccessTools.FieldRef<ThrowItem2, PlayerBody> throwBody = AccessTools.FieldRefAccess<ThrowItem2, PlayerBody>("body");
    private static readonly AccessTools.FieldRef<ThrowItem2, Player> throwPlayer = AccessTools.FieldRefAccess<ThrowItem2, Player>("player");
    private static readonly AccessTools.FieldRef<ThrowItem2, Grenade> throwGrenade = AccessTools.FieldRefAccess<ThrowItem2, Grenade>("grenade");
    private static readonly AccessTools.FieldRef<ThrowItem2, BoplBody> throwGrenadeBody = AccessTools.FieldRefAccess<ThrowItem2, BoplBody>("grenadeBody");
    private static readonly AccessTools.FieldRef<Missile, BoplBody> missileBody = AccessTools.FieldRefAccess<Missile, BoplBody>("body");
    private static readonly AccessTools.FieldRef<Missile, FixTransform> missileTransform = AccessTools.FieldRefAccess<Missile, FixTransform>("fixTrans");
    private static readonly AccessTools.FieldRef<MachoThrow2, Boulder> boulderHeld = AccessTools.FieldRefAccess<MachoThrow2, Boulder>("heldBoulder");
    private static readonly AccessTools.FieldRef<MachoThrow2, MachoThrow2.ThrowState> boulderState = AccessTools.FieldRefAccess<MachoThrow2, MachoThrow2.ThrowState>("state");
    private static readonly AccessTools.FieldRef<MachoThrow2, bool> boulderFacing = AccessTools.FieldRefAccess<MachoThrow2, bool>("facingRight");
    private static readonly AccessTools.FieldRef<MachoThrow2, DPhysicsBox> boulderHurtbox = AccessTools.FieldRefAccess<MachoThrow2, DPhysicsBox>("hurtbox");
    private static readonly AccessTools.FieldRef<MachoThrow2, PlayerBody> boulderBody = AccessTools.FieldRefAccess<MachoThrow2, PlayerBody>("body");
    private static readonly AccessTools.FieldRef<MachoThrow2, Player> boulderPlayer = AccessTools.FieldRefAccess<MachoThrow2, Player>("player");
    private static readonly AccessTools.FieldRef<SparkShot, Missile> sparkMissile = AccessTools.FieldRefAccess<SparkShot, Missile>("missile");
    private static readonly AccessTools.FieldRef<SparkShot, Player> sparkPlayer = AccessTools.FieldRefAccess<SparkShot, Player>("player");
    private static readonly AccessTools.FieldRef<SparkShot, SparkShot.State> sparkState = AccessTools.FieldRefAccess<SparkShot, SparkShot.State>("state");
    private static readonly Vector3[] points = new Vector3[maxSteps + 1];
    private static Material material;
    private static int skipped;
    private static readonly HashSet<int> ignored = new HashSet<int>();
    private static readonly HashSet<int> touched = new HashSet<int>();
    private static Vec2 steer;
    private static Fix turn;

    public BowTransform bow;
    public ThrowItem2 thrower;
    public Missile missile;
    public MachoThrow2 boulder;
    public SparkShot spark;
    private LineRenderer line;

    public static void attach(MonoBehaviour owner, BowTransform bowPart, ThrowItem2 throwPart, Missile missilePart, MachoThrow2 boulderPart = null) {
        if (owner.GetComponentInParent<TrajectoryLine>(true) != null || owner.GetComponentInChildren<TrajectoryLine>(true) != null) return;
        var item = owner.gameObject.AddComponent<TrajectoryLine>();
        item.bow = bowPart;
        item.thrower = throwPart;
        item.missile = missilePart;
        item.boulder = boulderPart;
    }

    private void LateUpdate() {
        var count = 0;
        Player player = null;
        if (Features.displayTrajectories.Value && DetPhysics.Get() != null) {
            if (bow != null) count = bowPath(out player);
            else if (thrower != null) count = throwPath(out player);
            else if (missile != null) count = missilePath(out player);
            else if (boulder != null) count = boulderPath(out player);
        }
        if (count < 2) {
            if (line != null && line.enabled) line.enabled = false;
            return;
        }
        if (line == null) create();
        line.enabled = true;
        var color = player != null && player.Color != null ? player.Color.GetColor(shadow) : Color.white;
        float hue;
        float sat;
        float value;
        Color.RGBToHSV(color, out hue, out sat, out value);
        color = Color.HSVToRGB(hue, Mathf.Clamp01(sat * saturation), Mathf.Max(value, brightness));
        color.a = alpha;
        line.startColor = line.endColor = color;
        line.positionCount = count;
        for (var i = 0; i < count; i++) {
            line.SetPosition(i, points[i]);
        }
    }

    private void OnDisable() {
        if (line != null) line.enabled = false;
    }

    private void create() {
        if (material == null) material = new Material(Shader.Find("Sprites/Default"));
        var copied = transform.Find("Trajectory");
        if (copied != null) Destroy(copied.gameObject);
        var holder = new GameObject("Trajectory");
        holder.transform.SetParent(transform, false);
        line = holder.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.material = material;
        line.startWidth = line.endWidth = width;
        line.numCapVertices = 2;
        var sprite = GetComponent<SpriteRenderer>();
        if (sprite != null) {
            line.sortingLayerID = sprite.sortingLayerID;
            line.sortingOrder = sprite.sortingOrder + 1;
        }
    }

    private int bowPath(out Player player) {
        player = bowPlayer(bow);
        var body = bowBody(bow);
        var arrow = bowArrow(bow);
        if (bowFired(bow) || body == null || arrow == null) return 0;
        var start = body.position + bow.FirepointOffset.x * body.right + bow.FirepointOffset.y * body.up;
        var direction = Vec2.Normalized(bowInput(bow));
        var scale = body.fixtrans.Scale;
        var factor = Fix.One + (scale - Fix.One) / (Fix)2L;
        var velocity = direction * ((Fix)bowFrame(bow) + Fix.One) * bowSpeed(bow) * factor + body.selfImposedVelocity;
        velocity = velocity * (Fix)Round.projectileSpeed;
        var circle = arrow.GetComponent<DPhysicsCircle>();
        var radius = Fix.Zero;
        if (circle != null && circle.Scale != Fix.Zero) {
            var size = Fix.Min(Fix.Max(scale, circle.MinScale), circle.MaxScale);
            if (Round.projectileScale != 1.0) size = Fix.Min(Fix.Max(size * (Fix)Round.projectileScale, circle.MinScale), circle.MaxScale);
            radius = circle.radius * size / circle.Scale;
        }
        return simulate(start, velocity, arrow.gravityScale, arrow.airFriction01, radius);
    }

    private int throwPath(out Player player) {
        player = throwPlayer(thrower);
        var body = throwBody(thrower);
        var grenade = throwGrenade(thrower);
        var item = throwGrenadeBody(thrower);
        if (throwFired(thrower) || body == null || player == null || grenade == null || item == null || grenade.hasBeenThrown || grenade.IsDestroyed) return 0;
        var direction = throwDir(thrower);
        var side = (Fix)(thrower.transform.localScale.x < 0f ? -1 : 1);
        var offset = throwGrounded(thrower) ? thrower.gThrowPosition : thrower.aThrowPosition;
        var start = body.position + Vec2.ComplexMul(new Vec2(body.rotation), player.Scale * offset * side);
        var time = throwReleased(thrower) ? throwStamp(thrower) : throwTime(thrower);
        var force = Fix.Lerp(thrower.minThrowForce, thrower.maxThrowForce, Fix.Clamp01(time * thrower.ThrowForceGainSpeed));
        var ratio = scaleRatio(item);
        var impulse = body.fixtrans.Scale * force * direction * (Fix)Round.projectileSpeed * ratio;
        var velocity = item.StartVelocity + impulse * item.InverseMass;
        var circle = item.GetComponent<DPhysicsCircle>();
        var radius = circle != null ? circle.radius * ratio : Fix.Zero;
        return simulate(start, velocity, item.gravityScale, item.airFriction01, radius);
    }

    private int missilePath(out Player player) {
        player = null;
        var body = missileBody(missile);
        var heading = missileTransform(missile);
        if (body == null || heading == null || body.IsBeingHeld()) return 0;
        var owner = missile.GetComponent<Item>();
        if (owner != null) player = PlayerHandler.Get().GetPlayer(owner.OwnerId);
        var speed = (Fix)(long)missileSpeed;
        var pilot = spark != null && spark.isActiveAndEnabled && sparkMissile(spark) == missile && sparkState(spark) != SparkShot.State.Exit ? sparkPlayer(spark) : null;
        if (pilot != null && pilot.InSparkShot) {
            var aim = pilot.AimVector();
            if (Vec2.SqrMagnitude(aim) >= Constants.DEADZONE * Constants.DEADZONE) {
                steer = Vec2.Normalized(aim);
                turn = spark.SparkRotationSpeed * GameTime.FixedTimeStep;
            }
            var moving = Vec2.Magnitude(body.velocity);
            if (moving > Fix.Zero) speed = moving;
        }
        var velocity = Vec2.Normalized(heading.up) * speed;
        var count = simulate(body.position, velocity, Fix.Zero, Fix.One, colliderRadius(missile.gameObject));
        turn = Fix.Zero;
        return count;
    }

    private int boulderPath(out Player player) {
        player = boulderPlayer(boulder);
        var body = boulderBody(boulder);
        var held = boulderHeld(boulder);
        var hurtbox = boulderHurtbox(boulder);
        var state = boulderState(boulder);
        if (body == null || player == null || hurtbox == null || held == null || held.IsDestroyed || !held.isActiveAndEnabled || held.HasBeenDropped()) return 0;
        if (state != MachoThrow2.ThrowState.idle && state != MachoThrow2.ThrowState.walk && state != MachoThrow2.ThrowState.turn && state != MachoThrow2.ThrowState.throwAnticipation) return 0;
        var hitbox = held.hitbox;
        if (hitbox == null || hitbox.IsDestroyed) return 0;
        var least = Vec2.NormalizedSafe(boulder.minThrowVector);
        var direction = player.AimVector();
        if (direction == Vec2.zero) direction = body.right * (boulderFacing(boulder) ? Fix.One : -Fix.One);
        if (Vec2.Dot(body.up, direction) < Vec2.Dot(least, Vec2.up)) {
            if (Vec2.Dot(body.right, direction) < Fix.Zero) least.x *= -Fix.One;
            direction = Vec2.ComplexMul(least, body.right);
        }
        var strength = (hurtbox.Scale + (boulder.proportionOfExtraStrFromScale - Fix.One)) / boulder.proportionOfExtraStrFromScale;
        var velocity = direction * boulder.throwSpeed * (Fix)Round.projectileSpeed * strength * hitbox.inverseMass;
        skipped = hitbox.GetPhysicsParent().instanceId;
        var count = simulate(hitbox.position, velocity, Fix.One, hitbox.GetBody().airDrag, hitbox.radius);
        skipped = 0;
        return count;
    }

    private static Fix colliderRadius(GameObject item) {
        var circle = item.GetComponent<DPhysicsCircle>();
        if (circle != null) return circle.radius;
        var box = item.GetComponent<DPhysicsBox>();
        if (box == null) return Fix.Zero;
        var extents = box.GetStartExtents();
        return Fix.Min(extents.x, extents.y);
    }

    private static Fix scaleRatio(BoplBody item) {
        var projectileScale = Round.projectileScale;
        var circle = item.GetComponent<DPhysicsCircle>();
        if (projectileScale == 1.0 || circle == null || circle.Scale == Fix.Zero) return Fix.One;
        var scaled = Fix.Min(Fix.Max(circle.Scale * (Fix)projectileScale, circle.MinScale), circle.MaxScale);
        return scaled / circle.Scale;
    }

    private static int simulate(Vec2 position, Vec2 velocity, Fix gravityScale, Fix drag, Fix radius) {
        var step = GameTime.FixedTimeStep;
        var gravity = new Vec2(Fix.Zero, step * DetPhysics.Get().gravityAccel * gravityScale);
        var water = SceneBounds.WaterHeight;
        var count = 0;
        points[count++] = (Vector3)position;
        ignored.Clear();
        touching(position, radius, ignored);
        for (var i = 0; i < maxSteps; i++) {
            if (turn > Fix.Zero) velocity = steered(velocity);
            velocity = (velocity + gravity) * drag;
            var move = step * velocity;
            var length = Vec2.Magnitude(move);
            if (length > Fix.Zero) {
                Fix distance;
                var direction = move / length;
                if (sweep(position, direction, length, radius, out distance)) {
                    points[count++] = (Vector3)(position + distance * direction);
                    break;
                }
            }
            position = position + move;
            points[count++] = (Vector3)position;
            if (ignored.Count > 0) {
                touched.Clear();
                touching(position, radius, touched);
                ignored.IntersectWith(touched);
            }
            if (overlaps(position, radius)) break;
            if (position.y < water || position.y > SceneBounds.BlastZone_YMax || position.x < SceneBounds.BlastZone_XMin || position.x > SceneBounds.BlastZone_XMax) break;
        }
        return count;
    }

    private static Vec2 steered(Vec2 velocity) {
        var speed = Vec2.Magnitude(velocity);
        if (speed <= Fix.Zero) return velocity;
        var direction = velocity / speed;
        if (Vec2.Dot(direction, steer) >= Fix.Cos(turn)) return steer * speed;
        var rotation = new Vec2(Vec2.Cross(direction, steer) > Fix.Zero ? turn : -turn);
        return Vec2.ComplexMul(rotation, direction) * speed;
    }

    private static bool sweep(Vec2 origin, Vec2 direction, Fix length, Fix radius, out Fix distance) {
        var found = wallHit(origin, direction, length, out distance);
        if (radius <= Fix.Zero) return found;
        var side = new Vec2(-direction.y, direction.x) * radius;
        Fix other;
        if (wallHit(origin + side, direction, distance, out other)) {
            found = true;
            distance = other;
        }
        if (wallHit(origin - side, direction, distance, out other)) {
            found = true;
            distance = other;
        }
        if (wallHit(origin, direction, distance + radius, out other) && other > radius) {
            found = true;
            distance = other - radius;
        }
        return found;
    }

    private static bool overlaps(Vec2 position, Fix radius) {
        return touching(position, radius, null);
    }

    private static bool skip(int id) {
        return id == skipped || ignored.Contains(id);
    }

    private static bool touching(Vec2 position, Fix radius, HashSet<int> found) {
        if (radius <= Fix.Zero) return false;
        var any = false;
        var physics = DetPhysics.Get();
        var wall = LayerMask.NameToLayer("wall");
        var shape = new Circle();
        shape.center = position;
        shape.radius = radius;
        shape.layer = wall;
        var rects = physics.roundedRects;
        for (var i = 0; i < rects.Length; i++) {
            var id = rects.physicsParents[i].instanceId;
            if (rects.colliders[i].layer != wall || id == skipped || (found == null && ignored.Contains(id)) || !DetPhysics.IsActive(rects.physicsParents[i]) || !PhysTools.CollisionTest(shape, rects.colliders[i])) continue;
            if (found == null) return true;
            found.Add(id);
            any = true;
        }
        var circles = physics.circles;
        for (var i = 0; i < circles.Length; i++) {
            var id = circles.physicsParents[i].instanceId;
            if (circles.colliders[i].layer != wall || id == skipped || (found == null && ignored.Contains(id)) || !DetPhysics.IsActive(circles.physicsParents[i]) || !PhysTools.CollisionTest(shape, circles.colliders[i])) continue;
            if (found == null) return true;
            found.Add(id);
            any = true;
        }
        var boxes = physics.boxes;
        for (var i = 0; i < boxes.Length; i++) {
            var id = boxes.physicsParents[i].instanceId;
            if (boxes.colliders[i].layer != wall || id == skipped || (found == null && ignored.Contains(id)) || !DetPhysics.IsActive(boxes.physicsParents[i]) || !PhysTools.CollisionTest(shape, boxes.colliders[i])) continue;
            if (found == null) return true;
            found.Add(id);
            any = true;
        }
        return any;
    }

    private static bool wallHit(Vec2 origin, Vec2 direction, Fix length, out Fix distance) {
        var physics = DetPhysics.Get();
        var wall = LayerMask.NameToLayer("wall");
        var found = false;
        distance = length;
        var rects = physics.roundedRects;
        for (var i = 0; i < rects.Length; i++) {
            if (rects.colliders[i].layer != wall || skip(rects.physicsParents[i].instanceId) || !DetPhysics.IsActive(rects.physicsParents[i])) continue;
            Fix near;
            Fix far;
            if (Raycast.RayCastRoundedRect(origin, direction, rects.colliders[i], out near, out far)) found |= closer(near, ref distance);
        }
        var circles = physics.circles;
        for (var i = 0; i < circles.Length; i++) {
            if (circles.colliders[i].layer != wall || skip(circles.physicsParents[i].instanceId) || !DetPhysics.IsActive(circles.physicsParents[i])) continue;
            var near = (Fix)1000000L;
            var far = (Fix)2000000L;
            if (Raycast.RayCastCircle(origin, direction, circles.colliders[i], ref near, ref far)) found |= closer(near, ref distance);
        }
        var boxes = physics.boxes;
        for (var i = 0; i < boxes.Length; i++) {
            if (boxes.colliders[i].layer != wall || skip(boxes.physicsParents[i].instanceId) || !DetPhysics.IsActive(boxes.physicsParents[i])) continue;
            var near = (Fix)1000000L;
            var far = (Fix)2000000L;
            if (Raycast.RayCastBox(origin, direction, boxes.colliders[i], ref near, ref far)) found |= closer(near, ref distance);
        }
        return found;
    }

    private static bool closer(Fix near, ref Fix distance) {
        if (near < Fix.Zero || near > distance) return false;
        distance = near;
        return true;
    }
}

[HarmonyPatch(typeof(BowTransform), nameof(BowTransform.OnEnterAbility))]
public static class BowTrajectoryPatch {
    [HarmonyPostfix]
    private static void postfix(BowTransform __instance) {
        TrajectoryLine.attach(__instance, __instance, null, null);
    }
}

[HarmonyPatch(typeof(ThrowItem2), nameof(ThrowItem2.OnEnterAbility))]
public static class ThrowTrajectoryPatch {
    [HarmonyPostfix]
    private static void postfix(ThrowItem2 __instance) {
        TrajectoryLine.attach(__instance, null, __instance, null);
    }
}

[HarmonyPatch(typeof(MachoThrow2), nameof(MachoThrow2.OnEnterAbility))]
public static class BoulderTrajectoryPatch {
    [HarmonyPostfix]
    private static void postfix(MachoThrow2 __instance) {
        TrajectoryLine.attach(__instance, null, null, null, __instance);
    }
}

[HarmonyPatch(typeof(SparkShot), nameof(SparkShot.UpdateSim))]
public static class SteeredMissilePatch {
    [HarmonyPostfix]
    private static void postfix(SparkShot __instance, Missile ___missile) {
        if (___missile == null) return;
        var line = ___missile.GetComponent<TrajectoryLine>();
        if (line != null && line.spark != __instance) line.spark = __instance;
    }
}

[HarmonyPatch(typeof(Missile), nameof(Missile.Init))]
public static class MissileTrajectoryPatch {
    [HarmonyPostfix]
    private static void postfix(Missile __instance) {
        TrajectoryLine.attach(__instance, null, null, __instance);
    }
}
