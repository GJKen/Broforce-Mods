using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace EnemyAIEnhancement
{
    // CR666-only terrain decisions. Never changes shared death or gravity physics.
    internal static class CR666Terrain
    {
        internal static string JumpRejection;

        private static bool RejectJump(string reason)
        { JumpRejection = reason; return false; }
        internal static bool Active(DolphLundrenSoldier body)
        {
            DolfLundgrenAI ai = body == null ? null : body.GetComponent<DolfLundgrenAI>();
            return BossController.Applicable(body) && BossController.Matching(body, false) && ai.enabled &&
                !GameModeController.IsLevelFinished() &&
                !(bool)AccessTools.Field(typeof(DolphLundrenSoldier), "searchingAnimation").GetValue(body) &&
                (float)AccessTools.Field(typeof(DolphLundrenSoldier), "reviveTime").GetValue(body) <= 0f &&
                (Plugin.Settings.Has(body, Enhancement.Attack) || Plugin.Settings.Has(body, Enhancement.Pursuit) ||
                Plugin.Settings.Has(body, Enhancement.Evasion));
        }

        private static bool Removed(Collider collider, ICollection<Collider> removed)
        {
            if (collider.gameObject.layer == LayerMask.NameToLayer("IndestructibleGround") || removed == null) return false;
            Block block = collider.GetComponentInParent<Block>();
            foreach (Collider hit in removed)
                if (hit == collider || block != null && hit.GetComponentInParent<Block>() == block) return true;
            return false;
        }

        private static bool Floor(DolphLundrenSoldier body, Vector3 point, float depth,
            ICollection<Collider> removed, out Vector3 floor)
        {
            floor = point;
            if (point.x - body.width < 0f || point.x + body.width > Map.Width * 16f || point.y <= 0f) return false;
            float highest = float.NegativeInfinity, lowest = float.PositiveInfinity;
            for (int side = -1; side <= 1; side++)
            {
                float top = float.NegativeInfinity;
                foreach (RaycastHit hit in Physics.RaycastAll(point + new Vector3(side * body.width, 2f, 0f),
                    Vector3.down, depth + 2f, Map.groundLayer))
                {
                    if (hit.collider.transform.IsChildOf(body.transform) || Removed(hit.collider, removed) || hit.normal.y < 0.5f) continue;
                    // Moving/damageable large objects are not reliable terrain foundations.
                    if (hit.collider.GetComponentInParent<Block>() == null &&
                        hit.collider.gameObject.layer != LayerMask.NameToLayer("IndestructibleGround")) continue;
                    top = Mathf.Max(top, hit.point.y);
                }
                if (top <= 0f) return false;
                highest = Mathf.Max(highest, top); lowest = Mathf.Min(lowest, top);
            }
            floor.y = highest;
            return highest - lowest <= 4f;
        }

        internal static bool BlastSupport(DolphLundrenSoldier body, Vector3 feet, Vector3 center, float radius)
        {
            Collider[] removed = Physics.OverlapSphere(center, radius, Map.groundAndDamageableObjects);
            Vector3 floor;
            // Exclude whole affected colliders, including the rest of a selected block.
            // Assume destructible blocks are removed even if their current health can absorb one hit.
            return Floor(body, feet, 20f, removed, out floor) && PreservesHeight(feet.y, floor.y);
        }

        internal static bool PreservesHeight(float original, float remaining)
        { return remaining >= original - 2f; }

        internal static bool Landing(DolphLundrenSoldier body, Vector3 feet)
        {
            if (!CR666Tactics.Supported(body, feet) || CR666Tactics.Margin(body, feet) < 24f)
                return RejectJump("landing support or 24px margin missing");
            // LandGround suppresses terrain damage if it would lower the checked support.
            // The jump and native landing impact against units remain available.
            return true;
        }

        internal static bool HighGround(DolfLundgrenAI ai, int column, out GridPoint target, out Vector3 landing)
        {
            DolphLundrenSoldier body = ai.GetComponent<DolphLundrenSoldier>();
            return HighGroundFrom(ai, column, new Vector3(body.X, body.Y, 0f), out target, out landing);
        }

        internal static bool HighGroundFrom(DolfLundgrenAI ai, int column, Vector3 start, out GridPoint target, out Vector3 landing)
        {
            if (!HighSurfaceFrom(ai, column, start, out target, out landing)) return false;
            return JumpFrom(ai, target, true, 0f, true, start, out landing);
        }

        internal static bool HighSurfaceFrom(DolfLundgrenAI ai, int column, Vector3 start, out GridPoint target, out Vector3 landing)
        {
            DolphLundrenSoldier body = ai.GetComponent<DolphLundrenSoldier>();
            target = null;
            Vector3 probe = new Vector3(CR666Tactics.TargetX(ai, column), start.y + 128f, 0f);
            if (!Floor(body, probe, 112f, null, out landing) || landing.y < start.y + 16f)
                return RejectJump("no elevated supported surface");
            if (!Landing(body, landing)) return false;
            // UseSpecial2 stops forcing upward velocity at this row. Momentum carries
            // the body higher, so the entire arc still needs a ceiling/route check.
            target = new GridPoint(column, Map.GetRow(landing.y));
            return true;
        }

        internal static bool Jump(DolfLundgrenAI ai, GridPoint target, bool super, float hold, out Vector3 landing)
        { return JumpRoute(ai, target, super, hold, false, out landing); }

        internal static bool JumpRoute(DolfLundgrenAI ai, GridPoint target, bool super, float hold, bool riseFirst, out Vector3 landing)
        {
            DolphLundrenSoldier body = ai.GetComponent<DolphLundrenSoldier>();
            return JumpFrom(ai, target, super, hold, riseFirst, new Vector3(body.X, body.Y, 0f), out landing);
        }

        internal static bool JumpFrom(DolfLundgrenAI ai, GridPoint target, bool super, float hold, bool riseFirst, Vector3 start, out Vector3 landing)
        {
            DolphLundrenSoldier body = ai.GetComponent<DolphLundrenSoldier>();
            landing = start;
            if (target == null) target = new GridPoint(body.collumn + (body.transform.localScale.x > 0f ? 2 : -2), body.row);
            RaycastHit support;
            if ((!CR666Tactics.Supported(body, start) && (!body.IsOnGround() ||
                !Physics.Raycast(start + Vector3.up * 6f, Vector3.down, out support, 14f, Map.groundLayer) ||
                support.normal.y < 0.5f)) || body.IsInQuicksand() || FluidController.IsSubmerged(body))
                return RejectJump("launch unsupported, submerged or in quicksand");
            // Bouncy floors and moving parents add a native impulse that this planner cannot predict.
            Block standing = (Block)AccessTools.Field(typeof(TestVanDammeAnim), "blockCurrentlyStandingOn").GetValue(body);
            Vector3 parentMotion = (Vector3)AccessTools.Field(typeof(TestVanDammeAnim), "parentedDiff").GetValue(body);
            if (standing != null && standing.IsBouncy || parentMotion.sqrMagnitude > 0.01f)
                return RejectJump("unmodelled moving or bouncy launch support");
            return FlightFrom(ai, target, super, hold, riseFirst, start, false, out landing);
        }

        internal static bool RemainingJump(DolfLundgrenAI ai, GridPoint target, bool riseFirst, out Vector3 landing)
        {
            DolphLundrenSoldier body = ai.GetComponent<DolphLundrenSoldier>();
            return FlightFrom(ai, target, true, 0f, riseFirst, new Vector3(body.X, body.Y, 0f), true, out landing);
        }

        private static bool FlightFrom(DolfLundgrenAI ai, GridPoint target, bool super, float hold, bool riseFirst,
            Vector3 start, bool airborne, out Vector3 landing)
        {
            DolphLundrenSoldier body = ai.GetComponent<DolphLundrenSoldier>();
            Vector3 point = start; landing = start; JumpRejection = null;
            float targetX = CR666Tactics.TargetX(ai, target.collumn);
            float apex = Map.GetBlocksY(target.row);
            float velocity = airborne ? body.yI : super ? 440f : body.jumpForce;
            float jumpHold = Mathf.Min(hold, (float)AccessTools.Field(typeof(TestVanDammeAnim), "JUMP_TIME").GetValue(body));
            float speed = body.speed * MovementSpeedController.Multiplier(body);
            // Segment uses the body's current position to recover the hull offset.
            Bounds shape = new Bounds(new Vector3(body.X, body.Y + 15f, 0f), new Vector3(body.width * 2f, 24f, 2f));
            bool ascent = !airborne || !(bool)AccessTools.Field(typeof(DolfLundgrenAI), "hasReachApex").GetValue(ai);
            float lateralSpeed = riseFirst ? (airborne ? Mathf.Abs(body.xI) : 0f) : speed;
            const float step = 0.025f;
            for (float time = step; time <= 3f; time += step)
            {
                if (super && point.y >= apex) ascent = false;
                if (super && ascent) velocity = 440f;
                else if (!super && time <= jumpHold) velocity = body.jumpForce;
                else velocity -= 1100f * step;
                Vector3 next = point;
                // Input stops at the queued column. Reserve residual horizontal blast in the route.
                // A wall beside the launch point blocks an immediate diagonal jump.
                // Start steering only above the lip, allowing for native acceleration.
                if (riseFirst && !ascent)
                    lateralSpeed = Mathf.Min(speed, Mathf.Max(25f, lateralSpeed) + 2f * speed * step);
                next.x = Mathf.MoveTowards(point.x, targetX, lateralSpeed * step) + body.xIBlast * step;
                next.y += velocity * step;
                if (next.y + 28f >= Map.Height * 16f || next.y <= 0f) return RejectJump("jump exits map bounds");
                if (velocity < 0f)
                {
                    Vector3 floor;
                    Vector3 probe = new Vector3(next.x, point.y, 0f);
                    if (Floor(body, probe, point.y - next.y + 2f, null, out floor) && floor.y >= next.y)
                    {
                        if (riseFirst && (Mathf.Abs(floor.y - apex) > 2f || Mathf.Abs(floor.x - targetX) > 4f))
                            return RejectJump("high bank landing not reached");
                        if (!airborne && time < 0.1f || !BossController.Segment(body, point, floor + Vector3.up, shape))
                            return RejectJump("landing approach obstructed or jump has no flight");
                        if (!Landing(body, floor)) return false;
                        // The steering stop has a four-pixel dead zone and native
                        // velocity can carry the body beyond the sampled center.
                        float direction = targetX < start.x ? -1f : 1f;
                        Vector3 beyond = floor + Vector3.right * direction * Mathf.Min(12f, speed * 0.05f + 4f);
                        if (!Landing(body, beyond)) return false;
                        if (!BossController.Segment(body, floor + Vector3.up, beyond + Vector3.up, shape))
                            return RejectJump("landing overrun obstructed");
                        landing = floor; return true;
                    }
                }
                if (!BossController.Segment(body, point, next, shape)) return RejectJump("ceiling or wall obstructs jump arc");
                point = next;
            }
            return RejectJump("no supported landing within flight budget");
        }

        internal static void Cancel(DolfLundgrenAI ai)
        {
            AccessTools.Field(typeof(DolfLundgrenAI), "superJumping").SetValue(ai, false);
            AccessTools.Field(typeof(DolfLundgrenAI), "jumpHeldTime").SetValue(ai, 0f);
            AccessTools.Field(typeof(DolfLundgrenAI), "jumpChargeCounter").SetValue(ai, 0.4f);
            ai.ClearActionQueue(true);
            DolphLundrenSoldier body = ai.GetComponent<DolphLundrenSoldier>();
            BossObservation previous;
            if (BossController.Observations.TryGetValue(body, out previous) && previous.CR666 != null)
                previous.CR666.HasLanding = false;
            if (!CR666Tactics.Retreat(ai))
            {
                BossObservation memory = BossController.Observe(body);
                ai.AddAction(Plugin.Settings.Has(body, Enhancement.Attack) && memory != null && memory.Visible ?
                    EnemyActionType.Fire : EnemyActionType.Wait, 0.25f);
            }
        }

        // Replaces only CR666's own SendMessage calls, before native damage takes effect.
        internal static void Crush(Component receiver, string method, object value, SendMessageOptions options, Component actor)
        {
            DolphLundrenSoldier body = actor.GetComponent<DolphLundrenSoldier>();
            if (Active(body))
            {
                Vector3 feet = new Vector3(body.X, body.Y, 0f), original, floor;
                Collider collider = receiver as Collider;
                float depth = body.IsOnGround() ? 20f : 160f;
                if (!Floor(body, feet, depth, null, out original) ||
                    !Floor(body, feet, depth, new[] { collider }, out floor) ||
                    !PreservesHeight(original.y, floor.y)) return;
            }
            receiver.SendMessage(method, value, options);
        }

        internal static IEnumerable<CodeInstruction> GuardCrush(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo send = AccessTools.Method(typeof(Component), "SendMessage", new[] { typeof(string), typeof(object), typeof(SendMessageOptions) }, null);
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.Calls(send))
                {
                    CodeInstruction actor = new CodeInstruction(OpCodes.Ldarg_0, null);
                    actor.labels.AddRange(instruction.labels); instruction.labels.Clear();
                    actor.blocks.AddRange(instruction.blocks); instruction.blocks.Clear();
                    yield return actor;
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = AccessTools.Method(typeof(CR666Terrain), "Crush", null, null);
                }
                yield return instruction;
            }
        }

        private static bool HitAt(Bounds target, Unit unit, Vector3 point, float time, float velocityX, float velocityY)
        {
            Bounds future = target;
            future.center += new Vector3(velocityX * time, velocityY * time, 0f);
            if (!unit.IsOnGround()) future.center += Vector3.down * (550f * time * time);
            return Mathf.Abs(point.x - future.center.x) < future.extents.x &&
                Mathf.Abs(point.y - future.center.y) < future.extents.y;
        }

        private static Unit ShotTarget(DolphLundrenSoldier body, BossObservation memory)
        {
            if (memory.Vehicle != null && memory.Vehicle.playerNum == memory.Player &&
                memory.Vehicle.health > 0 && !memory.Vehicle.invulnerable && memory.Vehicle.gameObject.activeInHierarchy)
                return memory.Vehicle;
            Unit selected = null;
            float nearest = float.MaxValue;
            if (Map.units == null) return null;
            foreach (Unit unit in Map.units)
            {
                if (unit == null || unit == body || unit.playerNum != memory.Player || unit.health <= 0 ||
                    unit.invulnerable || !unit.gameObject.activeInHierarchy) continue;
                float dx = unit.X - memory.Position.x, dy = unit.Y - memory.Position.y;
                float distance = dx * dx + dy * dy;
                if (distance < nearest) { selected = unit; nearest = distance; }
            }
            return selected;
        }

        private static bool ShotWindow(DolphLundrenSoldier body, Vector3 start, float xSpeed, float ySpeed,
            Rocket rocket, float size)
        {
            BossObservation memory;
            if (!Plugin.Settings.Has(body, Enhancement.Attack) ||
                !BossController.Observations.TryGetValue(body, out memory) || memory == null ||
                !memory.Visible || memory.Player < 0 || !GameModeController.DoesPlayerNumDamage(body.playerNum, memory.Player)) return true;
            Unit target = ShotTarget(body, memory);
            if (target == null) return true;

            float direction = Mathf.Sign(xSpeed);
            // Projectile.HitUnits uses half the projectile size vertically. Aim already
            // includes target lead, so project only once from the live unit position.
            Bounds hitZone = new Bounds(new Vector3(target.X, target.Y + target.height * 0.5f + 4f, 0f),
                new Vector3((target.width + size) * 2f, target.height * 2f + size, 2f));
            if (direction * (hitZone.center.x - start.x) < -hitZone.extents.x) return false;

            TestVanDammeAnim character = target as TestVanDammeAnim;
            float velocityX = target.xI + (character == null ? 0f : character.xIBlast + character.xIAttackExtra);
            float velocityY = target.yI;
            if (Mathf.Abs(memory.Velocity.x) > 1f) velocityX = memory.Velocity.x;
            if (Mathf.Abs(memory.Velocity.y) > Mathf.Abs(velocityY)) velocityY = memory.Velocity.y;
            float life = rocket == null ? 1.5f : Mathf.Min(3f, Mathf.Max(0.5f, rocket.life));
            const float step = 0.02f;
            DrunkRocket drunk = rocket as DrunkRocket;
            int samples = drunk == null ? 1 : 48;
            int hits = 0;
            for (int sample = 0; sample < samples; sample++)
            {
                float counter1 = drunk == null ? 0f : (sample % 4) * 2f;
                float counter2 = drunk == null ? 0f : ((sample / 4) % 4) * 2f;
                float counter2M = drunk == null ? 1f : 2f + (sample / 16) * 2.5f;
                Vector3 point = start + new Vector3(xSpeed, ySpeed, 0f) * step;
                float time = step;
                bool hit = HitAt(hitZone, target, point, time, velocityX, velocityY);
                float speed = Mathf.Abs(xSpeed);
                float baseAngle = xSpeed > 0f ? 1.5707964f : -1.5707964f;
                while (!hit && time + step <= life)
                {
                    Vector3 next;
                    if (drunk == null) next = point + new Vector3(xSpeed, ySpeed, 0f) * step;
                    else
                    {
                        float lifeFraction = Mathf.Clamp01((life - time) / life);
                        float amplitude = Mathf.Clamp(0.7f - lifeFraction * lifeFraction * 0.6f, 0f, 1f);
                        counter2 += step * drunk.drunkSpeed;
                        counter1 += (drunk.drunkSpeed * 0.5f + counter2 * 0.4f +
                            Mathf.Sin(counter2 * counter2M) * drunk.drunkSpeed * 2.5f) * step;
                        float angle = baseAngle + Mathf.Sin(counter1) * amplitude * 0.7f;
                        next = point + new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0f) * speed * step;
                        speed += drunk.acceleration * step;
                    }
                    point = next;
                    time += step;
                    float lead = Mathf.Min(time, 0.35f);
                    hit = HitAt(hitZone, target, point, lead, velocityX, velocityY);
                    float targetX = hitZone.center.x + velocityX * lead;
                    if (direction * (point.x - targetX) > hitZone.extents.x) break;
                }
                if (hit) hits++;
            }
            // DrunkRocket chooses its wobble phase at spawn. Keep shots with a
            // plausible native phase window while dropping clear misses.
            return hits * 5 >= samples;
        }

        internal static bool Weapon(DolphLundrenSoldier body, float x, float y, float xSpeed, float ySpeed)
        {
            if (!Active(body) || !BossController.Owns(body)) return true;
            Vector3 start = new Vector3(x, y, 0f), velocity = new Vector3(xSpeed, ySpeed, 0f);
            Rocket rocket = body.projectile as Rocket;
            float range = rocket == null ? 28f : rocket.range;
            float size = Mathf.Max(1f, body.projectile.projectileSize);
            if (!ShotWindow(body, start, xSpeed, ySpeed, rocket, size)) return false;
            int layers = Map.groundLayer | Map.fragileLayer;
            foreach (Collider collider in Physics.OverlapSphere(start, size, layers))
                if (!collider.transform.IsChildOf(body.transform)) return false;
            float distance = 96f; bool collision = false;
            foreach (RaycastHit hit in Physics.SphereCastAll(start, size, velocity.normalized, distance, layers))
                if (!hit.collider.transform.IsChildOf(body.transform) && hit.distance < distance)
                { distance = hit.distance; collision = true; }
            // Native rockets also explode on units. A ground-only ray misses point-blank player hits.
            Ray ray = new Ray(start, velocity.normalized);
            float unitHorizon = Mathf.Min(0.2f, distance / Mathf.Max(1f, Mathf.Abs(xSpeed)));
            if (Map.units != null) foreach (Unit unit in Map.units)
            {
                if (unit == null || unit == body || unit.invulnerable || !unit.gameObject.activeInHierarchy ||
                    !(GameModeController.DoesPlayerNumDamage(body.playerNum, unit.playerNum) ||
                    unit.playerNum < 0 && unit.CatchFriendlyBullets())) continue;
                // Match Map.HitUnits' enlarged vertical hit region, including corpses.
                Bounds bounds = new Bounds(new Vector3(unit.X, unit.Y + unit.height * 0.5f + 4f, 0f),
                    new Vector3(unit.width * 2f, unit.height * 2f, 2f));
                bounds.Expand(size * 2f);
                // A falling or approaching unit can enter the rocket path just after launch.
                Bounds future = bounds;
                TestVanDammeAnim character = unit as TestVanDammeAnim;
                float motionX = unit.xI + (character == null ? 0f : character.xIBlast + character.xIAttackExtra);
                future.center += new Vector3(motionX, unit.yI, 0f) * unitHorizon;
                if (!unit.IsOnGround()) future.center += Vector3.down * (550f * unitHorizon * unitHorizon);
                bounds.Encapsulate(future);
                float hit = 0f;
                if (bounds.Contains(start) || bounds.IntersectRay(ray, out hit) && hit < distance)
                { distance = hit; collision = true; }
            }
            float horizon = Mathf.Min(0.75f, distance / Mathf.Max(1f, Mathf.Abs(xSpeed)));
            return !collision || Explosion(body, start + velocity.normalized * distance, range * 0.5f, horizon);
        }

        internal static bool BlastHitsBody(Bounds body, Vector3 center, float radius)
        { center.z = body.center.z; return body.SqrDistance(center) <= radius * radius; }

        private static bool Explosion(DolphLundrenSoldier body, Vector3 center, float radius)
        { return Explosion(body, center, radius, 0.2f); }

        private static bool Explosion(DolphLundrenSoldier body, Vector3 center, float radius, float horizon)
        {
            Bounds danger = BossController.BodyBounds(body);
            Bounds future = danger;
            future.center += new Vector3(body.xI + body.xIBlast, body.yI, 0f) * horizon;
            danger.Encapsulate(future);
            if (BlastHitsBody(danger, center, radius * 3f)) return false;
            Vector3 feet;
            return Floor(body, new Vector3(body.X, body.Y, 0f), body.IsOnGround() ? 8f : 192f, null, out feet) &&
                BlastSupport(body, feet, center, radius);
        }

        internal static bool Grenade(DolphLundrenSoldier body)
        {
            if (!Active(body) || !BossController.Owns(body)) return true;
            float direction = Mathf.Sign(body.transform.localScale.x);
            Vector3 start = new Vector3(body.X + direction * 18f, body.Y + 22f, 0f);
            // Native toss randomly uses 100..110 horizontal and a 0.5..1.5 multiplier.
            for (float multiplier = 0.5f; multiplier <= 1.5f; multiplier += 0.25f)
                for (int speed = 100; speed <= 110; speed += 10)
                {
                    Vector3 point = start;
                    float life = Mathf.Min(3f, body.specialGrenade.life);
                    for (float time = 0.05f; time <= life; time += 0.05f)
                    {
                        Vector3 next = start + new Vector3(direction * speed * multiplier * time,
                            180f * multiplier * time - 300f * body.specialGrenade.gravityM * time * time, 0f);
                        RaycastHit hit;
                        if (Physics.Linecast(point, next, out hit, Map.groundLayer))
                        {
                            if (!Explosion(body, hit.point, body.specialGrenade.range * 0.5f)) return false;
                            break;
                        }
                        point = next;
                        if (time + 0.05f > life && !Explosion(body, point, body.specialGrenade.range * 0.5f)) return false;
                    }
                }
            return true;
        }

        internal static void Bombardment(DolfLundgrenAI ai)
        {
            DolphLundrenSoldier body = ai.GetComponent<DolphLundrenSoldier>();
            if (!Active(body) || !BossController.Owns(body)) return;
            List<Vector3> points = (List<Vector3>)AccessTools.Field(typeof(DolfLundgrenAI), "bombardmentPositions").GetValue(ai);
            Rocket shell = ProjectileController.instance.shellBombardment as Rocket;
            float radius = shell == null ? 28f : shell.range * 0.5f;
            for (int i = points.Count - 1; i >= 0; i--)
            {
                RaycastHit hit;
                Vector3 start = points[i] + new Vector3(300f, 450f, 0f);
                Vector3 end = points[i] - new Vector3(160f, 240f, 0f);
                if (Physics.Linecast(start, end, out hit, Map.groundLayer) && !Explosion(body, hit.point, radius)) points.RemoveAt(i);
            }
        }

        internal static bool LandGround(MonoBehaviour sender, int damage, DamageType type, float range,
            float x, float y, Collider[] ignore, bool strict)
        {
            DolphLundrenSoldier body = (DolphLundrenSoldier)sender;
            if (Active(body) && !BlastSupport(body, new Vector3(x, y - 16f, 0f), new Vector3(x, y, 0f), range * 0.5f)) return false;
            return MapController.DamageGround(sender, damage, type, range, x, y, ignore, strict);
        }
    }

    [HarmonyPatch(typeof(DolphLundrenSoldier), "Update")]
    internal static class CR666SafeSideCrush
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        { return CR666Terrain.GuardCrush(instructions); }
    }

    [HarmonyPatch(typeof(DolphLundrenSoldier), "MakeLandBlast")]
    internal static class CR666SafeLandingBlast
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo damage = AccessTools.Method(typeof(MapController), "DamageGround", new[] { typeof(MonoBehaviour), typeof(int),
                typeof(DamageType), typeof(float), typeof(float), typeof(float), typeof(Collider[]), typeof(bool) }, null);
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.Calls(damage)) instruction.operand = AccessTools.Method(typeof(CR666Terrain), "LandGround", null, null);
                yield return instruction;
            }
        }
    }

    [HarmonyPatch(typeof(DolphLundrenSoldier), "UseSpecial")]
    internal static class CR666SafeGrenade
    {
        private static bool Prefix(DolphLundrenSoldier __instance) { return CR666Terrain.Grenade(__instance); }
    }

    [HarmonyPatch(typeof(DolfLundgrenAI), "RunBombardment")]
    internal static class CR666SafeBombardment
    {
        private static void Prefix(DolfLundgrenAI __instance) { CR666Terrain.Bombardment(__instance); }
    }
}
