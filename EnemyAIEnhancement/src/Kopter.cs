using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Networking;
using UnityEngine;

namespace EnemyAIEnhancement
{
    internal sealed class KopterPlan
    {
        internal PID Owner;
        internal Vector3 Goal, Aim, Escape, Waypoint, RouteEnd, RouteAim, Approach, ApproachTarget;
        internal readonly List<Vector3> Route = new List<Vector3>();
        internal float NextPlan, NextThreatCheck, NextRotorPull, RotorTrapUntil, ReceivedAt, BurstAt, NextBurst, SweepY, NextFlank, FlankY, EvadeUntil, NextRoute;
        internal int Sweep, Cycles, Facing, Flags, Side, FlankStage;
        internal bool Burst, PendingFire, Evading, Flanking, Detouring, Approaching;
        internal TestVanDammeAnim Rider;
        internal Unit VehicleTarget;
        internal int VehiclePlayer = -1;
    }

    internal struct KopterThreat
    {
        internal Vector3 Start, End;
        internal float Radius, Weight;
        internal KopterThreat(Vector3 start, Vector3 end, float radius) : this(start, end, radius, 1f) { }
        internal KopterThreat(Vector3 start, Vector3 end, float radius, float weight)
        { Start = start; End = end; Radius = radius; Weight = weight; }
    }

    internal static partial class KopterController
    {
        internal static readonly Dictionary<Mookopter, KopterPlan> Plans = new Dictionary<Mookopter, KopterPlan>();
        private static readonly List<KopterThreat> threats = new List<KopterThreat>();
        private static readonly FieldInfo melee = AccessTools.Field(typeof(TestVanDammeAnim), "doingMelee");
        private static readonly FieldInfo dash = AccessTools.Field(typeof(TestVanDammeAnim), "dashingMelee");
        private static readonly FieldInfo[] specials = new[] { AccessTools.Field(typeof(TestVanDammeAnim), "usingSpecial"),
            AccessTools.Field(typeof(TestVanDammeAnim), "usingSpecial2"), AccessTools.Field(typeof(TestVanDammeAnim), "usingSpecial3"),
            AccessTools.Field(typeof(TestVanDammeAnim), "usingSpecial4") };
        private static readonly int groundMask = LayerMask.GetMask("Ground", "LargeObjects", "IndestructibleGround");
        private static readonly FieldInfo targetX = AccessTools.Field(typeof(Mookopter), "kopterTargetX");
        private static readonly FieldInfo targetY = AccessTools.Field(typeof(Mookopter), "kopterTargetY");
        private static readonly FieldInfo fireDelay = AccessTools.Field(typeof(TankWeapon), "fireDelay");
        private static readonly FieldInfo fireCounter = AccessTools.Field(typeof(TankWeapon), "fireCounter");
        private static readonly FieldInfo fireIndex = AccessTools.Field(typeof(TankWeapon), "fireIndex");
        private static readonly FieldInfo frameRate = AccessTools.Field(typeof(TankChaingun), "chaingunFrameRate");
        private static readonly FieldInfo serenading = AccessTools.Field(typeof(Desperabro), "isSerenading");
        private static readonly FieldInfo campaBro = AccessTools.Field(typeof(Desperabro), "campaBro");
        private static readonly FieldInfo quinoBro = AccessTools.Field(typeof(Desperabro), "quinoBro");
        private static readonly HashSet<Projectile> machinegunCandidates = new HashSet<Projectile>();
        private static readonly HashSet<Projectile> returnedMachinegunBullets = new HashSet<Projectile>();

        private static bool Finishing(TankChaingun gun)
        { return (int)fireIndex.GetValue(gun) >= gun.chainGunFireLimit; }

        private static float WarmupFrameRate(TankChaingun gun, int frame)
        {
            int frames = gun.chaingunFiringFrameCount * gun.chaingunFiringWindupSpins;
            // Preserve the native acceleration curve, normalized to the chosen duration.
            return Plugin.Settings.KopterWarmupTime * (0.015f + (frames - frame) / (float)frames * 0.05f) /
                (frames * 0.015f + (frames + 1) * 0.025f);
        }

        private static float ShotDelay(TankChaingun gun)
        {
            if (Finishing(gun)) return 0f;
            int frames = gun.chaingunFiringFrameCount, warmup = frames * gun.chaingunFiringWindupSpins;
            if (gun.frame < warmup && Plugin.Settings.KopterWarmupTime <= 0f)
                return Mathf.Max(0f, (float)fireDelay.GetValue(gun));
            int shot = (Mathf.Max(gun.frame, warmup - 1) / frames + 1) * frames;
            float delay = -(float)fireCounter.GetValue(gun), rate = (float)frameRate.GetValue(gun);
            if (!gun.IsFiring() && gun.frame == 0) { delay = 0f; rate = WarmupFrameRate(gun, 0); }
            for (int frame = gun.frame; frame < shot; frame++)
            {
                delay += rate;
                rate = frame + 1 < warmup ? WarmupFrameRate(gun, frame + 1) : 0.0175f;
            }
            return Mathf.Max(0f, delay) + Mathf.Max(0f, (float)fireDelay.GetValue(gun));
        }

        private static Vector3 Intercept(Mookopter body, BossObservation memory, float wait)
        {
            Vector3 point = memory.Position;
            TestVanDammeAnim hero = Targets.Available(body.playerNum, memory.Player) ? HeroController.players[memory.Player].character : null;
            float response = Plugin.Settings.Value(body, Enhancement.ResponseTime);
            if (response <= 0f && hero != null) point = Position(hero);
            if (!Plugin.Settings.Has(body, Enhancement.AimPrediction) || Plugin.Settings.Value(body, Enhancement.AimPrediction) <= 0f) return point;
            Vector3 velocity = memory.Velocity;
            // Zero preserves the immediate native sampling path. A configured response
            // delay uses only the aged observation instead of reading current velocity.
            if (response <= 0f && hero != null)
            {
                if (Mathf.Abs(hero.xI) > 10f && hero.xI * velocity.x <= 0f) velocity.x = Mathf.Clamp(hero.xI, -120f, 120f);
                velocity.y = Mathf.Abs(hero.yI) > 1f ? Mathf.Clamp(hero.yI, -300f, 300f) : velocity.y;
            }
            float flight = Mathf.Abs(point.x - Muzzle(body).x) / 450f;
            float horizon = Mathf.Min(1.4f, wait + flight);
            Vector3 predicted = point;
            for (float remaining = horizon; remaining > 0.001f;)
            {
                float dt = Mathf.Min(0.05f, remaining); remaining -= dt;
                bool supported = velocity.y <= 0f && Physics.Raycast(predicted + Vector3.up * 4f, Vector3.down, 6f, groundMask);
                if (supported) velocity.y = 0f;
                else if (hero != null && hero.enabled) velocity.y -= 1100f * dt;
                Vector3 next = predicted + velocity * dt; RaycastHit hit;
                if (Physics.Linecast(predicted + Vector3.up * 8f, new Vector3(next.x, predicted.y + 8f, 0f), out hit, groundMask))
                { next.x = predicted.x; velocity.x = 0f; }
                if (Physics.Linecast(new Vector3(next.x, predicted.y + 2f, 0f), next + Vector3.up * 2f, out hit, groundMask))
                { next.y = velocity.y < 0f ? hit.point.y : predicted.y; velocity.y = 0f; }
                predicted = next;
            }
            // The slider caps projectile-flight lead. Waiting for the native gun
            // adds its own movement budget, instead of silently capping 1s at 24px.
            predicted = point + Vector3.ClampMagnitude(predicted - point, Plugin.Settings.Value(body, Enhancement.AimPrediction) + 120f * wait);
            predicted.x = Mathf.Clamp(predicted.x, 1f, Map.Width * 16f - 1f);
            predicted.y = Mathf.Clamp(predicted.y, 1f, Map.Height * 16f - 1f);
            return predicted;
        }

        internal static void BeginWarmup(TankWeapon weapon)
        {
            TankChaingun gun = weapon as TankChaingun;
            if (gun == null || gun.frame != 0 || !gun.IsFiring()) return;
            Mookopter body = gun.GetComponentInParent<Mookopter>();
            if (body == null || !BossController.Applicable(body) || !BossController.Owns(body) ||
                !Plugin.Settings.Has(body, Enhancement.Attack)) return;
            ApplyWarmup(gun);
        }

        private static void ApplyWarmup(TankChaingun gun)
        {
            if (Plugin.Settings.KopterWarmupTime <= 0f)
            {
                gun.frame = gun.chaingunFiringFrameCount * gun.chaingunFiringWindupSpins - 1;
                frameRate.SetValue(gun, 0.0175f); fireCounter.SetValue(gun, 0.0175f);
            }
            else frameRate.SetValue(gun, WarmupFrameRate(gun, gun.frame));
        }

        internal static void UpdateWeaponFrame(TankChaingun weapon)
        {
            Mookopter body = weapon.GetComponentInParent<Mookopter>();
            if (body == null || !BossController.Applicable(body) || !BossController.Owns(body) ||
                !Plugin.Settings.Has(body, Enhancement.Attack)) return;
            if (weapon.IsFiring() && weapon.frame < weapon.chaingunFiringFrameCount * weapon.chaingunFiringWindupSpins)
                ApplyWarmup(weapon);
            // Native completion already finished the entire burst and spin-down.
            if (weapon.frame == 0 && !weapon.IsFiring()) fireDelay.SetValue(weapon, Plugin.Settings.KopterAttackCooldown);
        }

        internal static bool Active(Mookopter body)
        { return Plugin.Settings.Has(body, Enhancement.Attack) || Plugin.Settings.Has(body, Enhancement.Pursuit) || Plugin.Settings.Has(body, Enhancement.Evasion); }

        internal static void Update(Mookopter body, BossObservation memory)
        {
            if (memory == null || memory.Npc || !Active(body) || !body.GetComponent<MookopterPolyAI>().enabled)
            { Forget(body); return; }
            if (SerenadeAffects(body)) { Forget(body); return; }
            if (!BossController.Owns(body)) return;
            MookopterPolyAI ai = body.GetComponent<MookopterPolyAI>();
            if (ai.mentalState != MentalState.Alerted)
            {
                if (!(memory.Player >= 0 && Plugin.Settings.Has(body, Enhancement.Pursuit)) &&
                    (!memory.Visible || !Plugin.Settings.Has(body, Enhancement.Reaction)))
                { if (!IncomingProjectile(body)) return; }
                else ai.FullyAlert(memory.Position.x, memory.Position.y, memory.Player);
            }
            KopterPlan plan;
            if (!Plans.TryGetValue(body, out plan) || plan.Owner != body.Owner)
            {
                plan = new KopterPlan { Owner = body.Owner, Goal = Position(body) };
                Plans[body] = plan;
                ai.ClearActionQueue(true);
            }
            ContinueRotorTrap(body, plan);
            float response = Plugin.Settings.Value(body, Enhancement.ResponseTime);
            if (Time.time < plan.NextPlan)
            {
                if (response <= 0f || Time.time < plan.NextThreatCheck) return;
                plan.NextThreatCheck = Time.time + 0.05f;
                if (!IncomingProjectile(body)) return;
            }
            plan.NextPlan = Time.time + 0.05f + response;
            Decide(body, memory, plan);
            if (!Connect.IsOffline && body.Nid.GameObjectID != 0)
                global::Networking.Networking.RPC<NID, Vector3, Vector3, int>(PID.TargetOthers,
                    new RpcSignature<NID, Vector3, Vector3, int>(Receive), body.Nid, plan.Goal, plan.Aim, plan.Flags, false);
        }

        private static Vector3 Position(BroforceObject body) { return new Vector3(body.X, body.Y, 0f); }
        internal static Unit PilotedVehicle(TestVanDammeAnim hero)
        {
            if (hero == null) return null;
            Unit vehicle = hero.GetPilottedUnit();
            return vehicle != null && vehicle.enabled && vehicle.gameObject.activeInHierarchy && vehicle.health > 0 ? vehicle : null;
        }
        internal static bool HasPilotedTarget(Mookopter body)
        {
            for (int i = 0; i < 4; i++)
                if (Targets.Available(body.playerNum, i) && PilotedVehicle(HeroController.players[i].character) != null) return true;
            return false;
        }
        internal static Vector3 VehiclePoint(Unit vehicle)
        { return new Vector3(vehicle.X, vehicle.Y + vehicle.height * 0.5f, 0f); }
        internal static bool ShouldKeepVehicleTarget(Unit vehicle, TestVanDammeAnim hero)
        {
            if (vehicle == null || hero == null || !vehicle.gameObject.activeInHierarchy || vehicle.health <= 0) return false;
            if (PilotedVehicle(hero) == vehicle) return true;
            Bounds bounds = BossController.BodyBounds(vehicle);
            Vector3 point = Position(hero) + Vector3.up * (hero.height * 0.5f);
            point.z = bounds.center.z;
            return Vector3.Distance(point, bounds.ClosestPoint(point)) <= 48f;
        }
        internal static bool HasRecoveryBand(int player, bool isSerenading, Unit campa, Unit quino)
        {
            if (isSerenading) return false;
            return Bandmate(campa, player) || Bandmate(quino, player);
        }
        private static bool Bandmate(Unit unit, int player)
        { return unit != null && unit.health > 0 && unit.playerNum == player && unit.gameObject.activeInHierarchy; }
        internal static bool HasBandmateRecovery(Mookopter body)
        {
            for (int i = 0; i < 4; i++)
            {
                if (!Targets.Available(body.playerNum, i)) continue;
                Desperabro performer = HeroController.players[i].character as Desperabro;
                if (performer == null) continue;
                bool playing = (bool)serenading.GetValue(performer);
                if (HasRecoveryBand(performer.playerNum, playing,
                    (Unit)campaBro.GetValue(performer), (Unit)quinoBro.GetValue(performer))) return true;
            }
            return false;
        }
        internal static bool InSerenadeRange(Mookopter body, Vector3 performer)
        {
            Vector3 target = new Vector3(body.X, body.Y + body.height * 0.5f + 3f, 0f);
            return Mathf.Abs(body.X - performer.x) < 200f + body.width &&
                Mathf.Abs(target.y - performer.y) < 64f + body.height;
        }
        internal static bool ActiveSerenadeWithinRange(Mookopter body, bool isSerenading, Vector3 performer)
        { return isSerenading && InSerenadeRange(body, performer); }
        internal static bool SerenadeAffects(Mookopter body)
        {
            for (int i = 0; i < 4; i++)
            {
                if (!Targets.Available(body.playerNum, i)) continue;
                Desperabro performer = HeroController.players[i].character as Desperabro;
                if (performer != null && ActiveSerenadeWithinRange(body, (bool)serenading.GetValue(performer),
                    new Vector3(performer.X, performer.Y, 0f))) return true;
            }
            return false;
        }
        private static void TrackVehicleTarget(Mookopter body, BossObservation memory, KopterPlan plan)
        {
            if (memory.Player < 0)
            { plan.VehicleTarget = null; plan.VehiclePlayer = -1; memory.Vehicle = null; return; }
            TestVanDammeAnim hero = HeroController.players[memory.Player] == null ? null : HeroController.players[memory.Player].character;
            Unit driven = PilotedVehicle(hero);
            if (driven != null)
            { plan.VehicleTarget = driven; plan.VehiclePlayer = memory.Player; }
            else if (plan.VehiclePlayer != memory.Player || !ShouldKeepVehicleTarget(plan.VehicleTarget, hero))
            { plan.VehicleTarget = null; plan.VehiclePlayer = -1; }
            Unit vehicle = plan.VehicleTarget;
            if (vehicle == null) { memory.Vehicle = null; return; }
            memory.Vehicle = vehicle;
            memory.Position = VehiclePoint(vehicle);
            memory.Velocity = Vector3.ClampMagnitude(new Vector3(vehicle.xI, vehicle.yI, 0f), 240f);
            float prediction = Plugin.Settings.Has(body, Enhancement.AimPrediction)
                ? Plugin.Settings.Value(body, Enhancement.AimPrediction) : 0f;
            memory.Aim = memory.Position + Vector3.ClampMagnitude(memory.Velocity * 0.3f, prediction);
            memory.Visible = BossController.Sight(body, Position(body), memory.Position) || Sees(body, memory.Position);
            if (memory.Visible) memory.SeenAt = Time.time;
        }
        internal static bool ReturnedMachinegunThreat(Mookopter body, Projectile projectile)
        {
            if (body == null || projectile == null || projectile.playerNum != 5 || projectile.damage <= 0 ||
                projectile.firedBy != null || !returnedMachinegunBullets.Contains(projectile)) return false;
            Vector3 velocity = new Vector3(projectile.xI, projectile.yI, 0f);
            Vector3 towardAircraft = new Vector3(body.X - projectile.X, body.Y + body.height * 0.5f - projectile.Y, 0f);
            return velocity.sqrMagnitude > 1f && Vector3.Dot(velocity, towardAircraft) > 0f;
        }
        internal static void TrackMachinegunProjectile(Projectile projectile)
        {
            if (projectile == null || projectile.playerNum >= 0) return;
            TankChaingun gun = projectile.firedBy as TankChaingun;
            Tank source = gun == null ? null : gun.GetComponentInParent<Tank>();
            if (source != null && source.playerNum < 0) machinegunCandidates.Add(projectile);
        }
        internal static void CompleteMachinegunProjectile(Projectile projectile)
        {
            if ((object)projectile == null) return;
            bool candidate = machinegunCandidates.Remove(projectile);
            if (projectile == null) { returnedMachinegunBullets.Remove(projectile); return; }
            if (candidate && projectile.playerNum == 5 && projectile.firedBy == null)
                returnedMachinegunBullets.Add(projectile);
            if (projectile.playerNum != 5 || !projectile.enabled || !projectile.gameObject.activeInHierarchy)
                returnedMachinegunBullets.Remove(projectile);
        }
        private static void PruneMachinegunProjectiles()
        {
            List<Projectile> stale = null;
            foreach (Projectile projectile in returnedMachinegunBullets)
                if (projectile == null || !projectile.enabled || !projectile.gameObject.activeInHierarchy || projectile.playerNum != 5)
                {
                    if (stale == null) stale = new List<Projectile>();
                    stale.Add(projectile);
                }
            if (stale != null) foreach (Projectile projectile in stale) returnedMachinegunBullets.Remove(projectile);
        }
        private static bool Threatening(Mookopter body, Projectile projectile)
        { return Hostile(body, projectile.playerNum) || ReturnedMachinegunThreat(body, projectile); }
        internal static bool IncomingProjectile(Mookopter body)
        {
            if (!Plugin.Settings.Has(body, Enhancement.Evasion)) return false;
            // Actual attack windows and armed corpses remain urgent without a living target.
            PlayerSkillThreats.Gather(body);
            if (PlayerSkillThreats.Clearance(BossController.BodyBounds(body)) < 32f) return true;
            if (Map.projectiles == null) return false;
            Bounds danger = BossController.BodyBounds(body);
            foreach (Projectile projectile in ThreatProjectiles())
            {
                if (projectile == null || !projectile.enabled || !projectile.gameObject.activeInHierarchy || projectile.life <= 0f || projectile.damage <= 0 ||
                    !Threatening(body, projectile)) continue;
                BulletGuidedRobrocop guided = projectile as BulletGuidedRobrocop;
                if (guided != null && guided.targetUnits != null && guided.targetUnits.Contains(body) &&
                    Vector3.SqrMagnitude(Position(projectile) - new Vector3(danger.center.x, danger.center.y, 0f)) < 320f * 320f) return true;
                Vector3 start = Position(projectile), velocity = new Vector3(projectile.xI, projectile.yI, 0f);
                float time = Mathf.Min(0.2f, projectile.life);
                if (velocity.sqrMagnitude < 1f || time <= 0f) continue;
                danger.Expand((ProjectileRadius(projectile) + 12f) * 2f);
                float hit;
                if (danger.IntersectRay(new Ray(start, velocity.normalized), out hit) && hit <= velocity.magnitude * time) return true;
                danger = BossController.BodyBounds(body);
            }
            return false;
        }
        internal static float AttackDistance()
        { return Plugin.Settings == null ? Settings.DefaultKopterAttackDistance : Plugin.Settings.KopterAttackDistance; }
        private static Vector3 Muzzle(Mookopter body)
        {
            TankChaingun gun = (TankChaingun)body.weapon;
            return new Vector3(gun.transform.position.x + body.facingDirection * gun.fireOffsetX, gun.transform.position.y + gun.fireOffsetY, 0f);
        }
        internal static bool Sees(Mookopter body, Vector3 point)
        { return BossController.Sight(body, Muzzle(body), point); }
        private static bool Clear(Mookopter body, Vector3 from, Vector3 to, Bounds bounds)
        {
            if (!BossController.Segment(body, from, to, bounds)) return false;
            // Native groundHeight belongs to the current position, not every future
            // waypoint. Probe its four supports at each candidate so routes can leave
            // a roof and descend beyond its edge without crossing the roof itself.
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(from, to) / 8f));
            for (int i = 1; i <= steps; i++)
            {
                Vector3 point = Vector3.Lerp(from, to, (float)i / steps);
                float x = Mathf.Round(point.x) + 0.5f;
                for (int offset = -24; offset <= 24; offset += 16)
                    if (Physics.Raycast(new Vector3(x + offset, point.y + 6f, 0f), Vector3.down, 15f, groundMask)) return false;
            }
            return true;
        }
        private static bool Lane(Mookopter body, Vector3 point, float targetX)
        {
            Vector3 muzzle = Muzzle(body) + point - Position(body);
            return BossController.Sight(body, muzzle, new Vector3(targetX, muzzle.y - 8f, 0f));
        }

        internal static bool Bomb(Mookopter body, BossObservation memory)
        {
            if (!memory.Visible || memory.Player < 0) return false;
            float drop = body.Y + 3f - memory.Position.y;
            if (drop < 32f || drop > 224f || Mathf.Abs(memory.Position.x - body.X) > 80f) return false;
            // Native bomb starts at 60 px/s horizontally and falls with native gravity.
            float fall = Mathf.Sqrt(2f * drop / 600f);
            float landing = body.X + body.facingDirection * 60f * fall;
            float target = memory.Position.x + (Plugin.Settings.Has(body, Enhancement.AimPrediction) ? Mathf.Clamp(memory.Velocity.x * fall, -24f, 24f) : 0f);
            return Mathf.Abs(landing - target) <= 48f && BossController.Sight(body, Position(body), memory.Position);
        }

        internal static float VehicleStandOff(Mookopter body)
        { return Mathf.Min(Mathf.Max(192f, AttackDistance() + 96f), ((TankChaingun)body.weapon).projectile.life * 450f - 32f); }
        internal static bool TryVehicleBombStation(Mookopter body, BossObservation memory, KopterPlan plan, Bounds bounds, out Vector3 station)
        {
            station = Position(body);
            if (plan.VehicleTarget == null) return false;
            Bounds vehicle = BossController.BodyBounds(plan.VehicleTarget);
            station = new Vector3(vehicle.center.x, vehicle.max.y + 72f, 0f);
            float drop = station.y + 3f - memory.Position.y;
            if (drop < 32f || drop > 224f || !ValidPoint(station)) return false;
            Vector3 start = Position(body);
            if (Clear(body, start, station, bounds)) { plan.Route.Clear(); plan.Detouring = false; return true; }
            if (Vector3.Distance(station, plan.RouteAim) > 64f) plan.Route.Clear();
            if (plan.Route.Count == 0 && Time.time >= plan.NextRoute) plan.NextRoute = Time.time;
            Route(body, start, station, bounds, plan);
            return plan.Route.Count > 0 && Vector3.Distance(plan.RouteEnd, station) < 12f;
        }
        internal static bool TryVehicleGunStation(Mookopter body, BossObservation memory, KopterPlan plan, Bounds bounds, out Vector3 station)
        {
            station = Position(body);
            if (plan.VehicleTarget == null) return false;
            Vector3 start = Position(body); float best = float.PositiveInfinity;
            float y = memory.Aim.y + 8f - (Muzzle(body).y - body.Y);
            float distance = VehicleStandOff(body);
            int preferred = plan.Side == 0 ? -plan.Facing : plan.Side;
            foreach (int side in new[] { preferred, -preferred })
            {
                Vector3 candidate = new Vector3(memory.Aim.x + side * distance, y, 0f);
                if (!ValidPoint(candidate) || !Lane(body, candidate, memory.Aim.x)) continue;
                float score = Vector3.Distance(start, candidate) + Risk(bounds, candidate - start) * 40f + (side == preferred ? 0f : 24f);
                if (score < best) { best = score; station = candidate; }
            }
            return !float.IsPositiveInfinity(best);
        }

        private static void BeginBurst(KopterPlan plan, int sweep, float sweepY)
        {
            plan.Sweep = sweep; plan.SweepY = sweepY; plan.Burst = true; plan.BurstAt = Time.time;
            plan.Cycles++; plan.PendingFire = true;
        }

        private static void Decide(Mookopter body, BossObservation memory, KopterPlan plan)
        {
            TrackVehicleTarget(body, memory, plan);
            Vector3 start = Position(body);
            Bounds bounds = BossController.BodyBounds(body);
            TankChaingun weapon = (TankChaingun)body.weapon;
            // BossController.Update and GetInput can both replan before RunAI consumes this request.
            plan.PendingFire = plan.PendingFire && plan.Burst && !weapon.IsFiring() && memory.Visible &&
                Plugin.Settings.Has(body, Enhancement.Attack) && Time.time - plan.BurstAt <= 0.3f;
            plan.Flags = 0; plan.Evading = false;
            plan.Aim = memory.Player >= 0 ? memory.Aim : start;
            bool attack = Plugin.Settings.Has(body, Enhancement.Attack), pursuit = Plugin.Settings.Has(body, Enhancement.Pursuit);
            bool vehicleTarget = plan.VehicleTarget != null;
            bool vehicleBombApproach = false; Vector3 bombStation = start;
            if (vehicleTarget && attack && !plan.Burst && !body.weapon.IsFiring())
            {
                bool bombNow = Bomb(body, memory);
                bool reachable = TryVehicleBombStation(body, memory, plan, bounds, out bombStation);
                vehicleBombApproach = bombNow || reachable;
                if (!reachable) bombStation = start;
            }
            Vector3 desired = start;
            if (!pursuit || plan.Burst || body.weapon.IsFiring() || Mathf.Abs(memory.Velocity.x) > 48f ||
                Vector3.Distance(memory.Position, plan.ApproachTarget) > 64f) plan.Approaching = false;
            float gunOffset = Muzzle(body).y - body.Y;
            float level = plan.Aim.y + 8f - gunOffset;
            if (!memory.Visible || Mathf.Abs(start.y - level) > 96f || Mathf.Abs(start.x - plan.Aim.x) > 320f)
            { plan.Flanking = false; plan.NextFlank = Time.time + 4f; }
            Gather(body, bounds);
            RiderPlan(body, plan, bounds);
            if (memory.Player >= 0)
            {
                float separation = plan.Aim.x - start.x;
                // Finish a native turn before choosing another one. Crossing directly
                // under the hull is not enough reason to reverse the gun again.
                if (plan.Facing == 0 || body.actionState == ActionState.Turning || body.weapon.IsFiring())
                    plan.Facing = body.facingDirection;
                else if (Mathf.Abs(separation) > 64f) plan.Facing = separation > 0f ? 1 : -1;
                if (plan.Side == 0 || Mathf.Abs(plan.Aim.x - start.x) > 320f)
                { plan.Side = -plan.Facing; plan.NextFlank = Time.time + 4f; }
                if (!plan.Flanking && !plan.Approaching && !plan.Detouring && Mathf.Abs(separation) > 64f && Mathf.Sign(separation) == plan.Side)
                { plan.Side = -(int)Mathf.Sign(separation); plan.NextFlank = Time.time + 4f; }
                if (pursuit) desired = new Vector3(plan.Aim.x + plan.Side * (attack && vehicleTarget ? VehicleStandOff(body) : AttackDistance()), level, 0f);
                if (plan.Approaching) desired = plan.Approach;
                if (vehicleBombApproach) desired = bombStation;
                if (plan.Burst && !body.weapon.IsFiring() && Time.time - plan.BurstAt > 0.3f)
                { plan.Burst = false; plan.NextBurst = Time.time; }
                if (attack && memory.Visible)
                {
                    if (plan.Burst || body.weapon.IsFiring())
                    {
                        // Only aircraft movement sweeps the native horizontal bullets.
                        TankChaingun gun = weapon;
                        int warmup = gun.chaingunFiringFrameCount * gun.chaingunFiringWindupSpins;
                        bool spinning = gun.frame < warmup;
                        Vector3 intercept = Intercept(body, memory, ShotDelay(gun) + 0.2f);
                        float phase = spinning ? 0f : Mathf.Clamp01((gun.frame - warmup) / (float)(gun.chaingunFiringFrameCount * Mathf.Max(1, gun.chainGunFireLimit - 1)));
                        desired.x = pursuit ? plan.Aim.x + plan.Side * (vehicleTarget ? VehicleStandOff(body) : AttackDistance()) : start.x;
                        desired.y = Finishing(gun) ? level : intercept.y + 8f - gunOffset + plan.Sweep * Mathf.Lerp(14f, -14f, phase);
                        plan.SweepY = desired.y;
                        plan.Aim = Intercept(body, memory, 0f);
                    }
                    else if (vehicleBombApproach)
                    {
                        desired = bombStation;
                        if (Bomb(body, memory)) plan.Flags |= 2;
                    }
                    else if (Time.time >= plan.NextBurst && (float)fireDelay.GetValue(body.weapon) <= 0f && !plan.Flanking)
                    {
                        if (vehicleTarget)
                        {
                            Vector3 station;
                            if (TryVehicleGunStation(body, memory, plan, bounds, out station))
                            {
                                desired = station; plan.Flanking = plan.Approaching = false;
                                float wait = ShotDelay(weapon), forward = (plan.Aim.x - Muzzle(body).x) * body.facingDirection;
                                if (Mathf.Abs(start.x - station.x) <= 32f && forward > 64f && forward < 440f &&
                                    Mathf.Abs(start.y - station.y) <= 6f + 48f * wait && body.CanFire() && Clear(body, start, station, bounds))
                                {
                                    BeginBurst(plan, 0, start.y);
                                }
                            }
                        }
                        else
                        {
                            Vector3 station; int sweep;
                            if (Station(body, memory, plan, bounds, pursuit, out station, out sweep))
                            {
                                desired = station;
                                // Keep the terrain-selected firing side during its
                                // approach instead of switching back to the other
                                // pursuit goal and repeatedly discarding A*.
                                if (pursuit && !plan.Flanking && Mathf.Abs(memory.Velocity.x) <= 48f)
                                {
                                    plan.Side = (int)Mathf.Sign(station.x - memory.Aim.x);
                                    plan.Approach = station; plan.ApproachTarget = memory.Position; plan.Approaching = true;
                                }
                                float wait = ShotDelay(weapon), forward = (plan.Aim.x - body.X) * body.facingDirection;
                                if (forward > 64f && forward < 280f && Mathf.Abs(start.y - station.y) <= 6f + 48f * wait &&
                                    body.CanFire() && Clear(body, start, station, bounds))
                                {
                                    BeginBurst(plan, sweep, start.y);
                                }
                            }
                        }
                    }
                    if (Bomb(body, memory) && (!vehicleTarget || vehicleBombApproach || plan.Burst || body.weapon.IsFiring())) plan.Flags |= 2;
                }
            }
            else { plan.Burst = false; plan.Facing = body.facingDirection; }
            if (Mathf.Abs(memory.Velocity.x) > 48f)
            { plan.Flanking = false; plan.NextFlank = Time.time + 4f; }
            if (pursuit && memory.Visible && !vehicleTarget && !plan.Approaching && !plan.Burst && !body.weapon.IsFiring())
                desired = Flank(body, memory, plan, desired, level, bounds);
            // Lead the moving attack station to offset the native spring's lag;
            // the gun's aim and projectile behavior remain independent.
            if (pursuit) desired.x += memory.Velocity.x * 0.3f;
            desired = KeepDistanceForPlan(body, desired, bounds, plan);
            desired = Route(body, start, desired, bounds, plan);
            plan.Goal = Steer(body, start, desired, bounds, plan, pursuit ? 64f : 32f);
            // A clear local firing opportunity can preheat during an evasive move
            // or a flank; reaching the full ideal station is not a prerequisite.
            if (attack && memory.Visible && !vehicleTarget && !plan.Burst && !weapon.IsFiring() &&
                Time.time >= plan.NextBurst && (float)fireDelay.GetValue(weapon) <= 0f && body.CanFire())
            {
                Vector3 intercept = Intercept(body, memory, ShotDelay(weapon));
                float forward = (intercept.x - Muzzle(body).x) * body.facingDirection;
                if (forward > 32f && forward < 320f &&
                    Mathf.Abs(intercept.y + 8f - Muzzle(body).y) <= 12f + 48f * ShotDelay(weapon) &&
                    Lane(body, start, intercept.x))
                {
                    plan.Flanking = plan.Approaching = false;
                    plan.Sweep = 0; plan.Burst = plan.PendingFire = true; plan.BurstAt = Time.time; plan.Cycles++;
                }
            }
            FinishFlags(plan);
        }

        private static void FinishFlags(KopterPlan plan)
        {
            if (plan.PendingFire) plan.Flags |= 1;
            if (plan.Facing > 0) plan.Flags |= 4;
            if (plan.Evading) plan.Flags |= 8;
        }

        private static bool Station(Mookopter body, BossObservation memory, KopterPlan plan, Bounds bounds, bool pursuit, out Vector3 station, out int sweep)
        {
            Vector3 start = Position(body); station = start; sweep = 0; float best = float.PositiveInfinity;
            Vector3 intercept = Intercept(body, memory, ShotDelay((TankChaingun)body.weapon) + 0.2f);
            float level = intercept.y + 8f - (Muzzle(body).y - body.Y);
            bool floor = Physics.Raycast(memory.Position + Vector3.up * 8f, Vector3.down, 24f, Map.groundLayer);
            bool ceiling = Physics.Raycast(memory.Position + Vector3.up * 8f, Vector3.up, 32f, Map.groundLayer);
            int preference = plan.Cycles % 3 == 2 ? 0 : floor && !ceiling ? 1 : ceiling && !floor ? -1 : plan.Sweep == 1 ? -1 : 1;
            float distance = AttackDistance();
            foreach (int direction in new[] { preference, -preference, 0 })
                foreach (float offset in new[] { -distance, distance, -(distance + 56f), distance + 56f,
                    -Mathf.Max(Settings.MinimumKopterAttackDistance, distance - 56f), Mathf.Max(Settings.MinimumKopterAttackDistance, distance - 56f) })
                {
                    Vector3 candidate = new Vector3(pursuit ? memory.Aim.x + offset : start.x, level + direction * 14f, 0f);
                    if (!pursuit && offset != -distance) continue;
                    Vector3 finish = new Vector3(candidate.x, level - direction * 14f, 0f);
                    if (!Clear(body, candidate, finish, bounds) || !Lane(body, candidate, intercept.x)) continue;
                    float score = Vector3.Distance(start, candidate) + (direction != preference ? 18f : 0f) +
                        (Mathf.Sign(offset) != plan.Side ? 160f : 0f) + Risk(bounds, candidate - start) * 40f;
                    if (score < best) { best = score; station = candidate; sweep = direction; }
                }
            return !float.IsPositiveInfinity(best);
        }

        private static Vector3 Flank(Mookopter body, BossObservation memory, KopterPlan plan, Vector3 desired, float level, Bounds bounds)
        {
            Vector3 start = Position(body);
            if (!plan.Flanking && !plan.Detouring && Time.time >= plan.NextFlank && Mathf.Abs(start.y - level) < 48f && Mathf.Abs(start.x - memory.Aim.x) < 280f)
            {
                plan.NextFlank = Time.time + 4f;
                foreach (float offset in new[] { 80f, -80f, 128f, -128f })
                {
                    Vector3 lift = new Vector3(start.x, level + offset, 0f);
                    Vector3 across = new Vector3(memory.Aim.x - plan.Side * AttackDistance(), lift.y, 0f);
                    Vector3 end = new Vector3(across.x, level, 0f);
                    if (!Clear(body, start, lift, bounds) || !Clear(body, lift, across, bounds) || !Clear(body, across, end, bounds)) continue;
                    plan.Side = -plan.Side; plan.FlankY = lift.y; plan.FlankStage = 0; plan.Flanking = true; plan.Detouring = false;
                    break;
                }
            }
            if (!plan.Flanking) return desired;
            if (plan.FlankStage == 0 && Mathf.Abs(start.y - plan.FlankY) < 12f) plan.FlankStage = 1;
            if (plan.FlankStage == 1 && Mathf.Abs(start.x - memory.Aim.x - plan.Side * AttackDistance()) < 20f)
            { plan.Flanking = false; plan.NextFlank = Time.time + 4f; return new Vector3(memory.Aim.x + plan.Side * AttackDistance(), level, 0f); }
            return new Vector3(plan.FlankStage == 0 ? start.x : memory.Aim.x + plan.Side * AttackDistance(), plan.FlankY, 0f);
        }

        private static Vector3 Route(Mookopter body, Vector3 start, Vector3 desired, Bounds bounds, KopterPlan plan)
        {
            if (!BossController.Segment(body, start, start, bounds))
            {
                plan.Route.Clear(); plan.Detouring = false;
                return desired;
            }
            if (Clear(body, start, desired, bounds))
            { plan.Route.Clear(); plan.Detouring = false; return desired; }
            if (Vector3.Distance(desired, plan.RouteAim) > 64f) plan.Route.Clear();
            while (plan.Route.Count > 0 && Vector3.Distance(start, plan.Route[0]) < 12f) plan.Route.RemoveAt(0);
            if (plan.Route.Count > 0 && !Clear(body, start, plan.Route[0], bounds)) plan.Route.Clear();
            if (plan.Route.Count == 0 && Time.time >= plan.NextRoute)
            {
                plan.NextRoute = Time.time + 0.35f; plan.RouteAim = desired;
                // Local A*: check whole-hull edges in all directions, including descending
                // around roofs. A distant goal advances through successive local routes.
                const int width = 33, middle = width / 2, count = width * width;
                int root = middle * width + middle, nearest = root, finish = -1;
                float[] cost = new float[count]; int[] parent = new int[count]; byte[] state = new byte[count];
                for (int i = 0; i < count; i++) { cost[i] = float.PositiveInfinity; parent[i] = -1; }
                cost[root] = 0f; state[root] = 1;
                for (int search = 0; search < 512; search++)
                {
                    int node = -1; float best = float.PositiveInfinity;
                    for (int i = 0; i < count; i++) if (state[i] == 1)
                    {
                        Vector3 p = start + new Vector3((i % width - middle) * 32f, (i / width - middle) * 32f, 0f);
                        float score = cost[i] + Vector3.Distance(p, desired);
                        if (score < best) { best = score; node = i; }
                    }
                    if (node < 0) break;
                    state[node] = 2;
                    Vector3 point = start + new Vector3((node % width - middle) * 32f, (node / width - middle) * 32f, 0f);
                    Vector3 near = start + new Vector3((nearest % width - middle) * 32f, (nearest / width - middle) * 32f, 0f);
                    if (Vector3.Distance(point, desired) < Vector3.Distance(near, desired)) nearest = node;
                    if (Vector3.Distance(point, desired) < 96f && Clear(body, point, desired, bounds)) { finish = node; break; }
                    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
                    {
                        int nx = node % width + x, ny = node / width + y;
                        if (x == 0 && y == 0 || nx < 0 || nx >= width || ny < 0 || ny >= width) continue;
                        int next = ny * width + nx;
                        float distance = x != 0 && y != 0 ? 45.255f : 32f, nextCost = cost[node] + distance;
                        if (state[next] == 2 || nextCost >= cost[next]) continue;
                        Vector3 target = point + new Vector3(x * 32f, y * 32f, 0f);
                        if (!Clear(body, point, target, bounds)) continue;
                        cost[next] = nextCost; parent[next] = node; state[next] = 1;
                    }
                }
                if (finish >= 0) plan.Route.Add(desired);
                for (int node = finish >= 0 ? finish : nearest; node != root && node >= 0; node = parent[node])
                {
                    Vector3 point = start + new Vector3((node % width - middle) * 32f, (node / width - middle) * 32f, 0f);
                    plan.Route.Insert(0, point);
                }
            }
            plan.Detouring = plan.Route.Count > 0;
            if (!plan.Detouring) return start;
            plan.Waypoint = plan.Route[0]; plan.RouteEnd = plan.Route[plan.Route.Count - 1];
            return plan.Waypoint;
        }

        private static bool Hostile(Mookopter body, int player)
        { return SkillThreats.Hostile(body, player); }

        private static IEnumerable<Projectile> ThreatProjectiles()
        {
            foreach (Projectile projectile in Map.projectiles) yield return projectile;
            // RemoteRocket.CheckSpawnPoint skips native registration. Read the
            // actual controlled projectile without changing its native lifecycle.
            for (int player = 0; player < 4; player++)
            {
                if (HeroController.players[player] == null || HeroController.players[player].character == null) continue;
                Projectile remote = HeroController.players[player].character.remoteProjectile;
                if (remote != null && !Map.projectiles.Contains(remote)) yield return remote;
            }
        }

        private static float ProjectileRadius(Projectile projectile)
        {
            // BulletGuidedRobrocop.HitUnits uses an eight-pixel reach for both heroes.
            if (projectile is BulletGuidedRobrocop) return Mathf.Max(8f, projectile.projectileSize);
            Rocket rocket = projectile as Rocket;
            return Mathf.Max(4f, rocket == null ? projectile.projectileSize : Mathf.Max(projectile.projectileSize, rocket.range * 1.5f));
        }

        private static void Gather(Mookopter body, Bounds bounds)
        {
            PruneMachinegunProjectiles();
            threats.Clear();
            PlayerSkillThreats.Areas.Clear();
            if (!Plugin.Settings.Has(body, Enhancement.Evasion)) return;
            PlayerSkillThreats.Gather(body);
            Vector3 center = bounds.center; center.z = 0f;
            foreach (Projectile p in ThreatProjectiles())
            {
                if (p == null || !p.enabled || !p.gameObject.activeInHierarchy || p.damage <= 0 || !Threatening(body, p) || p.life <= 0f ||
                    Vector3.SqrMagnitude(Position(p) - center) > 450f * 450f) continue;
                Vector3 end = Position(p) + new Vector3(p.xI, p.yI, 0f) * Mathf.Min(0.45f, p.life);
                BulletGuidedRobrocop guided = p as BulletGuidedRobrocop;
                // Its native path can turn toward the lock every 0.1 seconds.
                if (guided != null && guided.targetUnits != null && guided.targetUnits.Contains(body))
                    end = Vector3.MoveTowards(Position(p), Position(body),
                        Mathf.Max(guided.projSpeed, new Vector2(p.xI, p.yI).magnitude) * Mathf.Min(0.45f, p.life));
                RaycastHit wall;
                if (Physics.Linecast(Position(p), end, out wall, Map.groundLayer | Map.fragileLayer)) { end = wall.point; end.z = 0f; }
                float weight = guided == null ? 1f : 2.5f;
                threats.Add(new KopterThreat(Position(p), end, ProjectileRadius(p), weight));
            }
            foreach (Grenade g in Map.grenades)
            {
                if (g == null || !g.enabled || !g.gameObject.activeInHierarchy || !Hostile(body, g.playerNum) || !SkillThreats.Dangerous(g) || g.life > 0.8f ||
                    Vector3.SqrMagnitude(new Vector3(g.X, g.Y, 0f) - center) > 320f * 320f) continue;
                float time = Mathf.Clamp(g.life, 0f, 0.5f);
                Vector3 point = new Vector3(g.X + g.xI * time, g.Y + g.yI * time - 300f * g.gravityM * time * time, 0f);
                RaycastHit hit;
                if (Physics.Linecast(new Vector3(g.X, g.Y, 0f), point, out hit, Map.groundLayer)) point = hit.point;
                point.z = 0f;
                threats.Add(new KopterThreat(point, point, g.range * 1.5f));
            }
            for (int i = 0; i < 4; i++)
            {
                if (!Targets.Available(body.playerNum, i)) continue;
                TestVanDammeAnim hero = HeroController.players[i].character;
                Vector3 origin = Position(hero) + Vector3.up * (hero.height * 0.5f);
                if (Vector3.Distance(origin, center) > 360f || !BossController.Sight(body, Position(body), Position(hero))) continue;
                int facing = hero.transform.localScale.x >= 0f ? 1 : -1;
                bool special = hero.special;
                foreach (FieldInfo field in specials) special |= (bool)field.GetValue(hero);
                if (hero.fire || special)
                    threats.Add(new KopterThreat(origin, origin + Vector3.right * facing * 360f, special ? 22f : 10f, 0.25f));
                if ((bool)melee.GetValue(hero) || (bool)dash.GetValue(hero) || special)
                {
                    Vector3 reach = new Vector3(Mathf.Clamp((hero.xI + hero.xIAttackExtra) * 0.3f, -96f, 96f), Mathf.Clamp(hero.yI * 0.3f, -48f, 48f), 0f);
                    threats.Add(new KopterThreat(origin, origin + reach + Vector3.right * facing * 24f, special ? 64f : 36f));
                }
            }
        }

        private static float Risk(Bounds body, Vector3 shift)
        {
            body.center += shift; body.center = new Vector3(body.center.x, body.center.y, 0f);
            float risk = Mathf.Max(0f, (32f - PlayerSkillThreats.Clearance(body)) / 32f);
            foreach (KopterThreat threat in threats)
            {
                Vector3 delta = threat.End - threat.Start;
                float fraction = delta.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(body.center - threat.Start, delta) / delta.sqrMagnitude) : 0f;
                Vector3 distance = body.center - (threat.Start + delta * fraction);
                float x = distance.x / (body.extents.x + threat.Radius + 4f), y = distance.y / (body.extents.y + threat.Radius + 4f);
                float separation = x * x + y * y;
                if (separation < 9f) risk += threat.Weight / (0.25f + separation);
            }
            return risk;
        }

        private static Vector3 Steer(Mookopter body, Vector3 start, Vector3 desired, Bounds bounds, KopterPlan plan, float reach)
        {
            float currentRisk = Risk(bounds, Vector3.zero), best = float.PositiveInfinity;
            Vector3 chosen = start;
            // Continuous distance rewards escaping a lane even before the whole hull is clear.
            for (int y = -2; y <= 2; y++) for (int x = -1; x <= 1; x++)
            {
                float height = Mathf.Abs(y) == 1 ? 8f : currentRisk > 0.5f ? 32f : 16f;
                Vector3 step = new Vector3(x * 32f, Mathf.Sign(y) * height);
                if (y == 0) step.y = 0f;
                if (currentRisk < 0.5f)
                {
                    if (x != 0) step.x = x * Mathf.Min(reach, Mathf.Abs(desired.x - start.x));
                    if (y != 0) step.y = Mathf.Sign(y) * Mathf.Min(height, Mathf.Abs(desired.y - start.y));
                }
                Vector3 candidate = start + step;
                if (!Clear(body, start, candidate, bounds)) continue;
                Vector3 drift = new Vector3(body.xI, body.yI, 0f) * 0.12f;
                float risk = Risk(bounds, step * 0.7f + drift);
                float score = Vector3.Distance(candidate, desired) + risk * 100f;
                if (Plugin.Settings.Has(body, Enhancement.Attack) && (plan.Burst || body.weapon.IsFiring()))
                    score += Mathf.Min(48f, Mathf.Max(0f, Mathf.Abs(plan.Aim.y + 8f - Muzzle(body).y - step.y) - 12f));
                if (Time.time < plan.EvadeUntil && currentRisk > 0.5f) score -= Vector3.Dot(step.normalized, plan.Escape) * 16f;
                if (score < best) { best = score; chosen = candidate; }
            }
            if ((chosen - start).sqrMagnitude < 0.01f && !BossController.Segment(body, start, start, bounds))
            {
                // Coarse flight steps can all deepen an existing overlap. Search fine offsets
                // only while embedded, and let the swept collision check require progress out.
                for (int x = -64; x <= 64; x += 8) for (int y = -32; y <= 32; y += 2)
                {
                    if (x == 0 && y == 0) continue;
                    Vector3 step = new Vector3(x, y, 0f), candidate = start + step;
                    if (!Clear(body, start, candidate, bounds)) continue;
                    Vector3 drift = new Vector3(body.xI, body.yI, 0f) * 0.12f;
                    float risk = Risk(bounds, step * 0.7f + drift);
                    float score = Vector3.Distance(candidate, desired) + risk * 100f;
                    if (Plugin.Settings.Has(body, Enhancement.Attack) && (plan.Burst || body.weapon.IsFiring()))
                        score += Mathf.Min(48f, Mathf.Max(0f, Mathf.Abs(plan.Aim.y + 8f - Muzzle(body).y - step.y) - 12f));
                    if (Time.time < plan.EvadeUntil && currentRisk > 0.5f) score -= Vector3.Dot(step.normalized, plan.Escape) * 16f;
                    if (score < best) { best = score; chosen = candidate; }
                }
            }
            plan.Evading = currentRisk > 0.5f && Risk(bounds, chosen - start) < currentRisk;
            if (plan.Evading)
            { plan.Escape = (chosen - start).normalized; plan.EvadeUntil = Time.time + 0.3f; }
            return chosen;
        }

        internal static bool Input(MookopterPolyAI ai, ref bool left, ref bool right, ref bool up, ref bool down,
            ref bool fire, ref bool special1, ref bool special4)
        {
            Mookopter body = ai.GetComponent<Mookopter>();
            if (!BossController.Applicable(body) || !Active(body) || !ai.enabled) { Forget(body); return false; }
            BossObservation memory = BossController.Observe(body);
            if (memory == null || memory.Npc) { Forget(body); return false; }
            if (BossController.Owns(body)) Update(body, memory);
            KopterPlan plan;
            if (!Plans.TryGetValue(body, out plan) || plan.Owner != body.Owner || !body.IsMine && Time.time - plan.ReceivedAt > 1f) return false;
            Vector3 start = Position(body), delta = plan.Goal - start;
            left = right = up = down = fire = special1 = special4 = false;
            Bounds bounds = BossController.BodyBounds(body);
            Vector3 step = start + new Vector3(Mathf.Clamp(delta.x, -8f, 8f), Mathf.Clamp(delta.y, -6f, 6f), 0f);
            if (Clear(body, start, step, bounds))
            { left = delta.x < -3f; right = delta.x > 3f; up = delta.y > 3f; down = delta.y < -3f; }
            if (body.actionState == ActionState.Turning) left = right = false;
            else if (plan.Facing != body.facingDirection && !body.weapon.IsFiring())
            { left = plan.Facing < 0; right = plan.Facing > 0; }
            // Flight is driven by Motion even during turning. Ordinary travel must
            // not restart a turn or interrupt a burst through Tank.RunInput.
            special4 = (plan.Facing == body.facingDirection || body.weapon.IsFiring()) &&
                (left && body.facingDirection > 0 || right && body.facingDirection < 0);
            fire = plan.PendingFire; plan.PendingFire = false;
            special1 = (plan.Flags & 2) != 0;
            return true;
        }

        internal static void Motion(Mookopter body)
        {
            KopterPlan plan;
            if (!Plans.TryGetValue(body, out plan) || plan.Owner != body.Owner || !BossController.Applicable(body) ||
                !BossController.Owns(body) || !body.GetComponent<MookopterPolyAI>().enabled || !Active(body)) return;
            Vector3 start = Position(body);
            Vector3 goal = start + new Vector3(Mathf.Clamp(plan.Goal.x - start.x, -64f, 64f), Mathf.Clamp(plan.Goal.y - start.y, -32f, 32f), 0f);
            if (!Clear(body, start, goal, BossController.BodyBounds(body)))
            { goal = start; body.xI = body.yI = 0f; }
            // Native spring movement follows the new goal, without retaining an old opposite command.
            targetX.SetValue(body, goal.x); targetY.SetValue(body, goal.y);
        }

        [AllowedRPC]
        private static void Receive(NID id, Vector3 goal, Vector3 aim, int flags)
        {
            if (Connect.IsOffline || id.Sid != Connect.SessionID || RPCController.CurrentRPC == null) return;
            Mookopter body = Registry.GetObject(id) as Mookopter;
            if (body != null && body.Nid == id) Accept(body, RPCController.LastSender, goal, aim, flags);
        }
        internal static bool Accept(Mookopter body, PID sender, Vector3 goal, Vector3 aim, int flags)
        {
            if (!BossController.Applicable(body) || !BossController.Matching(body, false) || !Active(body) || body.IsMine || sender != (body.Owner == PID.TargetServer ? PID.ServerID : body.Owner) ||
                sender == null || (flags & ~31) != 0 || !ValidPoint(goal) || !ValidPoint(aim)) return false;
            KopterPlan plan;
            if (!Plans.TryGetValue(body, out plan) || plan.Owner != body.Owner)
            { plan = new KopterPlan { Owner = body.Owner }; Plans[body] = plan; }
            plan.Goal = goal; plan.Aim = aim; plan.Flags = flags; plan.Facing = (flags & 4) != 0 ? 1 : -1;
            plan.PendingFire |= (flags & 1) != 0; plan.ReceivedAt = Time.time;
            return true;
        }
        private static bool ValidPoint(Vector3 value)
        {
            return !float.IsNaN(value.x) && !float.IsNaN(value.y) && value.z == 0f &&
                value.x >= 0f && value.y >= 0f && value.x <= Map.Width * 16f && value.y <= Map.Height * 16f;
        }
        internal static void Forget(Mookopter body) { if (body != null) Plans.Remove(body); }
        internal static void Reset() { Plans.Clear(); threats.Clear(); machinegunCandidates.Clear(); returnedMachinegunBullets.Clear(); }
    }
    [HarmonyPatch(typeof(Projectile), "RunProjectile")]
    internal static class KopterMachinegunProjectileTracking
    {
        private static void Prefix(Projectile __instance) { KopterController.TrackMachinegunProjectile(__instance); }
        private static void Postfix(Projectile __instance) { KopterController.CompleteMachinegunProjectile(__instance); }
    }
    [HarmonyPatch(typeof(Projectile), "CheckSpawnPoint")]
    internal static class KopterMachinegunSpawnTracking
    {
        private static void Prefix(Projectile __instance) { KopterController.TrackMachinegunProjectile(__instance); }
        private static void Postfix(Projectile __instance) { KopterController.CompleteMachinegunProjectile(__instance); }
    }
    [HarmonyPatch(typeof(TankChaingun), "ChangeChaingunFrame")]
    internal static class KopterBurstCooldown
    {
        private static void Postfix(TankChaingun __instance) { KopterController.UpdateWeaponFrame(__instance); }
    }
    [HarmonyPatch(typeof(TankWeapon), "Fire")]
    internal static class KopterWarmup
    {
        private static void Postfix(TankWeapon __instance) { KopterController.BeginWarmup(__instance); }
    }
    [HarmonyPatch(typeof(DisableWhenOffCamera), "Update")]
    internal static class KopterKeepAwake
    {
        private static bool Prefix(DisableWhenOffCamera __instance)
        {
            Mookopter body = __instance.GetComponent<Mookopter>(); BossObservation memory;
            if (body == null || !Plugin.Enabled || !BossController.Matching(body, true) ||
                body.health <= 0 || body.beingControlledByTriggerAction || !body.gameObject.activeInHierarchy) return true;
            bool tracking = Plugin.Settings.Has(body, Enhancement.Pursuit) &&
                BossController.Observations.TryGetValue(body, out memory) && memory.Owner == body.Owner &&
                Targets.Available(body.playerNum, memory.Player);
            if (!tracking && !KopterController.IncomingProjectile(body)) return true;
            // Native camera culling disables both movement and sensing, so their Update
            // hooks cannot wake a tracked or threatened aircraft. Restore only camera sleep.
            if (__instance.DidDisable && !body.enabled) __instance.Enable();
            if (!BossController.Applicable(body) || !body.GetComponent<MookopterPolyAI>().enabled) return true;
            __instance.RunForceExtents();
            return false;
        }
    }

    [HarmonyPatch(typeof(MookopterPolyAI), "GetInput")]
    internal static class KopterInput
    {
        private static bool Prefix(MookopterPolyAI __instance, ref bool left, ref bool right, ref bool up, ref bool down,
            ref bool jump, ref bool fire, ref bool special1, ref bool special2, ref bool special3, ref bool special4, ref bool climbButton)
        {
            if (!KopterController.Input(__instance, ref left, ref right, ref up, ref down, ref fire, ref special1, ref special4)) return true;
            jump = special2 = special3 = climbButton = false;
            return false;
        }
    }
    [HarmonyPatch(typeof(Mookopter), "RunInput")]
    internal static class KopterMotion
    {
        private static void Postfix(Mookopter __instance) { KopterController.Motion(__instance); }
    }
}
