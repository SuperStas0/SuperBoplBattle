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
    private static readonly Vector3[] points = new Vector3[maxSteps + 1];
    private static Material material;

    public BowTransform bow;
    public ThrowItem2 thrower;
    public Missile missile;
    private LineRenderer line;

    public static void attach(MonoBehaviour owner, BowTransform bowPart, ThrowItem2 throwPart, Missile missilePart) {
        if (owner.GetComponentInParent<TrajectoryLine>(true) != null || owner.GetComponentInChildren<TrajectoryLine>(true) != null) return;
        var item = owner.gameObject.AddComponent<TrajectoryLine>();
        item.bow = bowPart;
        item.thrower = throwPart;
        item.missile = missilePart;
    }

    private void LateUpdate() {
        var count = 0;
        Player player = null;
        if (Features.displayTrajectories.Value && DetPhysics.Get() != null) {
            if (bow != null) count = bowPath(out player);
            else if (thrower != null) count = throwPath(out player);
            else if (missile != null) count = missilePath(out player);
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
        var velocity = Vec2.Normalized(heading.up) * (Fix)(long)missileSpeed;
        return simulate(body.position, velocity, Fix.Zero, Fix.One, colliderRadius(missile.gameObject));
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
        for (var i = 0; i < maxSteps; i++) {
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
            if (overlaps(position, radius)) break;
            if (position.y < water || position.y > SceneBounds.BlastZone_YMax || position.x < SceneBounds.BlastZone_XMin || position.x > SceneBounds.BlastZone_XMax) break;
        }
        return count;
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
        if (radius <= Fix.Zero) return false;
        var physics = DetPhysics.Get();
        var wall = LayerMask.NameToLayer("wall");
        var shape = new Circle();
        shape.center = position;
        shape.radius = radius;
        shape.layer = wall;
        var rects = physics.roundedRects;
        for (var i = 0; i < rects.Length; i++) {
            if (rects.colliders[i].layer == wall && DetPhysics.IsActive(rects.physicsParents[i]) && PhysTools.CollisionTest(shape, rects.colliders[i])) return true;
        }
        var circles = physics.circles;
        for (var i = 0; i < circles.Length; i++) {
            if (circles.colliders[i].layer == wall && DetPhysics.IsActive(circles.physicsParents[i]) && PhysTools.CollisionTest(shape, circles.colliders[i])) return true;
        }
        var boxes = physics.boxes;
        for (var i = 0; i < boxes.Length; i++) {
            if (boxes.colliders[i].layer == wall && DetPhysics.IsActive(boxes.physicsParents[i]) && PhysTools.CollisionTest(shape, boxes.colliders[i])) return true;
        }
        return false;
    }

    private static bool wallHit(Vec2 origin, Vec2 direction, Fix length, out Fix distance) {
        var physics = DetPhysics.Get();
        var wall = LayerMask.NameToLayer("wall");
        var found = false;
        distance = length;
        var rects = physics.roundedRects;
        for (var i = 0; i < rects.Length; i++) {
            if (rects.colliders[i].layer != wall || !DetPhysics.IsActive(rects.physicsParents[i])) continue;
            Fix near;
            Fix far;
            if (Raycast.RayCastRoundedRect(origin, direction, rects.colliders[i], out near, out far)) found |= closer(near, ref distance);
        }
        var circles = physics.circles;
        for (var i = 0; i < circles.Length; i++) {
            if (circles.colliders[i].layer != wall || !DetPhysics.IsActive(circles.physicsParents[i])) continue;
            var near = (Fix)1000000L;
            var far = (Fix)2000000L;
            if (Raycast.RayCastCircle(origin, direction, circles.colliders[i], ref near, ref far)) found |= closer(near, ref distance);
        }
        var boxes = physics.boxes;
        for (var i = 0; i < boxes.Length; i++) {
            if (boxes.colliders[i].layer != wall || !DetPhysics.IsActive(boxes.physicsParents[i])) continue;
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

[HarmonyPatch(typeof(Missile), nameof(Missile.Init))]
public static class MissileTrajectoryPatch {
    [HarmonyPostfix]
    private static void postfix(Missile __instance) {
        TrajectoryLine.attach(__instance, null, null, __instance);
    }
}
