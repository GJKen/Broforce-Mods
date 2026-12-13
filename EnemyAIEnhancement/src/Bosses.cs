using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Networking;
using UnityEngine;

namespace EnemyAIEnhancement
{
    internal sealed class BossObservation
    {
        internal PID Owner;
        internal int Player = -1;
        internal Unit Vehicle;
        internal Vector3 Position, Velocity, Aim, Committed;
        internal float SeenAt = float.NegativeInfinity, TrackedAt = float.NegativeInfinity, NextSense, NextSend, ReceivedAt, NextBombardment;
        internal bool Visible, Npc, HasCommit;
        internal Vector3 Target { get { return HasCommit ? Committed : Aim; } }
    }

    internal static class BossController
    {
        internal static readonly Dictionary<Unit, BossObservation> Observations = new Dictionary<Unit, BossObservation>();
        private static Map currentMap;
        internal static int Selections, Received, Cycles;
        private static object Field(object value, string name) { return AccessTools.Field(value.GetType(), name).GetValue(value); }
        private static float Number(object value, string name) { return Convert.ToSingle(Field(value, name)); }
        private static PID Owner(NetworkObject value) { return value.Owner == PID.TargetServer ? PID.ServerID : value.Owner; }
        internal static bool OwnedBy(Unit body, PID sender) { return sender != null && sender == Owner(body); }
        internal static bool Exact(Unit body)
        {
            if (body == null) return false;
            PolymorphicAI ai = body.GetComponent<PolymorphicAI>();
            if (ai == null) return false;
            Type b = body.GetType(), a = ai.GetType();
            return b == typeof(SatanMiniboss) && a == typeof(SatanMinibossAI) ||
                b == typeof(DolphLundrenSoldier) && a == typeof(DolfLundgrenAI) ||
                b == typeof(TankBig) && a == typeof(MammothTankPolyAI) && ((Tank)body).weapon is TankMassiveGun ||
                b == typeof(Mookopter) && a == typeof(MookopterPolyAI) && ((Tank)body).weapon is TankChaingun ||
                b == typeof(GoliathMech) && a == typeof(GoliathMechAI) ||
                b == typeof(MammothKopter) && a == typeof(MammothKopterAI);
        }
        internal static IEnumerable<Unit> Weapons(Unit body)
        {
            Mech mech = body as Mech;
            if (mech != null)
            {
                if (mech.weapon != null) yield return mech.weapon;
                if (mech.chainGun1 != null && mech.chainGun1.health > 0) yield return mech.chainGun1;
                if (mech.chainGun2 != null && mech.chainGun2.health > 0) yield return mech.chainGun2;
                if (mech.grenadeHatch != null) yield return mech.grenadeHatch;
            }
            Tank tank = body as Tank;
            if (tank != null && tank.weapon != null) yield return tank.weapon;
            MammothKopter mammoth = body as MammothKopter;
            if (mammoth != null && mammoth.mookLauncher != null) yield return mammoth.mookLauncher;
        }
        internal static bool Applicable(Unit body)
        {
            if (!Plugin.Enabled || !Plugin.Settings.Any(body) || body == null || !Exact(body) || Map.Instance == null || !Map.Instance.HasBeenSetup ||
                Map.isEditing || !body.enabled || !body.gameObject.activeInHierarchy || body.health <= 0 || body.playerNum >= 0 ||
                body.IsHero || body.beingControlledByTriggerAction || body.IsIncapacitated()) return false;
            PolymorphicAI ai = body.GetComponent<PolymorphicAI>();
            Mook mook = body as Mook;
            if (mook != null && (Number(mook, "blindTime") > 0f || Number(mook, "stunTime") > 0f)) return false;
            if (!(body is Mook) && Number(body, "stunTime") > 0f) return false;
            foreach (Unit weapon in Weapons(body))
                if (weapon.health <= 0 || weapon.playerNum >= 0 || weapon.beingControlledByTriggerAction) return false;
            return true;
        }
        internal static bool Matching(Unit body, bool local)
        {
            PolymorphicAI ai = body.GetComponent<PolymorphicAI>();
            if (Owner(body) != Owner(ai) || local && (!body.IsMine || !ai.IsMine)) return false;
            foreach (Unit weapon in Weapons(body))
                if (Owner(body) != Owner(weapon) || local && !weapon.IsMine) return false;
            return true;
        }
        internal static bool Owns(Unit body) { return Matching(body, true); }
        internal static bool Sight(Unit body, Vector3 origin, Vector3 point)
        {
            Vector3 delta = point + Vector3.up * 8f - origin;
            foreach (RaycastHit hit in Physics.RaycastAll(origin, delta.normalized, Mathf.Max(0f, delta.magnitude - 4f), Map.groundLayer | Map.fragileLayer))
                if (!hit.collider.transform.IsChildOf(body.transform)) return false;
            return true;
        }
        internal static BossObservation Observe(Unit body)
        {
            if (currentMap != Map.Instance) { Observations.Clear(); KopterController.Reset(); currentMap = Map.Instance; }
            if (!Applicable(body) || !Matching(body, false)) { Observations.Remove(body); return null; }
            BossObservation memory;
            Observations.TryGetValue(body, out memory);
            if (memory != null && memory.Owner != body.Owner) { Observations.Remove(body); memory = null; }
            if (!Owns(body))
            {
                if (memory != null && Time.time - memory.ReceivedAt > 6f) { Observations.Remove(body); return null; }
                return memory;
            }
            if (!body.GetComponent<PolymorphicAI>().enabled) return memory; // Native intro/flame pause: retain the committed point, never sense.
            if (memory == null) { memory = new BossObservation(); memory.Owner = body.Owner; Observations.Add(body, memory); }
            float now = Time.time;
            if (now < memory.NextSense) return memory;
            memory.NextSense = now + (body is Mookopter ? 0.1f : 0.2f) + Plugin.Settings.Value(body, Enhancement.ResponseTime);
            PolymorphicAI ai = body.GetComponent<PolymorphicAI>();
            Vector3 origin = new Vector3(body.X, body.Y + (body is Mookopter ? 0f : body is Mech ? 32f : 20f), 0f);
            bool following = body is Mookopter && Plugin.Settings.Has(body, Enhancement.Pursuit) && Targets.Available(body.playerNum, memory.Player);
            Mookopter kopter = body as Mookopter;
            bool kopterPlayerPriority = kopter != null && (KopterController.HasPilotedTarget(kopter) ||
                KopterController.SerenadeAffects(kopter) || KopterController.HasBandmateRecovery(kopter));
            memory.Npc = !following && !kopterPlayerPriority && Controller.PreferNativeNPC(ai, body, false, Vector2.zero);
            int selected = -1; float best = float.MaxValue; Vector3 point = Vector3.zero;
            Unit selectedVehicle = null;
            if (!memory.Npc) for (int i = 0; i < 4; i++)
            {
                if (!Targets.Available(body.playerNum, i)) continue;
                if (following && i != memory.Player) continue;
                Unit candidateVehicle = kopter == null ? null : KopterController.PilotedVehicle(HeroController.players[i].character);
                Vector3 candidate = candidateVehicle == null ? HeroController.GetPlayerPosition(i) : KopterController.VehiclePoint(candidateVehicle);
                candidate.z = 0f;
                Vector3 delta = candidate + Vector3.up * 8f - origin;
                bool visible = Sight(body, origin, candidate) || body is Mookopter && KopterController.Sees((Mookopter)body, candidate);
                // CR666's native discovery uses a 4000x4000 search, while its
                // generic PolymorphicAI fields remain the infantry defaults.
                // Keep the native wide search for the dedicated boss controller
                // so high platforms and long arenas do not look invisible.
                float rangeX = body is DolphLundrenSoldier ? 4000f : ai.sightRangeX;
                float rangeY = body is DolphLundrenSoldier ? 4000f : ai.sightRangeY;
                if (!following && (Mathf.Abs(delta.x) > rangeX || Mathf.Abs(delta.y) > rangeY || !visible)) continue;
                float score = delta.magnitude * (Plugin.Settings.Has(body, Enhancement.Targeting) && i == memory.Player ? 1f - Plugin.Settings.Value(body, Enhancement.Targeting) : 1f);
                if (score < best) { selected = i; best = score; point = candidate; selectedVehicle = candidateVehicle; }
            }
            // The chassis can sit behind a ledge while its lower gun has a
            // clear horizontal lane. Do not reject that real firing window.
            memory.Visible = selected >= 0 && (Sight(body, origin, point) || body is Mookopter && KopterController.Sees((Mookopter)body, point));
            if (selected >= 0)
            {
                float elapsed = now - memory.TrackedAt;
                float sampleWindow = (body is Mookopter ? 0.1f : 0.2f) + Plugin.Settings.Value(body, Enhancement.ResponseTime) + 0.1f;
                memory.Velocity = selected == memory.Player && selectedVehicle == memory.Vehicle && elapsed >= 0.05f && elapsed <= sampleWindow
                    ? Vector3.ClampMagnitude((point - memory.Position) / elapsed, 120f) : Vector3.zero;
                memory.Player = selected; memory.Vehicle = selectedVehicle; memory.Position = point; memory.TrackedAt = now;
                if (memory.Visible) memory.SeenAt = now;
                // Native CR666 bullets 160, massive gun 600, rockets 90; no projectile parameter changes.
                float speed = body is Mookopter ? 450f : body is DolphLundrenSoldier ? 160f : body is TankBig ? 600f : 90f;
                Vector3 predicted = point + (Plugin.Settings.Has(body, Enhancement.AimPrediction) ? Vector3.ClampMagnitude(memory.Velocity * Mathf.Min(0.35f, best / speed), Plugin.Settings.Value(body, Enhancement.AimPrediction)) : Vector3.zero);
                predicted.x = Mathf.Clamp(predicted.x, 1f, Map.Width * 16f - 1f); predicted.y = Mathf.Clamp(predicted.y, 1f, Map.Height * 16f - 1f);
                memory.Aim = Sight(body, origin, predicted) ? predicted : point; Selections++;
            }
            else
            {
                memory.Vehicle = null; memory.Velocity = Vector3.zero;
                if (memory.Npc || !Plugin.Settings.Has(body, Enhancement.Memory) || memory.Player < 0 || !Targets.Alive(memory.Player) || now - memory.SeenAt > Plugin.Settings.Value(body, Enhancement.Memory))
                    memory.Player = -1;
                memory.Aim = memory.Player < 0 ? new Vector3(body.X, body.Y, 0f) : memory.Position;
            }
            return memory;
        }
        private static void Publish(Unit body, BossObservation memory, bool commit)
        {
            if (Connect.IsOffline || body.Nid.GameObjectID == 0) return;
            if (!commit && Time.time < memory.NextSend) return;
            memory.NextSend = Time.time + 0.2f;
            global::Networking.Networking.RPC<NID, int, Vector3, bool>(PID.TargetOthers, new RpcSignature<NID, int, Vector3, bool>(Receive),
                body.Nid, memory.Npc ? -2 : memory.Player, commit ? memory.Committed : memory.Aim, commit, false);
        }
        [AllowedRPC]
        private static void Receive(NID id, int player, Vector3 aim, bool commit)
        {
            if (Connect.IsOffline || id.Sid != Connect.SessionID || RPCController.CurrentRPC == null) return;
            Unit body = Registry.GetObject(id) as Unit;
            if (body != null && body.Nid == id) Accept(body, RPCController.LastSender, player, aim, commit);
        }
        internal static bool Accept(Unit body, PID sender, int player, Vector3 aim, bool commit)
        {
            if (!Applicable(body) || !Matching(body, false)) { Observations.Remove(body); return false; }
            if (body.IsMine || sender == null || sender != Owner(body) || player < -2 || player > 3 ||
                float.IsNaN(aim.x) || float.IsNaN(aim.y) || float.IsInfinity(aim.x) || float.IsInfinity(aim.y) || aim.z != 0f ||
                aim.x < 0f || aim.y < 0f || aim.x > Map.Width * 16f || aim.y > Map.Height * 16f) return false;
            if (currentMap != Map.Instance) { Observations.Clear(); KopterController.Reset(); currentMap = Map.Instance; }
            BossObservation memory;
            if (!Observations.TryGetValue(body, out memory)) { memory = new BossObservation(); Observations.Add(body, memory); }
            memory.Owner = body.Owner; memory.Player = player < 0 ? -1 : player; memory.Npc = player == -2;
            memory.Aim = aim; memory.ReceivedAt = Time.time;
            if (commit) { memory.Committed = aim; memory.HasCommit = true; if (player >= 0) body.SetTargetPlayerNum(player, aim); }
            Received++; return true;
        }
        internal static void Update(PolymorphicAI ai)
        {
            Unit body = ai.GetComponent<Unit>();
            if (body == null || !Exact(body)) return;
            BossObservation memory = Observe(body);
            BossHealthDisplay.Track(body);
            Mookopter kopter = body as Mookopter;
            if (kopter != null) KopterController.Update(kopter, memory);
            if (memory != null && Owns(body)) Publish(body, memory, false);
        }
        // Check every collidable body/attachment, including disabled physical kopter colliders.
        internal static Bounds BodyBounds(Unit body)
        {
            Bounds bounds = new Bounds(new Vector3(body.X, body.Y + body.height / 2f, 0f), new Vector3(body.width * 2f, body.height, 2f));
            foreach (BoxCollider collider in body.GetComponentsInChildren<BoxCollider>(true))
            {
                if (collider.isTrigger) continue;
                Vector3 scale = collider.transform.lossyScale;
                bounds.Encapsulate(new Bounds(collider.transform.TransformPoint(collider.center), new Vector3(Mathf.Abs(collider.size.x * scale.x), Mathf.Abs(collider.size.y * scale.y), 2f)));
            }
            bounds.extents = new Vector3(bounds.extents.x, bounds.extents.y, 1f); return bounds;
        }
        internal static bool Segment(Unit body, Vector3 from, Vector3 to, Bounds bounds)
        {
            if (!(body is Mookopter)) return SegmentBounds(body, from, to, bounds);
            // Keep the real gaps between the upper hull and the two lower attachments.
            // Their combined rectangle can overlap a wall corner while every shape is clear.
            foreach (BoxCollider collider in body.GetComponentsInChildren<BoxCollider>(true))
            {
                if (collider.isTrigger) continue;
                Vector3 scale = collider.transform.lossyScale;
                Bounds shape = new Bounds(collider.transform.TransformPoint(collider.center),
                    new Vector3(Mathf.Abs(collider.size.x * scale.x), Mathf.Abs(collider.size.y * scale.y), 2f));
                if (!SegmentBounds(body, from, to, shape)) return false;
            }
            return true;
        }
        private static bool SegmentBounds(Unit body, Vector3 from, Vector3 to, Bounds bounds)
        {
            Vector3 offset = bounds.center - new Vector3(body.X, body.Y, 0f);
            Vector3 extents = new Vector3(Mathf.Max(1f, bounds.extents.x - 1f), Mathf.Max(1f, bounds.extents.y - 2f), 1f);
            Bounds initial = new Bounds(bounds.center + Vector3.up * 2f, extents * 2f);
            bool escaping = body is Mookopter && (from - new Vector3(body.X, body.Y, 0f)).sqrMagnitude < 0.01f && (to - from).sqrMagnitude > 0.01f;
            Collider[] touching = escaping ? Physics.OverlapBox(initial.center, extents, Quaternion.identity, Map.groundLayer | Map.fragileLayer) : null;
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(from, to) / 8f));
            for (int i = 0; i <= steps; i++)
            {
                Vector3 center = Vector3.Lerp(from, to, (float)i / steps) + offset;
                if (center.x - bounds.extents.x < 0f || center.y - bounds.extents.y < 0f || center.x + bounds.extents.x > Map.Width * 16f || center.y + bounds.extents.y > Map.Height * 16f) return false;
                Bounds probe = new Bounds(center + Vector3.up * 2f, extents * 2f);
                foreach (Collider hit in Physics.OverlapBox(probe.center, extents, Quaternion.identity, Map.groundLayer | Map.fragileLayer))
                {
                    if (hit.transform.IsChildOf(body.transform)) continue;
                    // Native movement/turning can leave a hull already touching terrain.
                    // Permit only decreasing that existing overlap, never a new obstacle.
                    if (escaping && Array.IndexOf(touching, hit) >= 0 && Leaving(initial, hit.bounds, to - from) &&
                        (i == 0 || Penetration(probe, hit.bounds) < Penetration(initial, hit.bounds) - 0.001f)) continue;
                    return false;
                }
            }
            return true;
        }
        private static float Penetration(Bounds shape, Bounds obstacle)
        {
            return Mathf.Min(Mathf.Min(shape.max.x - obstacle.min.x, obstacle.max.x - shape.min.x),
                Mathf.Min(shape.max.y - obstacle.min.y, obstacle.max.y - shape.min.y));
        }
        private static bool Leaving(Bounds shape, Bounds obstacle, Vector3 movement)
        {
            float depth = Penetration(shape, obstacle) + 0.001f;
            return movement.x < 0f && shape.max.x - obstacle.min.x <= depth ||
                movement.x > 0f && obstacle.max.x - shape.min.x <= depth ||
                movement.y < 0f && shape.max.y - obstacle.min.y <= depth ||
                movement.y > 0f && obstacle.max.y - shape.min.y <= depth;
        }
        private static bool Supported(Unit body, Vector3 point, Bounds bounds)
        {
            float offset = bounds.center.x - body.X;
            for (float x = -bounds.extents.x; x <= bounds.extents.x + 1f; x += 8f)
                if (!Physics.Raycast(point + new Vector3(offset + x, 6f, 0f), Vector3.down, 18f, Map.groundLayer)) return false;
            return Physics.Raycast(point + new Vector3(offset + bounds.extents.x, 6f, 0f), Vector3.down, 18f, Map.groundLayer);
        }
        private static bool JumpEnvelope(Unit body, Vector3 start, Vector3 end, Bounds bounds)
        {
            // Native jump/hover can travel diagonally before reaching the top. Check the interior,
            // not just three edges of an up/across/down route, including off-center attachments.
            float top = Mathf.Max(start.y, end.y) + 96f;
            for (float y = Mathf.Min(start.y, end.y); y <= top; y += 8f)
                if (!Segment(body, new Vector3(start.x, y, 0f), new Vector3(end.x, y, 0f), bounds)) return false;
            return Supported(body, end, bounds);
        }
        internal static bool Motion(PolymorphicAI ai, BossObservation memory)
        {
            Unit body = ai.GetComponent<Unit>(); Vector3 start = new Vector3(body.X, body.Y, 0f), end = memory.Aim;
            Bounds bounds = BodyBounds(body);
            if (ai is SatanMinibossAI && ai.GetSatanPattern() == SatanBossPattern.Jumping)
            {
                return JumpEnvelope(body, start, end, bounds);
            }
            if (ai is GoliathMechAI && (MechAIPattern)Field(ai, "patternType") == MechAIPattern.Stomping)
            {
                // Match the native branch using the point this cycle will commit. Neither
                // top defence nor the arena-edge bombardment actually performs a hover.
                if (Mathf.Abs(end.x - body.X) < 48f && Mathf.Abs(end.y - body.Y - 48f) < 48f) return true;
                int distance = ((GoliathMechAI)ai).UnitIsAboveHalfHealth() ? 8 : 16;
                int delta = Mathf.Clamp(Map.GetCollumn(end.x) - body.collumn, -distance, distance);
                int min = (int)Field(ai, "minCollumn"), max = (int)Field(ai, "maxCollumn");
                if (!(delta > 0 || body.collumn > min + 2) || !(delta < 0 || body.collumn < max - 2)) return true;
                int column = Mathf.Clamp(body.collumn + delta, min, max);
                end = new Vector3(Map.GetBlocksX(column), Number(ai, "originalGroundHeight"), 0f);
                return JumpEnvelope(body, start, end, bounds);
            }
            if (ai is MookopterPolyAI)
            {
                KopterPattern next = (KopterPattern)((int)(KopterPattern)Field(ai, "kopterPattern") + 1);
                bool left = next == KopterPattern.MovingLeft || next == KopterPattern.DescendingLeft || next == KopterPattern.AscendingLeft;
                if (next == KopterPattern.Hovering || next == KopterPattern.Restart) return true;
                string side = left ? "xMin" : "xMax";
                end.x = Number(ai, side);
                end.y = next == KopterPattern.MovingLeft ? start.y : next == KopterPattern.MovingRight ? Number(ai, "xMaxMaxHeight") * 0.75f : Mathf.Clamp(memory.Aim.y, Number(ai, side + "MinHeight"), Number(ai, side + "MaxHeight"));
                Vector3 turn = new Vector3(start.x, end.y, 0f);
                if (!Segment(body, start, turn, bounds) || !Segment(body, turn, end, bounds)) return false;
                if (next == KopterPattern.AscendingLeft || next == KopterPattern.AscendingRight)
                    return Segment(body, end, new Vector3(end.x, Number(ai, side + "MaxHeight") * 0.75f, 0f), bounds);
            }
            return true;
        }
        private static bool ClearCR666Grenade(DolphLundrenSoldier body, int direction)
        {
            Vector3 origin = new Vector3(body.X - direction * 3f, body.Y + 6f, 0f);
            Vector3 ray = new Vector3(direction, 0f, 0f);
            RaycastHit hit;
            return !Physics.Raycast(origin, ray, out hit, 50f, Map.groundLayer) &&
                !Physics.Raycast(origin + Vector3.up * 18f, ray, out hit, 50f, Map.groundLayer);
        }
        private static bool ThinkCR666(DolfLundgrenAI ai, BossObservation memory)
        {
            DolphLundrenSoldier body = ai.GetComponent<DolphLundrenSoldier>();
            if (body == null || memory.Player < 0)
            { ai.AddAction(EnemyActionType.Wait, 0.3f); return false; }

            bool pursuit = Plugin.Settings.Has(body, Enhancement.Pursuit);
            Vector3 target = memory.Visible ? memory.Aim : memory.Position;
            float dx = target.x - body.X, dy = target.y - body.Y;
            float pursuitRange = pursuit ? Plugin.Settings.Value(body, Enhancement.Pursuit) * 16f : 0f;
            Vector3 approach = target;
            if (pursuit && pursuitRange > 0f)
                approach.x = body.X + Mathf.Clamp(dx, -pursuitRange, pursuitRange);
            int direction = dx >= 0f ? 1 : -1;
            bool facing = (int)Mathf.Sign(body.transform.localScale.x) == direction;
            bool horizontal = Mathf.Abs(dy) < 32f && Mathf.Abs(dx) >= 36f;

            // A far target gets a native airstrike first. The cooldown prevents
            // the long animation from becoming the only action in the cycle.
            if (memory.Visible && Time.time >= memory.NextBombardment &&
                (Mathf.Abs(dx) > 160f || Mathf.Abs(dy) > 64f))
            {
                if (!facing) ai.AddAction(EnemyActionType.FacePoint, Map.GetGridPoint(target));
                ai.AddAction(EnemyActionType.UseSpecial3, 2f);
                ai.AddAction(EnemyActionType.Wait, 0.8f);
                memory.NextBombardment = Time.time + 6f;
                memory.Committed = target; memory.HasCommit = true;
                AccessTools.Field(typeof(PolymorphicAI), "seenEnemyNum").SetValue(ai, memory.Player);
                body.SetTargetPlayerNum(memory.Player, target); Publish(body, memory, true); Cycles++;
                return false;
            }

            // Reuse the native super jump as CR666's vertical pursuit tool. The
            // target column is committed so the jump crosses platforms instead
            // of repeating the original centerX-based random movement.
            if (pursuit && (Mathf.Abs(dy) > 32f || Mathf.Abs(dx) > 144f))
            {
                int column = Mathf.Clamp(Map.GetCollumn(approach.x), 1, Map.Width - 2);
                if (!facing) ai.AddAction(EnemyActionType.FacePoint, new GridPoint(column, body.row));
                ai.AddAction(EnemyActionType.UseSpecial2, new GridPoint(column, body.row + 6), 2.5f);
                ai.AddAction(EnemyActionType.Wait, 0.25f);
                memory.Committed = approach; memory.HasCommit = true;
                AccessTools.Field(typeof(PolymorphicAI), "seenEnemyNum").SetValue(ai, memory.Player);
                body.SetTargetPlayerNum(memory.Player, approach); Publish(body, memory, true); Cycles++;
                return false;
            }

            if (memory.Visible && horizontal)
            {
                if (!facing) ai.AddAction(EnemyActionType.FacePoint, Map.GetGridPoint(target));
                bool grenade = Mathf.Abs(dx) < 96f && ClearCR666Grenade(body, direction);
                ai.AddAction(grenade ? EnemyActionType.UseSpecial : EnemyActionType.Fire,
                    grenade ? Number(ai, "specialActionTime") : ai.attackTime);
                ai.AddAction(EnemyActionType.Wait, UnityEngine.Random.Range(0.75f, 1.5f));
                memory.Committed = target; memory.HasCommit = true;
                AccessTools.Field(typeof(PolymorphicAI), "seenEnemyNum").SetValue(ai, memory.Player);
                body.SetTargetPlayerNum(memory.Player, target); Publish(body, memory, true); Cycles++;
                return false;
            }

            // Close the horizontal gap on the observed row before falling back
            // to the native random movement branch. Native input still handles
            // ledges and the jump-over-step transition.
            if (pursuit && Mathf.Abs(dy) < 48f && Mathf.Abs(dx) >= 48f)
            {
                int column = Mathf.Clamp(Map.GetCollumn(approach.x), 1, Map.Width - 2);
                if (column != body.collumn)
                {
                    ai.AddAction(EnemyActionType.Move, new GridPoint(column, body.row), 2.5f);
                    ai.AddAction(EnemyActionType.Wait, 0.2f);
                    return false;
                }
            }
            return true;
        }

        internal static bool Think(PolymorphicAI ai)
        {
            Unit body = ai.GetComponent<Unit>(); BossObservation memory = Observe(body);
            if (memory == null || !Owns(body) || memory.Npc) return true;
            if (body is Mookopter && KopterController.Active((Mookopter)body))
            { ai.AddAction(EnemyActionType.Wait, 0.25f); return false; }
            if (!ai.enabled || !Plugin.Settings.Has(body, Enhancement.Attack)) return true;
            if (body is TankBig && ((Tank)body).weapon.IsFiring()) { ai.AddAction(EnemyActionType.Wait, 0.3f); return false; }
            if (memory.Player < 0) { ai.AddAction(EnemyActionType.Wait, 0.3f); return false; }
            if (ai is DolfLundgrenAI) return ThinkCR666((DolfLundgrenAI)ai, memory);
            bool motion = Motion(ai, memory);
            if (!motion && (!(ai is GoliathMechAI) || !memory.Visible)) { ai.AddAction(EnemyActionType.Wait, 0.3f); return false; }
            memory.Committed = memory.Aim; memory.HasCommit = true;
            AccessTools.Field(typeof(PolymorphicAI), "seenEnemyNum").SetValue(ai, memory.Player);
            body.SetTargetPlayerNum(memory.Player, memory.Committed); Publish(body, memory, true); Cycles++;
            if (!motion)
            {
                // Native Bombardment's stationary attack and full recovery. Leave the
                // pending Stomping pattern/index intact so a later safe route can run.
                bool turn = (bool)AccessTools.Method(typeof(GoliathMechAI), "CheckThinkTurnaround", null, null).Invoke(ai, null);
                ai.AddAction(EnemyActionType.Wait, turn ? 1.3f : 0.5f);
                ai.AddAction(EnemyActionType.Fire, ai.attackTime);
                ai.AddAction(EnemyActionType.Wait, 1.5f);
                return false;
            }
            if (ai is MammothTankPolyAI)
            {
                Tank tank = (Tank)body;
                ai.AddAction(EnemyActionType.FacePoint, Map.GetGridPoint(memory.Committed));
                if (memory.Visible && Mathf.Abs(memory.Position.x - body.X) < 90f && Mathf.Abs(memory.Position.y - body.Y - 20f) < 120f)
                { ai.AddAction(EnemyActionType.UseSpecial, 0.0334f); ai.AddAction(EnemyActionType.Wait, 2.5f); }
                else { ai.AddAction(EnemyActionType.Fire, 3f); ai.AddAction(EnemyActionType.Wait, 1.5f); }
                return false;
            }
            return true;
        }
        internal static bool Look(PolymorphicAI ai)
        {
            Unit body = ai.GetComponent<Unit>(); BossObservation memory = Observe(body);
            if (memory == null || !Owns(body) || memory.Npc) return true;
            if (!Plugin.Settings.Has(body, Enhancement.Reaction)) return true;
            if (!memory.Visible) return false;
            if (ai is MammothTankPolyAI) return true; // Native first-sight wait is 6.7 seconds.
            ai.FullyAlert(memory.Position.x, memory.Position.y, memory.Player); return false;
        }
        private static BossObservation PlayerObservation(PolymorphicAI ai)
        {
            BossObservation memory = Observe(ai.GetComponent<Unit>());
            return memory == null || memory.Npc ? null : memory;
        }
        internal static Vector3 Point(int player, PolymorphicAI ai)
        {
            BossObservation memory = PlayerObservation(ai);
            return memory == null ? HeroController.GetPlayerPos(player) : memory.Target;
        }
        internal static Vector3 Position(int player, PolymorphicAI ai)
        {
            BossObservation memory = PlayerObservation(ai);
            return memory == null ? HeroController.GetPlayerPosition(player) : memory.Target;
        }
        internal static Vector3 NearestPoint(float x, float y, PolymorphicAI ai)
        {
            BossObservation memory = PlayerObservation(ai);
            return memory == null ? HeroController.GetNearestPlayerPos(x, y) : memory.Target;
        }
        internal static Vector3 RandomPoint(PolymorphicAI ai)
        {
            BossObservation memory = PlayerObservation(ai);
            return memory == null ? HeroController.GetRandomPlayerPos() : memory.Target;
        }
        internal static Vector3 SatanPoint(PolymorphicAI ai)
        {
            BossObservation memory = PlayerObservation(ai);
            return memory == null ? ai.GetTargetPosition() : memory.Target;
        }
        internal static void PointRef(int player, ref float x, ref float y, PolymorphicAI ai)
        {
            BossObservation memory = PlayerObservation(ai);
            if (memory == null) { HeroController.GetPlayerPos(player, ref x, ref y); return; }
            Vector3 p = memory.Target; x = p.x; y = p.y;
        }
        internal static int Nearest(float x, float y, float rx, float ry, PolymorphicAI ai)
        {
            BossObservation memory = PlayerObservation(ai);
            return memory == null ? HeroController.GetNearestPlayer(x, y, rx, ry) : memory.Player;
        }
        internal static int ActualNearest(float x, float y, float rx, float ry, PolymorphicAI ai)
        {
            BossObservation memory = PlayerObservation(ai);
            return memory == null ? HeroController.GetActualNearestPlayer(x, y, rx, ry) : memory.Player;
        }
        internal static bool NearestRef(float x, float y, float rx, float ry, ref int player, PolymorphicAI ai)
        {
            BossObservation memory = PlayerObservation(ai);
            if (memory == null) return HeroController.GetNearestPlayer(x, y, rx, ry, ref player);
            player = memory.Player; return player >= 0;
        }
        internal static bool Nearby(float x, float y, float rx, float ry, PolymorphicAI ai)
        {
            BossObservation memory = PlayerObservation(ai);
            return memory == null ? HeroController.IsPlayerNearby(x, y, rx, ry) : memory.Visible && Mathf.Abs(memory.Position.x - x) < rx && Mathf.Abs(memory.Position.y - y) < ry;
        }
        internal static void WeaponPoint(int player, ref float x, ref float y, TankWeapon weapon)
        {
            Unit body = weapon.GetComponentInParent<Tank>(); BossObservation memory = body == null || !Exact(body) ? null : Observe(body);
            MammothKopter mammoth = body as MammothKopter;
            if (mammoth != null && (!mammoth.grenadeLauncherEnabled || mammoth.mamKopAI.mamKopterThinkState != MammothKopterAI.ThinkState.ShootAtBottom)) memory = null;
            if (memory == null || memory.Npc) { HeroController.GetPlayerPos(player, ref x, ref y); return; }
            Vector3 p = memory.Target; x = p.x; y = p.y;
        }
        internal static void Launcher(HelicopterMookLauncher weapon)
        {
            MammothKopter body = weapon.GetComponentInParent<MammothKopter>();
            if (body == null || !body.grenadeLauncherEnabled || body.mamKopAI.mamKopterThinkState != MammothKopterAI.ThinkState.ShootAtBottom) return;
            BossObservation memory = Observe(body);
            if (memory == null || memory.Npc || !Owns(body)) return;
            weapon.SetTargetPlayerNum(memory.Player, memory.Aim);
        }
        internal static void Massive(TankMassiveGun weapon)
        {
            TankBig body = weapon.GetComponentInParent<TankBig>();
            if (body == null || !Applicable(body)) return;
            BossObservation memory = Observe(body);
            int player = (int)Field(weapon, "targetPlayerNum");
            if (memory == null || memory.Npc)
            { if (player >= 0) weapon.SetTargetPlayerNum(player, HeroController.GetPlayerPos(player)); return; }
            weapon.SetTargetPlayerNum(memory.Player, memory.Target);
        }
        internal static void Rocket(PID destination, bool immediate, bool ignoreSession, bool delay, RpcSignature<float, float, int> method, float x, float y, int player, MechRocketBattery weapon)
        {
            GoliathMech body = weapon.GetComponentInParent<GoliathMech>(); BossObservation memory = body == null ? null : Observe(body);
            if (memory != null && !memory.Npc && memory.Player >= 0 && Owns(body))
            { Vector3 p = memory.Target; x = p.x; y = p.y + 8f; player = -1; }
            global::Networking.Networking.RPC<float, float, int>(destination, immediate, ignoreSession, delay, method, x, y, player);
        }
        internal static void Forget(NetworkObject value) { Unit body = value as Unit; if (body != null) { Observations.Remove(body); BossHealthDisplay.Forget(body); KopterController.Forget(body as Mookopter); } }
        internal static void Reset() { Observations.Clear(); BossHealthDisplay.Reset(); KopterController.Reset(); currentMap = null; }
    }

    [HarmonyPatch(typeof(PolymorphicAI), "Update")]
    internal static class ObserveBosses { private static void Postfix(PolymorphicAI __instance) { BossController.Update(__instance); } }
    [HarmonyPatch]
    internal static class BossCycle
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return new MethodBase[] {
                AccessTools.Method(typeof(SatanMinibossAI), "DoAlertedThink", null, null),
                AccessTools.Method(typeof(DolfLundgrenAI), "DoAlertedThink", null, null),
                AccessTools.Method(typeof(MammothTankPolyAI), "DoAlertedThink", null, null),
                AccessTools.Method(typeof(MookopterPolyAI), "DoAlertedThink", null, null),
                AccessTools.Method(typeof(GoliathMechAI), "DoAlertedThink", null, null)
            };
        }
        private static bool Prefix(PolymorphicAI __instance) { return BossController.Think(__instance); }
    }
    [HarmonyPatch]
    internal static class BossDiscovery
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return new MethodBase[] {
                AccessTools.Method(typeof(DolfLundgrenAI), "LookForEnemy", null, null),
                AccessTools.Method(typeof(MammothTankPolyAI), "LookForEnemy", null, null),
                AccessTools.Method(typeof(GoliathMechAI), "LookForEnemy", null, null)
            };
        }
        private static bool Prefix(PolymorphicAI __instance) { return BossController.Look(__instance); }
    }
    [HarmonyPatch]
    internal static class BossQueries
    {
        private static readonly Dictionary<MethodInfo, string> Replacements = new Dictionary<MethodInfo, string>
        {
            { AccessTools.Method(typeof(HeroController), "GetPlayerPos", new[] { typeof(int) }, null), "Point" },
            { AccessTools.Method(typeof(HeroController), "GetPlayerPosition", new[] { typeof(int) }, null), "Position" },
            { AccessTools.Method(typeof(HeroController), "GetPlayerPos", new[] { typeof(int), typeof(float).MakeByRefType(), typeof(float).MakeByRefType() }, null), "PointRef" },
            { AccessTools.Method(typeof(HeroController), "GetNearestPlayerPos", new[] { typeof(float), typeof(float) }, null), "NearestPoint" },
            { AccessTools.Method(typeof(HeroController), "GetRandomPlayerPos", Type.EmptyTypes, null), "RandomPoint" },
            { AccessTools.Method(typeof(HeroController), "GetNearestPlayer", new[] { typeof(float), typeof(float), typeof(float), typeof(float) }, null), "Nearest" },
            { AccessTools.Method(typeof(HeroController), "GetActualNearestPlayer", new[] { typeof(float), typeof(float), typeof(float), typeof(float) }, null), "ActualNearest" },
            { AccessTools.Method(typeof(HeroController), "GetNearestPlayer", new[] { typeof(float), typeof(float), typeof(float), typeof(float), typeof(int).MakeByRefType() }, null), "NearestRef" },
            { AccessTools.Method(typeof(HeroController), "IsPlayerNearby", new[] { typeof(float), typeof(float), typeof(float), typeof(float) }, null), "Nearby" }
        };
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (Type type in new[] { typeof(SatanMinibossAI), typeof(DolfLundgrenAI), typeof(MookopterPolyAI), typeof(GoliathMechAI) })
                foreach (string name in new[] { "DoAlertedThink", "StartBombardment", "IsPlayerTooClose", "IsPlayerOnTopOfMe", "CheckThinkTurnaround" })
                { MethodInfo method = type.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly); if (method != null) yield return method; }
            foreach (MethodBase method in new MethodBase[] {
                AccessTools.Method(typeof(TankMassiveGun), "RunFiring", null, null),
                AccessTools.Method(typeof(HelicopterMookLauncher), "FireWeapon", null, null),
                AccessTools.Method(typeof(MechRocketBattery), "FireWeapon", null, null),
                AccessTools.Method(typeof(SatanMiniboss), "StartFlameFiring", null, null),
                AccessTools.Method(typeof(SatanMiniboss), "AnimateSpecial2", null, null),
                AccessTools.Method(typeof(SatanMiniboss), "PressSpecial2", null, null),
                AccessTools.Method(typeof(SatanMiniboss), "AnimateForceField", null, null)
            }) yield return method;
        }
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            bool ai = typeof(PolymorphicAI).IsAssignableFrom(original.DeclaringType), satan = original.DeclaringType == typeof(SatanMiniboss);
            foreach (CodeInstruction instruction in instructions)
            {
                MethodInfo call = instruction.operand as MethodInfo; string name = null;
                if (call != null)
                {
                    if (ai) Replacements.TryGetValue(call, out name);
                    else if (satan) { if (call.Name == "GetTargetPosition" && call.DeclaringType == typeof(PolymorphicAI)) name = "SatanPoint"; }
                    else if (call.DeclaringType == typeof(HeroController) && call.Name == "GetPlayerPos") name = "WeaponPoint";
                    else if (original.DeclaringType == typeof(MechRocketBattery) && call.DeclaringType == typeof(global::Networking.Networking) && call.Name == "RPC") name = "Rocket";
                }
                if (name == null) yield return instruction;
                else
                {
                    // Satan's AI receiver is already on the stack; other adapters append the caller.
                    if (!satan) yield return new CodeInstruction(OpCodes.Ldarg_0, null).MoveLabelsFrom(instruction);
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(BossController), name, null, null)).MoveLabelsFrom(instruction);
                }
            }
        }
    }
    [HarmonyPatch(typeof(HelicopterMookLauncher), "FireWeapon")]
    internal static class EnabledBossLauncher { private static void Prefix(HelicopterMookLauncher __instance) { BossController.Launcher(__instance); } }
    [HarmonyPatch]
    internal static class MassiveBossAim
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return new MethodBase[] {
                AccessTools.Method(typeof(TankMassiveGun), "ChangeMinigunFrame", null, null),
                AccessTools.Method(typeof(TankMassiveGun), "FireWeapon", null, null)
            };
        }
        private static void Prefix(TankMassiveGun __instance) { BossController.Massive(__instance); }
    }
    [HarmonyPatch(typeof(DolfLundgrenAI), "IsPlayerThisWay")]
    internal static class BossFacing
    {
        private static bool Prefix(DolfLundgrenAI __instance, int direction, ref bool __result)
        {
            BossObservation memory = BossController.Observe(__instance.GetComponent<Unit>());
            if (memory == null || memory.Npc) return true;
            __result = memory.Player >= 0 && (memory.Aim.x - __instance.transform.position.x) * direction >= 0f; return false;
        }
    }
}
