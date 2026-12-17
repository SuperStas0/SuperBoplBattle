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
    private const float boundMargin = 0.1f;
    private const float unbounded = 10000f;
    private const int rectShape = 0;
    private const int circleShape = 1;
    private const int boxShape = 2;

    private struct Wall {
        public int shape;
        public int index;
        public int id;
        public float minX;
        public float maxX;
        public float minY;
        public float maxY;
    }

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
    private static readonly List<Wall> walls = new List<Wall>();
    private static readonly List<BlackHole> known = new List<BlackHole>();
    private static readonly List<BlackHole> holes = new List<BlackHole>();
    private static readonly Fix backOff = (Fix)0.02f;
    private static int wallLayer = -1;
    private static bool bounces;
    private static Fix bounciness;
    private static Fix staticFriction;
    private static Fix dynamicFriction;
    private static int stepLimit = maxSteps;
    private static bool fullPull;
    private static int hitShape;
    private static int hitIndex;
    private static float segmentMinX;
    private static float segmentMaxX;
    private static float segmentMinY;
    private static float segmentMaxY;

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
        bounces = true;
        bounciness = item.bounciness;
        staticFriction = item.friction;
        dynamicFriction = item.dynamicFriction;
        if (grenade.selfDestructDelay > Fix.Zero) stepLimit = Mathf.CeilToInt((float)(grenade.selfDestructDelay / GameTime.FixedTimeStep));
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
        fullPull = true;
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
        var limit = Mathf.Min(stepLimit, maxSteps);
        var count = 0;
        points[count++] = (Vector3)position;
        collect();
        ignored.Clear();
        bound(position, position, radius);
        touching(position, radius, ignored);
        for (var i = 0; i < limit; i++) {
            if (turn > Fix.Zero) velocity = steered(velocity);
            var eaten = false;
            var attraction = holes.Count > 0 ? pull(position, radius, out eaten) : Vec2.zero;
            if (eaten) break;
            velocity = (velocity + gravity + step * attraction) * drag;
            var move = step * velocity;
            var length = Vec2.Magnitude(move);
            bound(position, position + move, radius);
            if (length > Fix.Zero) {
                Fix distance;
                var direction = move / length;
                if (sweep(position, direction, length, radius, out distance)) {
                    position = position + distance * direction;
                    points[count++] = (Vector3)position;
                    if (!bounces) break;
                    var surface = normal(position);
                    velocity = bounced(velocity, surface);
                    position = position + surface * backOff;
                    continue;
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
        bounces = false;
        fullPull = false;
        stepLimit = maxSteps;
        return count;
    }

    public static void track(BlackHole hole) {
        known.RemoveAll(item => item == null || item.IsDestroyed);
        if (!known.Contains(hole)) known.Add(hole);
    }

    private static void collect() {
        var physics = DetPhysics.Get();
        if (wallLayer < 0) wallLayer = LayerMask.NameToLayer("wall");
        walls.Clear();
        var rects = physics.roundedRects;
        for (var i = 0; i < rects.Length; i++) {
            if (rects.colliders[i].layer != wallLayer || rects.physicsParents[i].instanceId == skipped || !DetPhysics.IsActive(rects.physicsParents[i])) continue;
            var box = rects.colliders[i].box;
            add(rectShape, i, rects.physicsParents[i].instanceId, box.center, box.right, box.up, box.inverseExtents, (float)rects.colliders[i].radius);
        }
        var circles = physics.circles;
        for (var i = 0; i < circles.Length; i++) {
            if (circles.colliders[i].layer != wallLayer || circles.physicsParents[i].instanceId == skipped || !DetPhysics.IsActive(circles.physicsParents[i])) continue;
            var size = (float)circles.colliders[i].radius;
            add(circleShape, i, circles.physicsParents[i].instanceId, circles.colliders[i].center, size, size);
        }
        var boxes = physics.boxes;
        for (var i = 0; i < boxes.Length; i++) {
            if (boxes.colliders[i].layer != wallLayer || boxes.physicsParents[i].instanceId == skipped || !DetPhysics.IsActive(boxes.physicsParents[i])) continue;
            var box = boxes.colliders[i];
            add(boxShape, i, boxes.physicsParents[i].instanceId, box.center, box.right, box.up, box.inverseExtents, 0f);
        }
        holes.Clear();
        foreach (var hole in known) {
            if (hole != null && !hole.IsDestroyed && hole.isActiveAndEnabled && hole.dCircle != null) holes.Add(hole);
        }
    }

    private static void add(int shape, int index, int id, Vec2 center, Vec2 right, Vec2 up, Vec2 inverse, float rounding) {
        var width = (float)inverse.x > 0f ? 1f / (float)inverse.x : unbounded;
        var height = (float)inverse.y > 0f ? 1f / (float)inverse.y : unbounded;
        var halfX = Mathf.Abs((float)right.x) * width + Mathf.Abs((float)up.x) * height + rounding;
        var halfY = Mathf.Abs((float)right.y) * width + Mathf.Abs((float)up.y) * height + rounding;
        add(shape, index, id, center, halfX, halfY);
    }

    private static void add(int shape, int index, int id, Vec2 center, float halfX, float halfY) {
        var item = new Wall();
        item.shape = shape;
        item.index = index;
        item.id = id;
        item.minX = (float)center.x - halfX - boundMargin;
        item.maxX = (float)center.x + halfX + boundMargin;
        item.minY = (float)center.y - halfY - boundMargin;
        item.maxY = (float)center.y + halfY + boundMargin;
        walls.Add(item);
    }

    private static void bound(Vec2 from, Vec2 to, Fix radius) {
        var pad = (float)radius + boundMargin;
        segmentMinX = Mathf.Min((float)from.x, (float)to.x) - pad;
        segmentMaxX = Mathf.Max((float)from.x, (float)to.x) + pad;
        segmentMinY = Mathf.Min((float)from.y, (float)to.y) - pad;
        segmentMaxY = Mathf.Max((float)from.y, (float)to.y) + pad;
    }

    private static bool inBounds(Wall item) {
        return item.maxX >= segmentMinX && item.minX <= segmentMaxX && item.maxY >= segmentMinY && item.minY <= segmentMaxY;
    }

    private static Vec2 pull(Vec2 position, Fix radius, out bool eaten) {
        var total = Vec2.zero;
        eaten = false;
        foreach (var hole in holes) {
            var circle = hole.dCircle;
            var offset = circle.position - position;
            var distance = Vec2.Magnitude(offset);
            if (distance == Fix.Zero) continue;
            if (distance < circle.radius + radius) eaten = true;
            if (!fullPull && distance >= circle.radius * hole.influenceRadiusMultiplier) continue;
            var cube = distance * distance * distance;
            if (cube == Fix.Zero) continue;
            total = total + offset * (hole.G * hole.GetMass()) / cube;
        }
        return total;
    }

    private static Vec2 normal(Vec2 position) {
        var physics = DetPhysics.Get();
        if (hitShape == rectShape) return PhysTools.NormalAtPoint(position, physics.roundedRects.colliders[hitIndex]);
        if (hitShape == circleShape) return PhysTools.NormalAtPoint(position, physics.circles.colliders[hitIndex]);
        return PhysTools.NormalAtPoint(position, physics.boxes.colliders[hitIndex]);
    }

    private static PhysicsBody wallBody() {
        var physics = DetPhysics.Get();
        if (hitShape == rectShape) return physics.roundedRects.physicsBodies[hitIndex];
        if (hitShape == circleShape) return physics.circles.physicsBodies[hitIndex];
        return physics.boxes.physicsBodies[hitIndex];
    }

    private static Vec2 bounced(Vec2 velocity, Vec2 surface) {
        var into = Vec2.Dot(velocity, surface);
        if (into >= Fix.Zero) return velocity;
        var wall = wallBody();
        var impulse = -(Fix.One + Fix.Max(bounciness, wall.bounciness)) * into;
        velocity = velocity + surface * impulse;
        var tangent = new Vec2(-surface.y, surface.x);
        var slide = Vec2.Dot(velocity, tangent);
        if (Fix.Abs(slide) < impulse * Fix.Max(staticFriction, wall.staticFriction)) return velocity - tangent * slide;
        return velocity - tangent * ((Fix)Fix.Sign(slide) * impulse * Fix.Max(dynamicFriction, wall.dynamicFriction));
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
        var shape = hitShape;
        var index = hitIndex;
        if (wallHit(origin, direction, distance + radius, out other) && other > radius) {
            found = true;
            distance = other - radius;
        }
        else {
            hitShape = shape;
            hitIndex = index;
        }
        return found;
    }

    private static bool overlaps(Vec2 position, Fix radius) {
        return touching(position, radius, null);
    }

    private static bool touching(Vec2 position, Fix radius, HashSet<int> found) {
        if (radius <= Fix.Zero) return false;
        var any = false;
        var physics = DetPhysics.Get();
        var shape = new Circle();
        shape.center = position;
        shape.radius = radius;
        shape.layer = wallLayer;
        foreach (var item in walls) {
            if (!inBounds(item) || (found == null && ignored.Contains(item.id)) || !overlap(item, shape, physics)) continue;
            if (found == null) return true;
            found.Add(item.id);
            any = true;
        }
        return any;
    }

    private static bool overlap(Wall item, Circle shape, DetPhysics physics) {
        if (item.shape == rectShape) return PhysTools.CollisionTest(shape, physics.roundedRects.colliders[item.index]);
        if (item.shape == circleShape) return PhysTools.CollisionTest(shape, physics.circles.colliders[item.index]);
        return PhysTools.CollisionTest(shape, physics.boxes.colliders[item.index]);
    }

    private static bool wallHit(Vec2 origin, Vec2 direction, Fix length, out Fix distance) {
        var physics = DetPhysics.Get();
        var found = false;
        distance = length;
        foreach (var item in walls) {
            if (!inBounds(item) || ignored.Contains(item.id)) continue;
            Fix near;
            if (!cast(item, origin, direction, physics, out near) || !closer(near, ref distance)) continue;
            found = true;
            hitShape = item.shape;
            hitIndex = item.index;
        }
        return found;
    }

    private static bool cast(Wall item, Vec2 origin, Vec2 direction, DetPhysics physics, out Fix near) {
        Fix far;
        if (item.shape == rectShape) return Raycast.RayCastRoundedRect(origin, direction, physics.roundedRects.colliders[item.index], out near, out far);
        near = (Fix)1000000L;
        far = (Fix)2000000L;
        if (item.shape == circleShape) return Raycast.RayCastCircle(origin, direction, physics.circles.colliders[item.index], ref near, ref far);
        return Raycast.RayCastBox(origin, direction, physics.boxes.colliders[item.index], ref near, ref far);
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

[HarmonyPatch(typeof(BlackHole), nameof(BlackHole.Init))]
public static class TrajectoryHolePatch {
    [HarmonyPostfix]
    private static void postfix(BlackHole __instance) {
        TrajectoryLine.track(__instance);
    }
}
