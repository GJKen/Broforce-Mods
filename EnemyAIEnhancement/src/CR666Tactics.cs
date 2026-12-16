using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using UnityEngine;

namespace EnemyAIEnhancement
{
    internal sealed class CR666Plan
    {
        internal readonly CombatThreats Threats = new CombatThreats();
        internal float NextThreatCheck, EscapeUntil, NextPursuitJump, NextGuidedJump;
        internal float LauncherHoldUntil;
        internal Vector3 Escape;
        internal Vector3 Landing;
        internal int GuidedEscapeDirection, GuidedJumpCount;
        internal bool HasLanding, Airborne, GuidedJumpStarted;
        internal float NextRetreatCheck, NextEscapeJump, NextEscapeLog, NextRouteSearch, MoveCheckAt, MoveX, BlockedUntil;
        internal float SearchX, SearchY, LaunchRisk, LaunchStop, BlockedX, MoveStop, JumpStartedAt, FailedJumpX, FailedJumpUntil;
        internal int MoveColumn = int.MinValue, BlockedColumn = int.MinValue, SearchCursor;
        internal int BlockedDirection, FailedJumpDirection;
        internal ActionObject MeleeMove, HighJump, LaunchMove, TrackedJump;
        internal GridPoint LaunchTarget;
        internal bool LaunchSuper;
        internal string LastEscapeRejection;
        internal int SampleHealth, HitCount, ForcedCursor;
        internal float HitSince, LastHit, NextForcedCheck, ForcedCheckAt, ForcedProgressAt;
        internal Vector3 HitMin, HitMax, ForcedStart, ForcedProgress;
        internal bool SampledHealth, Forced, ForcedRiseFirst;
        internal float FailedLeftUntil, FailedRightUntil, BlockedLeftUntil, BlockedRightUntil;
    }

    internal struct CR666Input
    {
        internal bool Left, Right, Fire;
        internal float Velocity;
    }

    internal static class CR666Tactics
    {
        private static readonly Dictionary<DolphLundrenSoldier, bool> fireAttempts = new Dictionary<DolphLundrenSoldier, bool>();

        private static CR666Plan Plan(BossObservation memory)
        {
            if (memory.CR666 == null) memory.CR666 = new CR666Plan();
            return memory.CR666;
        }

        private static BossObservation EscapeMemory(DolphLundrenSoldier body)
        {
            BossObservation memory = BossController.Observe(body);
            // Damage and movement belong to the boss, even without a sensed target.
            if (memory == null && BossController.Applicable(body) && BossController.Owns(body))
            {
                if (!BossController.Observations.TryGetValue(body, out memory))
                {
                    memory = new BossObservation(); memory.Owner = body.Owner;
                    BossController.Observations.Add(body, memory);
                }
            }
            return memory;
        }

        private static void SampleDamage(DolphLundrenSoldier body, CR666Plan plan)
        {
            Vector3 point = new Vector3(body.X, body.Y, 0f);
            bool hit = plan.SampledHealth && body.health < plan.SampleHealth;
            if (!plan.SampledHealth || body.health > plan.SampleHealth || Time.time - plan.LastHit > 1.5f ||
                plan.HitMax.x - plan.HitMin.x >= 24f || plan.HitMax.y - plan.HitMin.y >= 24f)
            {
                plan.HitCount = 0; plan.HitSince = Time.time; plan.HitMin = plan.HitMax = point;
            }
            plan.SampledHealth = true; plan.SampleHealth = body.health;
            plan.HitMin = new Vector3(Mathf.Min(point.x, plan.HitMin.x), Mathf.Min(point.y, plan.HitMin.y), 0f);
            plan.HitMax = new Vector3(Mathf.Max(point.x, plan.HitMax.x), Mathf.Max(point.y, plan.HitMax.y), 0f);
            if (hit)
            {
                if (plan.HitCount == 0) { plan.HitSince = Time.time; plan.HitMin = plan.HitMax = point; }
                plan.HitCount++; plan.LastHit = Time.time;
            }
            if (!plan.Forced && plan.HitCount >= 2 && Time.time - plan.HitSince >= 0.45f &&
                Time.time - plan.LastHit <= 0.6f && plan.HitMax.x - plan.HitMin.x < 24f && plan.HitMax.y - plan.HitMin.y < 24f)
            {
                plan.Forced = true; plan.ForcedStart = point; plan.NextForcedCheck = 0f;
                plan.LaunchMove = plan.TrackedJump = plan.HighJump = null; plan.HasLanding = plan.Airborne = false;
                Debug.Log("[EnemyAIEnhancement] GR666 forced super escape: repeated health loss without travel");
            }
        }

        private static bool EscapeLanding(DolphLundrenSoldier body, CR666Plan plan, Vector3 start, Vector3 landing)
        {
            Bounds shape = Shape(body); shape.center += start - new Vector3(body.X, body.Y, 0f);
            Vector3 shift = landing - start;
            if (shift.magnitude < Mathf.Max(32f, body.HalfWidth * 2f))
            { CR666Terrain.JumpRejection = "insufficient actual escape travel"; return false; }
            bool settled = body.IsOnGround() && landing == new Vector3(body.X, body.Y, 0f);
            for (int stop = -1; stop <= 1; stop++)
            {
                if (!settled && !CR666Terrain.Landing(body, landing + Vector3.right * stop * 4f)) return false;
                Vector3 actual = shift + Vector3.right * stop * 4f;
                Bounds future = shape; future.center += actual;
                if (!plan.Threats.InMelee(shape, actual) && !plan.Threats.Urgent(body, future) &&
                    plan.Threats.Risk(shape, actual) <= Mathf.Max(0.5f, plan.Threats.Risk(shape, Vector3.zero) - 0.1f)) continue;
                CR666Terrain.JumpRejection = "known attack covers landing or steering stop window";
                return false;
            }
            return true;
        }

        private static bool SuperRoute(DolfLundgrenAI ai, CR666Plan plan, Vector3 launch, int column,
            out GridPoint target, out Vector3 landing, out bool riseFirst)
        {
            DolphLundrenSoldier body = ai.GetComponent<DolphLundrenSoldier>();
            target = null; landing = launch; riseFirst = false;
            if (column <= 0 || column >= Map.Width - 1)
            { CR666Terrain.JumpRejection = "destination outside map"; return false; }
            if (FailedJump(plan, launch.x, TargetX(ai, column)))
            { CR666Terrain.JumpRejection = "failed takeoff direction retry delay"; return false; }
            if (CR666Terrain.HighGroundFrom(ai, column, launch, out target, out landing) &&
                EscapeLanding(body, plan, new Vector3(body.X, body.Y, 0f), landing))
            { riseFirst = true; return true; }
            // Super jumps also escape across level ground; an elevated bank is not required.
            for (int rise = 4; rise >= 2; rise -= 2)
            {
                target = new GridPoint(column, Map.GetRow(launch.y) + rise);
                if (CR666Terrain.JumpFrom(ai, target, true, 0f, false, launch, out landing) &&
                    EscapeLanding(body, plan, new Vector3(body.X, body.Y, 0f), landing)) return true;
            }
            return false;
        }

        private static void StartForcedJump(DolfLundgrenAI ai, CR666Plan plan, GridPoint target, Vector3 landing, bool riseFirst)
        {
            QueueSuperJump(ai, target, 0.5f);
            TrackJump(plan, ai.actionQueue[0]); plan.HighJump = riseFirst ? plan.TrackedJump : null;
            plan.ForcedRiseFirst = riseFirst; plan.LaunchMove = null; plan.LaunchTarget = null;
            plan.Landing = landing; plan.HasLanding = true; plan.Airborne = false;
            plan.ForcedProgress = new Vector3(ai.GetComponent<DolphLundrenSoldier>().X, ai.GetComponent<DolphLundrenSoldier>().Y, 0f);
            plan.ForcedProgressAt = Time.time; plan.ForcedCheckAt = Time.time + 0.1f;
            plan.LastEscapeRejection = null;
            Debug.Log("[EnemyAIEnhancement] GR666 forced super escape: native UseSpecial2 queued");
        }

        private static void ForcedFailure(DolfLundgrenAI ai, DolphLundrenSoldier body, CR666Plan plan, string reason)
        {
            if (plan.TrackedJump != null) BlockJump(ai, body, plan);
            if (plan.LaunchMove != null) BlockMove(plan, body, plan.LaunchMove.gridPoint.collumn);
            plan.LaunchMove = plan.HighJump = null; plan.LaunchTarget = null;
            plan.HasLanding = plan.Airborne = false;
            AccessTools.Field(typeof(DolfLundgrenAI), "superJumping").SetValue(ai, false);
            AccessTools.Field(typeof(DolfLundgrenAI), "jumpHeldTime").SetValue(ai, 0f);
            ai.ClearActionQueue(true); ai.AddAction(EnemyActionType.Wait, 0.12f);
            plan.NextForcedCheck = Time.time + 0.1f;
            plan.LastEscapeRejection = reason;
            Debug.Log("[EnemyAIEnhancement] GR666 forced super escape interrupted: " + reason);
        }

        private static bool ForcedEscape(DolfLundgrenAI ai, DolphLundrenSoldier body, CR666Plan plan)
        {
            if (!plan.Forced) return false;
            Vector3 start = new Vector3(body.X, body.Y, 0f);
            ActionObject action = ai.actionQueue.Count == 0 ? null : ai.actionQueue[0];
            if (Time.time >= plan.NextThreatCheck)
            { plan.Threats.Gather(body, Shape(body), null); plan.NextThreatCheck = Time.time + 0.05f; }
            if (plan.TrackedJump != null)
            {
                if (!body.IsOnGround()) plan.Airborne = true;
                if (body.IsOnGround() && plan.Airborne)
                {
                    bool safe = plan.HasLanding && Vector3.Distance(start, plan.Landing) <= 12f &&
                        CR666Terrain.Landing(body, start) && EscapeLanding(body, plan, plan.ForcedStart, start);
                    if (safe)
                    {
                        plan.Forced = false; plan.HitCount = 0; plan.HitMin = plan.HitMax = start;
                        plan.TrackedJump = plan.HighJump = null; plan.HasLanding = plan.Airborne = false;
                        ai.ClearActionQueue(true); ai.AddAction(EnemyActionType.Wait, 0.12f);
                        Debug.Log("[EnemyAIEnhancement] GR666 forced super escape: checked landing reached");
                    }
                    else ForcedFailure(ai, body, plan, "landing missed or danger changed");
                    return true;
                }
                if (body.IsOnGround())
                {
                    if (action != plan.TrackedJump || Time.time - plan.JumpStartedAt > 0.35f)
                    { ForcedFailure(ai, body, plan, "native jump removed before lift-off or no lift-off"); return true; }
                    Vector3 landing;
                    if (!CR666Terrain.JumpRoute(ai, action.gridPoint, true, 0f, plan.ForcedRiseFirst, out landing) ||
                        !EscapeLanding(body, plan, start, landing))
                        ForcedFailure(ai, body, plan, "takeoff route changed: " + CR666Terrain.JumpRejection);
                    else { plan.HasLanding = true; plan.Landing = landing; }
                    return true;
                }
                // Native queue expiry must not lose checked steering in mid-flight.
                if (action != plan.TrackedJump)
                { ai.ClearActionQueue(true); ai.actionQueue.Add(plan.TrackedJump); }
                if (Time.time < plan.ForcedCheckAt) return true;
                plan.ForcedCheckAt = Time.time + 0.1f;
                Vector3 remaining;
                bool progressing = Time.time - plan.ForcedProgressAt < 0.35f || Vector3.Distance(start, plan.ForcedProgress) >= 3f;
                if (progressing && CR666Terrain.RemainingJump(ai, plan.TrackedJump.gridPoint, plan.ForcedRiseFirst, out remaining) &&
                    EscapeLanding(body, plan, plan.ForcedStart, remaining))
                { plan.Landing = remaining; plan.HasLanding = true; }
                else
                {
                    // Stop forcing ascent into a changed roof. Preserve native gravity and momentum.
                    AccessTools.Field(typeof(DolfLundgrenAI), "hasReachApex").SetValue(ai, true);
                    AccessTools.Field(typeof(DolfLundgrenAI), "superJumping").SetValue(ai, false);
                    plan.HasLanding = false; plan.HighJump = null; plan.ForcedRiseFirst = false;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        GridPoint alternative = new GridPoint(body.collumn + side * 4, body.row);
                        if (!CR666Terrain.RemainingJump(ai, alternative, false, out remaining) ||
                            !EscapeLanding(body, plan, plan.ForcedStart, remaining)) continue;
                        plan.TrackedJump.gridPoint = alternative; plan.Landing = remaining; plan.HasLanding = true; break;
                    }
                    plan.LastEscapeRejection = "remaining flight blocked, stalled or landing became dangerous: " + CR666Terrain.JumpRejection;
                    if (Time.time >= plan.NextEscapeLog)
                    { Debug.Log("[EnemyAIEnhancement] GR666 forced super escape: " + plan.LastEscapeRejection); plan.NextEscapeLog = Time.time + 1f; }
                }
                if (Time.time - plan.ForcedProgressAt >= 0.35f)
                { plan.ForcedProgress = start; plan.ForcedProgressAt = Time.time; }
                return true;
            }
            if (!body.IsOnGround() || Special(body)) return true;
            if (plan.LaunchMove != null)
            {
                bool moving = action == plan.LaunchMove;
                float tolerance = Mathf.Max(4f, body.speed * MovementSpeedController.Multiplier(body) * 0.05f);
                if (!moving && Mathf.Abs(body.X - plan.LaunchStop) > tolerance)
                { ForcedFailure(ai, body, plan, "approach removed before checked launch position"); return true; }
                if (moving && Time.time - plan.ForcedProgressAt >= 0.35f)
                {
                    if (Mathf.Abs(body.X - plan.ForcedProgress.x) < 2f)
                    { ForcedFailure(ai, body, plan, "approach has no horizontal progress"); return true; }
                    plan.ForcedProgress = start; plan.ForcedProgressAt = Time.time;
                }
                if (moving && Time.time < plan.ForcedCheckAt) return true;
                plan.ForcedCheckAt = Time.time + 0.1f;
                Vector3 launch = moving ? new Vector3(plan.LaunchStop, body.Y, 0f) : start, landing;
                if (plan.LaunchTarget == null)
                {
                    if (!moving) { plan.LaunchMove = null; plan.NextForcedCheck = 0f; }
                    else if (!Walk(body, launch) || !EscapeLanding(body, plan, plan.ForcedStart, launch))
                        ForcedFailure(ai, body, plan, "alternative walk obstructed or destination became dangerous");
                    return true;
                }
                if (!Walk(body, launch) || !CanMoveToward(body, launch.x) ||
                    !CR666Terrain.JumpFrom(ai, plan.LaunchTarget, true, 0f, plan.ForcedRiseFirst, launch, out landing) ||
                    !EscapeLanding(body, plan, start, landing))
                { ForcedFailure(ai, body, plan, "approach or super route changed: " + CR666Terrain.JumpRejection); return true; }
                if (!moving) StartForcedJump(ai, plan, plan.LaunchTarget, landing, plan.ForcedRiseFirst);
                return true;
            }
            if (Time.time < plan.NextForcedCheck) return true;
            plan.NextForcedCheck = Time.time + 0.1f;
            // Fixed budget: two direct destinations and two approach destinations per slice,
            // at most twelve complete jump simulations, never an unbounded radius scan.
            for (int candidate = 0; candidate < 4; candidate++)
            {
                int cursor = plan.ForcedCursor++ % 144;
                int side = cursor % 2 == 0 ? -1 : 1;
                bool approach = candidate >= 2;
                int distance = 4 + (cursor / 4) % 7;
                int column = body.collumn + side * distance;
                Vector3 launch = start;
                if (approach)
                {
                    int offset = 2 + (cursor / 4) % 4;
                    column = body.collumn + side * offset;
                    if (BlockedMove(plan, body, column))
                    { CR666Terrain.JumpRejection = "blocked approach direction retry delay"; continue; }
                    launch.x = MoveStopX(body, body.X, TargetX(ai, column));
                    if (Mathf.Abs(launch.x - body.X) < 8f || !Walk(body, launch) || !CanMoveToward(body, launch.x))
                    { CR666Terrain.JumpRejection = "approach lacks clear supported travel and edge margin"; continue; }
                }
                GridPoint target; Vector3 landing; bool riseFirst;
                if (!SuperRoute(ai, plan, launch, Map.GetCollumn(launch.x) + side * distance, out target, out landing, out riseFirst)) continue;
                if (!approach) { StartForcedJump(ai, plan, target, landing, riseFirst); return true; }
                ai.ClearActionQueue(true); ai.AddAction(EnemyActionType.Move, new GridPoint(column, body.row), 2f);
                ai.AddAction(EnemyActionType.Wait, 0.12f);
                plan.LaunchMove = ai.actionQueue[0]; plan.LaunchTarget = target; plan.LaunchStop = launch.x;
                plan.ForcedRiseFirst = riseFirst; plan.Landing = landing;
                plan.ForcedProgress = start; plan.ForcedProgressAt = Time.time; plan.ForcedCheckAt = Time.time + 0.1f;
                plan.LastEscapeRejection = null;
                return true;
            }
            plan.LastEscapeRejection = "no safe super route in budget: " + CR666Terrain.JumpRejection;
            if (Time.time >= plan.NextEscapeLog)
            { Debug.Log("[EnemyAIEnhancement] GR666 forced super escape searching: " + plan.LastEscapeRejection); plan.NextEscapeLog = Time.time + 1f; }
            // A safe supported walk can make progress while no super route is available.
            // It remains part of this flow, so Fire/Wait cannot replace it.
            for (int side = -1; plan.ForcedCursor >= 28 && side <= 1; side += 2)
            {
                int column = body.collumn + side * 4;
                Vector3 stop = new Vector3(MoveStopX(body, body.X, TargetX(ai, column)), body.Y, 0f);
                if (BlockedMove(plan, body, column) || !Walk(body, stop) || !CanMoveToward(body, stop.x) ||
                    !EscapeLanding(body, plan, start, stop)) continue;
                ai.ClearActionQueue(true); ai.AddAction(EnemyActionType.Move, new GridPoint(column, body.row), 1f);
                ai.AddAction(EnemyActionType.Wait, 0.12f); plan.LaunchMove = ai.actionQueue[0]; plan.LaunchTarget = null;
                plan.LaunchStop = stop.x; plan.ForcedProgress = start; plan.ForcedProgressAt = Time.time;
                break;
            }
            if (ai.actionQueue.Count == 0) ai.AddAction(EnemyActionType.Wait, 0.12f);
            return true;
        }

        private static bool Eligible(DolfLundgrenAI ai, DolphLundrenSoldier body)
        { return Active(ai, body, Enhancement.Evasion); }

        private static bool Active(DolfLundgrenAI ai, DolphLundrenSoldier body, Enhancement feature)
        {
            return BossController.Applicable(body) && BossController.Matching(body, false) &&
                Plugin.Settings.Has(body, feature) && ai.enabled && ai.mentalState == MentalState.Alerted &&
                !GameModeController.IsLevelFinished() && !(bool)AccessTools.Field(typeof(DolphLundrenSoldier), "searchingAnimation").GetValue(body) &&
                (float)AccessTools.Field(typeof(DolphLundrenSoldier), "reviveTime").GetValue(body) <= 0f;
        }

        private static bool Special(DolphLundrenSoldier body)
        {
            return (bool)AccessTools.Field(typeof(TestVanDammeAnim), "usingSpecial").GetValue(body) ||
                (bool)AccessTools.Field(typeof(TestVanDammeAnim), "usingSpecial2").GetValue(body) ||
                (bool)AccessTools.Field(typeof(TestVanDammeAnim), "usingSpecial3").GetValue(body);
        }

        internal static Vector3 Muzzle(DolphLundrenSoldier body)
        {
            Vector3 point = body.gunSprite.transform.TransformPoint(new Vector3(17f, 18f, 0f));
            point.z = 0f;
            return point;
        }

        internal static float TargetX(DolfLundgrenAI ai, int column)
        // PolymorphicAI.GetTargetX uses the block center, not Map.GetBlocksX's left edge.
        { return Map.GetBlockCenterX(column) + ai.blockOffset; }

        internal static float MoveStopX(DolphLundrenSoldier body, float startX, float targetX)
        {
            float distance = Mathf.Abs(targetX - startX);
            if (distance < body.HalfWidth) return startX;
            float direction = targetX < startX ? -1f : 1f;
            // IsAtActionGridpoint uses a strict half-width test. Include one pixel
            // past its boundary to estimate the first native frame that completes Move.
            return startX + direction * Mathf.Max(0f, distance - body.HalfWidth + 1f);
        }

        internal static bool BeginFireAttempt(DolphLundrenSoldier body)
        {
            if (body == null || !CR666Terrain.Active(body) || !BossController.Owns(body)) return false;
            fireAttempts[body] = false;
            return true;
        }

        internal static void RecordFireAttempt(DolphLundrenSoldier body, bool allowed)
        {
            if (body != null && fireAttempts.ContainsKey(body)) fireAttempts[body] = allowed;
        }

        internal static bool FireSoundAllowed(TestVanDammeAnim body)
        {
            DolphLundrenSoldier soldier = body as DolphLundrenSoldier;
            bool allowed;
            return soldier == null || !fireAttempts.TryGetValue(soldier, out allowed) || allowed;
        }

        internal static void EndFireAttempt(DolphLundrenSoldier body)
        { if (body != null) fireAttempts.Remove(body); }

        internal static void FireOrigin(DolphLundrenSoldier body, ref float x, ref float y)
        {
            if (!Active(body.GetComponent<DolfLundgrenAI>(), body, Enhancement.Attack)) return;
            Vector3 point = Muzzle(body); x = point.x; y = point.y;
        }

        internal static bool AttackTarget(DolphLundrenSoldier body, BossObservation memory)
        {
            return memory != null && !memory.Npc && memory.Visible &&
                Targets.Available(body.playerNum, memory.Player) &&
                BossController.Sight(body, Muzzle(body), memory.Position);
        }

        internal static void MobileInput(DolfLundgrenAI ai, ref bool left, ref bool right, ref bool fire,
            bool special1, bool special2, bool special3, CR666Input received)
        {
            DolphLundrenSoldier body = ai.GetComponent<DolphLundrenSoldier>();
            if (!Active(ai, body, Enhancement.Attack) || special1 || special3 || ai.actionQueue.Count == 0) return;
            EnemyActionType action = ai.actionQueue[0].type;
            if (special2 && action != EnemyActionType.UseSpecial2) return;
            if (action != EnemyActionType.Move && action != EnemyActionType.Jump &&
                action != EnemyActionType.Fire && action != EnemyActionType.Wait &&
                action != EnemyActionType.UseSpecial2) return;
            // Native input synchronization already carries the owner's fire bit.
            // Mirrors consume it after GetInput's movement branch clears fire.
            if (!BossController.Owns(body))
            {
                if (action == EnemyActionType.Fire || action == EnemyActionType.Wait)
                { left = received.Left; right = received.Right; }
                fire = received.Fire; return;
            }
            BossObservation memory = BossController.Observe(body);
            if (!AttackTarget(body, memory)) { fire = false; return; }
            bool forced = memory.CR666 != null && memory.CR666.Forced;
            if (!forced && (action == EnemyActionType.Fire || action == EnemyActionType.Wait))
                CombatMovementInput(ai, body, memory, ref left, ref right);
            // Keep the attack window open across native action transitions.
            fire = true;
        }

        internal static void FaceTarget(DolphLundrenSoldier body)
        {
            if (!body.fire || !Active(body.GetComponent<DolfLundgrenAI>(), body, Enhancement.Attack) ||
                (bool)AccessTools.Field(typeof(TestVanDammeAnim), "usingSpecial").GetValue(body) ||
                (bool)AccessTools.Field(typeof(TestVanDammeAnim), "usingSpecial3").GetValue(body)) return;
            BossObservation memory;
            if (BossController.Observations.TryGetValue(body, out memory) && !memory.Npc && memory.Player >= 0 &&
                (!BossController.Owns(body) || AttackTarget(body, memory)))
            {
                float targetX = BossController.Owns(body) ? memory.Position.x : memory.Aim.x;
                body.ForceFaceDirection(targetX >= body.X ? 1 : -1);
            }
        }

        internal static float RocketWarmup(DolphLundrenSoldier body)
        { return Plugin.Enabled && Plugin.Settings.Has(body, Enhancement.Attack) ? Plugin.Settings.CR666RocketWarmup : 0.5f; }

        internal static bool HoldLauncher(DolphLundrenSoldier body)
        {
            if (!Active(body.GetComponent<DolfLundgrenAI>(), body, Enhancement.Attack) || !BossController.Owns(body)) return false;
            BossObservation memory;
            if (!BossController.Observations.TryGetValue(body, out memory)) return false;
            CR666Plan plan = Plan(memory);
            if (body.fire) { plan.LauncherHoldUntil = Time.time + 0.2f; return false; }
            // Preserve deployment through a brief input gap without requesting a shot.
            return Time.time < plan.LauncherHoldUntil && !Special(body) && AttackTarget(body, memory);
        }

        private static void CombatMovementInput(DolfLundgrenAI ai, DolphLundrenSoldier body, BossObservation memory,
            ref bool left, ref bool right)
        {
            if (!Plugin.Settings.Has(body, Enhancement.Pursuit) || !body.IsOnGround()) return;
            float dx = memory.Aim.x - body.X;
            int direction = Mathf.Abs(dx) < 176f ? (dx == 0f ? -(int)Mathf.Sign(body.transform.localScale.x) : (int)-Mathf.Sign(dx)) :
                Mathf.Abs(dx) > 256f && Mathf.Abs(memory.Aim.y - body.Y) < 48f ? (int)Mathf.Sign(dx) : 0;
            if (direction == 0) return;
            float reach = Mathf.Max(16f, body.speed * MovementSpeedController.Multiplier(body) * 0.15f);
            // Use the remaining supported space when a full lookahead step is too long.
            for (float distance = reach; distance >= 8f; distance -= 8f)
                if (CanMoveToward(body, body.X + direction * distance))
                { left = direction < 0; right = direction > 0; return; }
        }

        private static void Evade(DolfLundgrenAI ai, DolphLundrenSoldier body)
        {
            if (Special(body)) return;
            EnemyActionType action = ai.actionQueue[0].type;
            if (action != EnemyActionType.Fire && action != EnemyActionType.Move &&
                action != EnemyActionType.Wait && action != EnemyActionType.FacePoint) return;
            BossObservation memory = BossController.Observe(body);
            if (memory == null) return;
            CR666Plan plan = Plan(memory);
            if (Time.time < plan.NextThreatCheck) return;
            plan.NextThreatCheck = Time.time + 0.05f;
            Bounds shape = Shape(body);
            plan.Threats.Gather(body, shape, null);
            bool urgent = plan.Threats.Urgent(body, shape);
            if (Time.time < memory.NextEvasion && !urgent && plan.LaunchMove == null) return;
            bool melee = plan.Threats.InMelee(shape, Vector3.zero);
            if (Time.time < plan.NextRouteSearch && plan.LaunchMove == null && ai.actionQueue[0] != plan.MeleeMove) return;
            plan.NextRouteSearch = Time.time + 0.15f;
            memory.NextEvasion = Time.time + 0.15f + Plugin.Settings.Value(body, Enhancement.ResponseTime);
            Vector3 start = new Vector3(body.X, body.Y, 0f), chosen = start;
            GridPoint destination = null;
            float current = plan.Threats.Risk(shape, Vector3.zero), best = float.MaxValue;
            if (plan.LaunchMove != null)
            {
                bool moving = ai.actionQueue[0] == plan.LaunchMove;
                Vector3 launch = moving ? new Vector3(MoveStopX(body, body.X,
                    TargetX(ai, plan.LaunchMove.gridPoint.collumn)), body.Y, 0f) : start;
                GridPoint target = plan.LaunchTarget; Vector3 landing;
                bool route = moving ? Walk(body, launch) && CanMoveToward(body, launch.x) :
                    Mathf.Abs(body.X - plan.LaunchStop) <= Mathf.Max(4f, body.speed * MovementSpeedController.Multiplier(body) * 0.05f);
                if (route && (plan.LaunchSuper ? CR666Terrain.HighGroundFrom(ai, target.collumn, launch, out target, out landing) :
                    CR666Terrain.JumpFrom(ai, target, false, 0.2f, false, launch, out landing)))
                {
                    float landingRisk = plan.Threats.Risk(shape, landing - start);
                    if (!plan.Threats.InMelee(shape, landing - start) &&
                        landingRisk < plan.LaunchRisk - 0.1f && landingRisk <= current + 0.1f)
                    {
                        if (moving) return;
                        if (plan.LaunchSuper)
                        { QueueSuperJump(ai, target, 0.5f); plan.HighJump = ai.actionQueue[0]; }
                        else
                        { ai.ClearActionQueue(true); ai.AddAction(EnemyActionType.Jump, target, 0.2f); }
                        TrackJump(plan, ai.actionQueue[0]);
                        plan.HasLanding = true; plan.Landing = landing;
                        plan.LaunchMove = null; plan.LaunchTarget = null; plan.LastEscapeRejection = null;
                        return;
                    }
                }
                if (!moving && Mathf.Abs(body.X - plan.LaunchStop) > Mathf.Max(4f, body.speed * MovementSpeedController.Multiplier(body) * 0.05f))
                    BlockMove(plan, body, plan.LaunchMove.gridPoint.collumn);
                ai.ClearActionQueue(true);
                ai.AddAction(EnemyActionType.Fire, 0.3f);
                ai.AddAction(EnemyActionType.Wait, 0.2f);
                action = EnemyActionType.Fire;
                plan.LaunchMove = null; plan.LaunchTarget = null;
            }
            if (action != EnemyActionType.Move) plan.MeleeMove = null;
            if (action == EnemyActionType.Move && ai.actionQueue[0] == plan.MeleeMove)
            {
                // Do not extend the escape every few frames as the current column changes.
                float targetX = TargetX(ai, plan.MeleeMove.gridPoint.collumn);
                Vector3 remaining = Vector3.right * (MoveStopX(body, body.X, targetX) - body.X);
                if (!plan.Threats.InMelee(shape, remaining) && plan.Threats.Risk(shape, remaining) <= current &&
                    Walk(body, start + remaining)) return;
                ai.ClearActionQueue(true);
                ai.AddAction(EnemyActionType.Fire, 0.3f); ai.AddAction(EnemyActionType.Wait, 0.2f);
                plan.MeleeMove = null; action = EnemyActionType.Fire;
            }
            else if (action == EnemyActionType.Move && !melee && Time.time < plan.EscapeUntil) return;
            // The current velocity cannot carry a native Move past its stop or extend a checked jump.
            Vector3 drift = melee ? Vector3.zero : new Vector3(body.xI + body.xIBlast, body.yI, 0f) * 0.12f;
            int lateralChecked = 0, lateralInReach = 0;
            if (current <= 0.5f && !urgent) return;
            bool directFireLane = false;
            foreach (CombatThreat threat in plan.Threats.Traces)
                if (threat.Projectile == null && threat.Weight <= 0.25f) { directFireLane = true; break; }
            for (int offset = -6; offset <= 6; offset++)
            {
                if (offset == 0) continue;
                if (BlockedMove(plan, body, body.collumn + offset)) continue;
                int column = body.collumn + offset;
                float targetX = TargetX(ai, column);
                Vector3 point = new Vector3(MoveStopX(body, start.x, targetX), body.Y, 0f);
                Vector3 shift = point - start;
                if (shift.magnitude < Mathf.Max(16f, body.HalfWidth) ||
                    !Walk(body, point) || !CanMoveToward(body, point.x) ||
                    Margin(body, point) < Mathf.Min(24f, Margin(body, start))) continue;
                lateralChecked++;
                if (plan.Threats.InMelee(shape, shift)) { lateralInReach++; continue; }
                float risk = plan.Threats.Risk(shape, shift + drift);
                if (risk >= current - 0.1f) continue;
                float score = risk * 100f + shift.magnitude * 0.05f;
                if (LowHealth(body)) score += (CorpseRoom(body, start) - CorpseRoom(body, point)) * 0.05f;
                if (Time.time < plan.EscapeUntil) score -= Vector3.Dot(shift.normalized, plan.Escape) * 4f;
                if (score < best)
                { best = score; chosen = point; destination = new GridPoint(column, body.row); }
            }
            bool compareJump = urgent || chosen == start && (directFireLane || current > 0.5f);
            Vector3 jumpLanding = start;
            GridPoint jumpDestination = null;
            float jumpBest = float.MaxValue;
            int jumpChecked = 0, jumpInReach = 0;
            bool checkJump = compareJump && Time.time >= plan.NextEscapeJump;
            if (checkJump)
            {
                plan.NextEscapeJump = Time.time + (melee ? 0.15f : 0.75f);
                // Compare checked landings even when a native-shortened lateral Move exists.
                for (int distance = 2; distance <= 6; distance++)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        int column = body.collumn + side * distance;
                        if (column <= 0 || column >= Map.Width - 1) continue;
                        if (FailedJump(plan, body.X, TargetX(ai, column))) continue;
                        Vector3 landing;
                        GridPoint target = new GridPoint(column, body.row);
                        if (!CR666Terrain.Jump(ai, target, false, 0.2f, out landing) ||
                            Mathf.Abs(landing.x - body.X) < Mathf.Max(16f, body.HalfWidth)) continue;
                        jumpChecked++;
                        if (plan.Threats.InMelee(shape, landing - start)) { jumpInReach++; continue; }
                        float risk = plan.Threats.Risk(shape, landing - start + drift);
                        if (risk >= current - 0.1f) continue;
                        float score = risk * 100f + (landing - start).magnitude * 0.05f;
                        if (LowHealth(body)) score += (CorpseRoom(body, start) - CorpseRoom(body, landing)) * 0.05f;
                        if (score < jumpBest)
                        { jumpBest = score; jumpLanding = landing; jumpDestination = target; }
                    }
            }
            if (checkJump && chosen == start && jumpDestination == null &&
                HighEscape(ai, body, plan, plan.Threats, shape, current, start, out jumpDestination, out jumpLanding))
            {
                // Native RunQueue keeps UseSpecial2 until grounded even after its timer expires.
                QueueSuperJump(ai, jumpDestination, 0.5f);
                plan.HighJump = ai.actionQueue[0];
                TrackJump(plan, ai.actionQueue[0]);
                plan.HasLanding = true; plan.Landing = jumpLanding;
            }
            else if (jumpDestination != null && jumpBest < best)
            {
                ai.ClearActionQueue(true);
                ai.AddAction(EnemyActionType.Jump, jumpDestination, 0.2f);
                TrackJump(plan, ai.actionQueue[0]);
                plan.HasLanding = true; plan.Landing = jumpLanding;
            }
            else if (chosen != start)
            {
                ai.ClearActionQueue(true);
                ai.AddAction(EnemyActionType.Move, destination, 0.75f);
                ai.AddAction(EnemyActionType.Wait, 0.15f);
                plan.MeleeMove = ai.actionQueue[0];
                plan.Escape = (chosen - start).normalized; plan.EscapeUntil = Time.time + 0.3f;
            }
            else
            {
                if (checkJump && QueueLaunchMove(ai, body, plan, shape, current)) return;
                if (!checkJump || Time.time < plan.NextEscapeLog) return;
                string reason = lateralChecked == 0 ? "no supported, clear lateral route with sufficient native travel" :
                    lateralInReach == lateralChecked ? "all native stops inside melee" : "no lateral risk reduction";
                reason += jumpChecked == 0 ? "; no clear jump with sufficient travel and safe landing" :
                    jumpInReach == jumpChecked ? "; all landings inside melee" : "; no jump risk reduction";
                reason += "; no reachable safer high ground or checked continuous route in this search slice";
                plan.LastEscapeRejection = reason;
                plan.NextEscapeLog = Time.time + 1f;
                Debug.Log("[EnemyAIEnhancement] GR666 evasion rejected: " + reason +
                    " (risk=" + current + ", melee=" + melee + ", moves=" + lateralChecked + ", jumps=" + jumpChecked + ")");
                return;
            }
            plan.LastEscapeRejection = null;
        }

        private static bool HighEscape(DolfLundgrenAI ai, DolphLundrenSoldier body, CR666Plan plan, CombatThreats threats,
            Bounds shape, float current, Vector3 launch, out GridPoint destination, out Vector3 landing)
        {
            destination = null; landing = Vector3.zero;
            Vector3 start = new Vector3(body.X, body.Y, 0f);
            float best = float.MaxValue;
            // The first supported center on the far bank can be beyond the short jump's six columns.
            for (int distance = 2; distance <= 10; distance++)
                for (int side = -1; side <= 1; side += 2)
                {
                    int column = body.collumn + side * distance;
                    if (column <= 0 || column >= Map.Width - 1) continue;
                    if (FailedJump(plan, launch.x, TargetX(ai, column))) continue;
                    GridPoint target; Vector3 point;
                    if (!CR666Terrain.HighSurfaceFrom(ai, column, launch, out target, out point)) continue;
                    Vector3 surfaceShift = point - start;
                    if (threats.InMelee(shape, surfaceShift) || threats.Risk(shape, surfaceShift) >= current - 0.1f) continue;
                    if (!CR666Terrain.JumpFrom(ai, target, true, 0f, true, launch, out point)) continue;
                    Vector3 shift = point - start;
                    if (threats.InMelee(shape, shift)) continue;
                    float risk = threats.Risk(shape, shift);
                    if (risk >= current - 0.1f) continue;
                    float score = risk * 100f + shift.magnitude * 0.05f;
                    // LandingInput stops steering within four pixels. Prefer a bank
                    // that retains the full 24px clearance throughout that window.
                    score += Mathf.Max(0f, 28f - Margin(body, point));
                    if (score < best) { best = score; destination = target; landing = point; }
                }
            return destination != null;
        }

        private static bool QueueLaunchMove(DolfLundgrenAI ai, DolphLundrenSoldier body, CR666Plan plan, Bounds shape, float current)
        {
            Vector3 start = new Vector3(body.X, body.Y, 0f);
            if (Mathf.Abs(plan.SearchX - start.x) > 24f || Mathf.Abs(plan.SearchY - start.y) > 8f)
                plan.SearchCursor = 0;
            plan.SearchX = start.x; plan.SearchY = start.y;
            // One supported stop per slice, alternating sides. Continue while
            // danger persists; every accepted transition is simulated before moving.
            int distance = 1 + plan.SearchCursor / 2;
            int sideIndex = plan.SearchCursor % 2;
            plan.SearchCursor = (plan.SearchCursor + 1) % 32;
            int preferred = BossController.Observe(body).Aim.x < body.X ? 1 : -1;
            GridPoint bestTarget = null; int bestColumn = 0; bool bestSuper = false;
            Vector3 bestLaunch = start, bestLanding = start;
            float best = float.MaxValue;
            int side = sideIndex == 0 ? preferred : -preferred;
            int offset = Mathf.CeilToInt((Mathf.Max(8f, body.HalfWidth * 0.75f) + body.HalfWidth) / 16f) + distance - 1;
            int column = body.collumn + side * offset;
            if (column > 0 && column < Map.Width - 1 && !BlockedMove(plan, body, column))
            {
                Vector3 launch = new Vector3(MoveStopX(body, body.X, TargetX(ai, column)), body.Y, 0f);
                if (Mathf.Abs(launch.x - start.x) < 8f || !Walk(body, launch) || !CanMoveToward(body, launch.x)) return false;
                float speed = body.speed * MovementSpeedController.Multiplier(body);
                float hold = Mathf.Min(0.2f, (float)AccessTools.Field(typeof(TestVanDammeAnim), "JUMP_TIME").GetValue(body));
                float flight = hold + 2f * body.jumpForce / 1100f;
                int jumpRange = Mathf.Clamp(Mathf.CeilToInt(speed * flight / 16f) + 1, 2, 12);
                // Floor searches up to 128px above launch; include rise and fall time.
                float highFlight = 128f / 440f + 440f / 1100f + Mathf.Sqrt(256f / 1100f);
                int highRange = Mathf.Clamp(Mathf.CeilToInt(speed * highFlight / 16f) + 1, 2, 18);
                for (int kind = 0; kind < 2; kind++)
                {
                    bool super = kind == 1;
                    int range = super ? highRange : jumpRange;
                    int from = Map.GetCollumn(launch.x);
                    for (int d = 1; d <= range; d++)
                        for (int jumpSide = -1; jumpSide <= 1; jumpSide += 2)
                        {
                            int destination = from + jumpSide * d;
                            if (destination <= 0 || destination >= Map.Width - 1) continue;
                            if (FailedJump(plan, launch.x, TargetX(ai, destination))) continue;
                            GridPoint target = new GridPoint(destination, body.row); Vector3 landing;
                            if (super)
                            {
                                Vector3 surface;
                                if (!CR666Terrain.HighSurfaceFrom(ai, destination, launch, out target, out surface) ||
                                    plan.Threats.InMelee(shape, surface - start) ||
                                    plan.Threats.Risk(shape, surface - start) >= current - 0.1f) continue;
                            }
                            bool valid = super ? CR666Terrain.HighGroundFrom(ai, destination, launch, out target, out landing) :
                                CR666Terrain.JumpFrom(ai, target, false, 0.2f, false, launch, out landing);
                            if (!valid || Mathf.Abs(landing.x - launch.x) < Mathf.Max(16f, body.HalfWidth)) continue;
                            Vector3 shift = landing - start;
                            float risk = plan.Threats.Risk(shape, shift);
                            if (plan.Threats.InMelee(shape, shift) || risk >= current - 0.1f) continue;
                            GridPoint nearTarget; Vector3 nearLanding;
                            Vector3 nearLaunch = new Vector3(launch.x - side * Mathf.Min(4f, Mathf.Abs(launch.x - start.x) * 0.25f), launch.y, 0f);
                            Vector3 farLaunch = launch + Vector3.right * side * Mathf.Min(4f, speed * 0.025f);
                            if (!Walk(body, farLaunch) || !(super ? CR666Terrain.HighGroundFrom(ai, target.collumn, nearLaunch, out nearTarget, out nearLanding) :
                                CR666Terrain.JumpFrom(ai, target, false, 0.2f, false, nearLaunch, out nearLanding)) ||
                                plan.Threats.InMelee(shape, nearLanding - start) || plan.Threats.Risk(shape, nearLanding - start) >= current - 0.1f ||
                                !(super ? CR666Terrain.HighGroundFrom(ai, target.collumn, farLaunch, out nearTarget, out nearLanding) :
                                CR666Terrain.JumpFrom(ai, target, false, 0.2f, false, farLaunch, out nearLanding)) ||
                                plan.Threats.InMelee(shape, nearLanding - start) || plan.Threats.Risk(shape, nearLanding - start) >= current - 0.1f) continue;
                            float score = risk * 100f + (Mathf.Abs(launch.x - start.x) + Vector3.Distance(launch, landing)) * 0.05f;
                            if (super) score += Mathf.Max(0f, 28f - Margin(body, landing));
                            if (Time.time < plan.EscapeUntil) score -= Vector3.Dot(shift.normalized, plan.Escape) * 4f;
                            if (score < best)
                            { best = score; bestColumn = column; bestTarget = target; bestSuper = super; bestLaunch = launch; bestLanding = landing; }
                        }
                }
            }
            if (bestTarget == null) return false;
            ai.ClearActionQueue(true);
            ai.AddAction(EnemyActionType.Move, new GridPoint(bestColumn, body.row), 2f);
            ai.AddAction(EnemyActionType.Wait, 0.15f);
            plan.LaunchMove = ai.actionQueue[0]; plan.LaunchTarget = bestTarget;
            plan.LaunchSuper = bestSuper; plan.LaunchStop = bestLaunch.x; plan.LaunchRisk = current;
            plan.Landing = bestLanding; plan.Escape = (bestLanding - start).normalized;
            plan.EscapeUntil = Time.time + 0.5f; plan.LastEscapeRejection = null;
            return true;
        }

        private static void BlockMove(CR666Plan plan, DolphLundrenSoldier body, int column)
        {
            if (Mathf.Abs(body.X - plan.BlockedX) >= 16f) plan.BlockedLeftUntil = plan.BlockedRightUntil = 0f;
            plan.BlockedColumn = column; plan.BlockedX = body.X;
            plan.BlockedDirection = column < body.collumn ? -1 : 1;
            plan.BlockedUntil = Time.time + 1f;
            if (plan.BlockedDirection < 0) plan.BlockedLeftUntil = plan.BlockedUntil;
            else plan.BlockedRightUntil = plan.BlockedUntil;
        }

        private static bool BlockedMove(CR666Plan plan, DolphLundrenSoldier body, int column)
        {
            int direction = column < body.collumn ? -1 : 1;
            return Time.time < plan.BlockedUntil && column == plan.BlockedColumn ||
                Mathf.Abs(body.X - plan.BlockedX) < 16f && Time.time < (direction < 0 ? plan.BlockedLeftUntil : plan.BlockedRightUntil);
        }

        private static void TrackJump(CR666Plan plan, ActionObject action)
        { plan.TrackedJump = action; plan.JumpStartedAt = Time.time; }

        private static bool FailedJump(CR666Plan plan, float startX, float targetX)
        {
            return Mathf.Abs(startX - plan.FailedJumpX) < 16f &&
                Time.time < (targetX < startX ? plan.FailedLeftUntil : plan.FailedRightUntil);
        }

        private static void BlockJump(DolfLundgrenAI ai, DolphLundrenSoldier body, CR666Plan plan)
        {
            if (Mathf.Abs(body.X - plan.FailedJumpX) >= 16f) plan.FailedLeftUntil = plan.FailedRightUntil = 0f;
            plan.FailedJumpX = body.X;
            plan.FailedJumpDirection = TargetX(ai, plan.TrackedJump.gridPoint.collumn) < body.X ? -1 : 1;
            plan.FailedJumpUntil = Time.time + 1f;
            if (plan.FailedJumpDirection < 0) plan.FailedLeftUntil = plan.FailedJumpUntil;
            else plan.FailedRightUntil = plan.FailedJumpUntil;
            plan.TrackedJump = null;
        }

        private static Bounds Shape(DolphLundrenSoldier body)
        { return new Bounds(new Vector3(body.X, body.Y + 13f, 0f), new Vector3(body.width * 2f, 26f, 2f)); }

        internal static bool Supported(DolphLundrenSoldier body, Vector3 point)
        { return SupportCount(body, point) == 3; }

        private static int SupportCount(DolphLundrenSoldier body, Vector3 point)
        {
            if (point.x - body.width < 0f || point.x + body.width > Map.Width * 16f || point.y <= 0f) return 0;
            int count = 0;
            for (int side = -1; side <= 1; side++)
            {
                RaycastHit hit;
                if (Physics.Raycast(point + new Vector3(side * body.width, 6f, 0f), Vector3.down, out hit, 14f, Map.groundLayer) &&
                    !hit.collider.transform.IsChildOf(body.transform) && hit.normal.y >= 0.5f) count++;
            }
            return count;
        }

        internal static float Margin(DolphLundrenSoldier body, Vector3 point)
        {
            if (!Supported(body, point)) return 0f;
            for (int distance = 8; distance <= 96; distance += 8)
                if (!Supported(body, point + Vector3.left * distance) || !Supported(body, point + Vector3.right * distance)) return distance - 8f;
            return 96f;
        }

        internal static bool Walk(DolphLundrenSoldier body, Vector3 end)
        {
            Vector3 start = new Vector3(body.X, body.Y, 0f);
            if (Mathf.Abs(end.y - start.y) > 8f || !BossController.Segment(body, start, end, Shape(body))) return false;
            int support = SupportCount(body, start);
            if (support == 0) return false;
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(end.x - start.x) / 8f));
            for (int i = 0; i <= steps; i++)
            {
                int next = SupportCount(body, Vector3.Lerp(start, end, (float)i / steps));
                if (next < support) return false;
                support = next;
            }
            // Partial support may stay level until the body reaches the wider platform.
            return true;
        }

        internal static bool CanMoveToward(DolphLundrenSoldier body, float targetX)
        {
            Vector3 start = new Vector3(body.X, body.Y, 0f);
            float reach = Mathf.Max(16f, body.speed * MovementSpeedController.Multiplier(body) * 0.15f);
            Vector3 next = new Vector3(Mathf.MoveTowards(body.X, targetX, reach), body.Y, 0f);
            return Walk(body, next) &&
                (!Plugin.Settings.Has(body, Enhancement.Evasion) ||
                Margin(body, next) >= Mathf.Min(32f, Margin(body, start)));
        }

        internal static void QueuePursuitJump(DolfLundgrenAI ai, BossObservation memory, Vector3 target)
        {
            DolphLundrenSoldier body = ai.GetComponent<DolphLundrenSoldier>();
            if (!Active(ai, body, Enhancement.Pursuit) || !BossController.Owns(body) || !body.IsOnGround() ||
                Special(body) || memory == null || !memory.Visible) return;
            float dx = target.x - body.X, dy = target.y - body.Y;
            CR666Plan plan = Plan(memory);
            if (dy < 40f || dy > 112f || Mathf.Abs(dx) > 176f || Time.time < plan.NextPursuitJump) return;
            int column = Mathf.Clamp(Map.GetCollumn(target.x), 1, Map.Width - 2);
            Vector3 landing;
            if (!CR666Terrain.Jump(ai, new GridPoint(column, body.row), false, 0.35f, out landing)) return;
            ai.AddAction(EnemyActionType.Jump, new GridPoint(column, body.row), 0.35f);
            plan.Landing = landing; plan.HasLanding = true;
            plan.NextPursuitJump = Time.time + 1.2f;
        }

        private static bool LowHealth(DolphLundrenSoldier body)
        { return body.health <= Mathf.Min(body.maxHealth, body.healthReviveAmount) * 0.4f; }

        private static float WantedMargin(DolphLundrenSoldier body)
        { return LowHealth(body) ? 64f : 32f; }

        private static float DirectionRoom(DolphLundrenSoldier body, Vector3 point, int direction)
        {
            for (int distance = 0; distance <= 128; distance += 8)
                if (!Supported(body, point + Vector3.right * direction * distance)) return Mathf.Max(0f, distance - 8f);
            return 128f;
        }

        // Death uses incoming xI * 0.3, Knock adds xIBlast, and later SetVelocity/
        // KnockSimple can push the corpse again. Facing does not reverse those forces.
        private static float CorpseRoom(DolphLundrenSoldier body, Vector3 point)
        {
            float room = 128f; bool source = false;
            for (int player = 0; player < 4; player++)
            {
                if (!Targets.Available(body.playerNum, player)) continue;
                Vector3 attacker = HeroController.GetPlayerPosition(player);
                if (Mathf.Abs(attacker.x - point.x) > 480f || Mathf.Abs(attacker.y - point.y) > 192f) continue;
                int direction = attacker.x <= point.x ? 1 : -1;
                room = Mathf.Min(room, DirectionRoom(body, point, direction)); source = true;
            }
            if (Mathf.Abs(body.xI + body.xIBlast) > 10f)
                room = Mathf.Min(room, DirectionRoom(body, point, body.xI + body.xIBlast > 0f ? 1 : -1));
            return source ? room : Margin(body, point);
        }

        internal static bool Retreat(DolfLundgrenAI ai)
        {
            DolphLundrenSoldier body = ai.GetComponent<DolphLundrenSoldier>();
            if (!Eligible(ai, body) || !BossController.Owns(body) || !body.IsOnGround() ||
                (bool)AccessTools.Field(typeof(TestVanDammeAnim), "usingSpecial").GetValue(body) ||
                (bool)AccessTools.Field(typeof(TestVanDammeAnim), "usingSpecial2").GetValue(body) ||
                (bool)AccessTools.Field(typeof(TestVanDammeAnim), "usingSpecial3").GetValue(body)) return false;
            BossObservation memory = BossController.Observe(body);
            if (memory == null) return false;
            CR666Plan plan = Plan(memory);
            if (plan.Forced) return false;
            if (Time.time < plan.NextRetreatCheck) return false;
            plan.NextRetreatCheck = Time.time + 0.25f;
            Vector3 start = new Vector3(body.X, body.Y, 0f), chosen = start;
            GridPoint destination = null;
            float margin = Margin(body, start), wanted = WantedMargin(body);
            float corpse = LowHealth(body) ? CorpseRoom(body, start) : 128f;
            if (margin >= wanted && corpse >= 96f) return false;
            float best = float.NegativeInfinity;
            for (int offset = -6; offset <= 6; offset++)
            {
                if (offset == 0) continue;
                int column = body.collumn + offset;
                float targetX = TargetX(ai, column);
                Vector3 point = new Vector3(MoveStopX(body, start.x, targetX), body.Y, 0f);
                if (body.collumn + offset == plan.BlockedColumn && Time.time < plan.BlockedUntil) continue;
                if (Mathf.Abs(point.x - body.X) < Mathf.Max(16f, body.HalfWidth) ||
                    !Walk(body, point) || !CanMoveToward(body, point.x)) continue;
                float room = Margin(body, point);
                float score = (Mathf.Min(wanted, room) - margin) * 4f - Mathf.Abs(point.x - body.X);
                float futureCorpse = LowHealth(body) ? CorpseRoom(body, point) : 128f;
                score += (Mathf.Min(108f, futureCorpse) - Mathf.Min(108f, corpse)) * 6f;
                if (room >= Mathf.Min(margin, 32f) &&
                    (room >= margin + 16f || futureCorpse >= corpse + 16f) && score > best)
                { best = score; chosen = point; destination = new GridPoint(column, body.row); }
            }
            if (chosen == start) return false;
            ai.ClearActionQueue(true);
            ai.AddAction(EnemyActionType.Move, destination, 1.5f);
            ai.AddAction(EnemyActionType.Wait, 0.2f);
            plan.EscapeUntil = Time.time + 0.35f;
            return true;
        }

        private static bool GuidedWarning(DolphLundrenSoldier body, out float sourceX)
        {
            foreach (Projectile projectile in CombatThreats.Projectiles())
            {
                BulletGuidedRobrocop guided = projectile as BulletGuidedRobrocop;
                if (guided == null || !CombatThreats.Live(guided) || guided.targetUnits == null ||
                    !guided.targetUnits.Contains(body) || CombatThreats.AlreadyHit(guided, body)) continue;
                sourceX = guided.X; return true;
            }
            sourceX = 0f; return false;
        }

        private static bool QueueGuidedJump(DolfLundgrenAI ai, DolphLundrenSoldier body, CR666Plan plan)
        {
            float sourceX;
            if (!GuidedWarning(body, out sourceX))
            { plan.GuidedEscapeDirection = plan.GuidedJumpCount = 0; plan.NextGuidedJump = 0f; plan.GuidedJumpStarted = false; return false; }
            if (!body.IsOnGround() || Time.time < plan.NextGuidedJump) return false;
            if (ai.actionQueue.Count > 0 && ai.actionQueue[0].type == EnemyActionType.Jump) return false;
            if (ai.actionQueue.Count > 0 && ai.actionQueue[0].type == EnemyActionType.UseSpecial2)
            {
                if (!plan.GuidedJumpStarted) return false;
                ai.ClearActionQueue(true); plan.GuidedJumpStarted = false;
            }
            if (plan.GuidedEscapeDirection == 0) plan.GuidedEscapeDirection = sourceX <= body.X ? 1 : -1;
            int direction = plan.GuidedJumpCount % 2 == 0 ? plan.GuidedEscapeDirection : -plan.GuidedEscapeDirection;
            GridPoint target = new GridPoint(Mathf.Clamp(body.collumn + direction * 4, 1, Map.Width - 2),
                Mathf.Min(Map.Height - 2, body.row + 8));
            Vector3 landing;
            if (!CR666Terrain.Jump(ai, target, true, 0.35f, out landing)) { plan.NextGuidedJump = Time.time + 0.2f; return false; }
            QueueSuperJump(ai, target, 1.4f);
            plan.HasLanding = true; plan.Landing = landing; plan.GuidedJumpStarted = false; plan.GuidedJumpCount++; plan.NextGuidedJump = Time.time + 0.12f;
            return true;
        }

        private static void QueueSuperJump(DolfLundgrenAI ai, GridPoint target, float duration)
        {
            ai.ClearActionQueue(true);
            AccessTools.Field(typeof(DolfLundgrenAI), "jumpChargeCounter").SetValue(ai, 0f);
            AccessTools.Field(typeof(DolfLundgrenAI), "superJumping").SetValue(ai, false);
            AccessTools.Field(typeof(DolfLundgrenAI), "superJumpCounter").SetValue(ai, 0f);
            AccessTools.Field(typeof(DolfLundgrenAI), "hasReachApex").SetValue(ai, false);
            ai.AddAction(EnemyActionType.UseSpecial2, target, duration);
        }

        internal static bool BeginInput(DolfLundgrenAI ai, ref bool left, ref bool right, ref bool jump, ref bool fire)
        {
            DolphLundrenSoldier body = ai.GetComponent<DolphLundrenSoldier>();
            if (!CR666Terrain.Active(body) || !BossController.Owns(body)) return true;
            // Native Dolf GetInput leaves its ref arguments untouched outside Alerted.
            left = right = jump = fire = false;
            PrepareInput(ai);
            BossObservation memory = EscapeMemory(body);
            if (ai.mentalState != MentalState.Alerted ||
                memory != null && !memory.Npc && !Targets.Available(body.playerNum, memory.Player) &&
                !(memory.CR666 != null && memory.CR666.Forced))
            {
                if (memory != null && memory.CR666 != null) memory.CR666.HasLanding = false;
                return false;
            }
            if (ai.actionQueue.Count == 0) return false;
            ActionObject action = ai.actionQueue[0];
            if (action.type != EnemyActionType.Move || Special(body) ||
                (float)AccessTools.Field(typeof(DolfLundgrenAI), "crouchTime").GetValue(ai) > 0f) return true;
            // PrepareInput already checked the route. Native Move probes the facing direction
            // and can otherwise add an unplanned ledge jump while retreating backwards.
            float targetX = TargetX(ai, action.gridPoint.collumn);
            left = targetX < body.X - 1f; right = targetX > body.X + 1f;
            return false;
        }

        internal static void PrepareInput(DolfLundgrenAI ai)
        {
            DolphLundrenSoldier body = ai.GetComponent<DolphLundrenSoldier>();
            if (body == null || !BossController.Applicable(body) || !BossController.Owns(body) || !ai.enabled ||
                ai.mentalState != MentalState.Alerted || GameModeController.IsLevelFinished() ||
                (bool)AccessTools.Field(typeof(DolphLundrenSoldier), "searchingAnimation").GetValue(body) ||
                (float)AccessTools.Field(typeof(DolphLundrenSoldier), "reviveTime").GetValue(body) > 0f) return;
            bool attack = Plugin.Settings.Has(body, Enhancement.Attack);
            bool evasion = Plugin.Settings.Has(body, Enhancement.Evasion);
            bool pursuit = Plugin.Settings.Has(body, Enhancement.Pursuit);
            if (!attack && !evasion && !pursuit) return;
            BossObservation observed = EscapeMemory(body);
            CR666Plan plan = observed == null ? null : Plan(observed);
            if (evasion && plan != null)
            {
                SampleDamage(body, plan);
                if (ForcedEscape(ai, body, plan)) return;
            }
            if (ai.actionQueue.Count == 0) return;
            ActionObject action = ai.actionQueue[0];
            if (body.IsOnGround() && action.type != EnemyActionType.UseSpecial2)
            {
                // An old native hold must not start an unplanned jump on landing.
                AccessTools.Field(typeof(DolfLundgrenAI), "jumpHeldTime").SetValue(ai, 0f);
                AccessTools.Field(typeof(DolfLundgrenAI), "superJumping").SetValue(ai, false);
            }
            if (plan != null && plan.TrackedJump != null && body.IsOnGround())
            {
                if (action != plan.TrackedJump && !plan.Airborne)
                    plan.TrackedJump = null;
                else if (plan.Airborne)
                {
                    if (Vector3.Distance(new Vector3(body.X, body.Y, 0f), plan.Landing) > 12f)
                        BlockJump(ai, body, plan);
                    else plan.TrackedJump = null;
                    plan.HasLanding = false; plan.Airborne = false; plan.HighJump = null;
                    observed.NextEvasion = 0f;
                }
                else if (Time.time - plan.JumpStartedAt > 0.35f)
                {
                    BlockJump(ai, body, plan);
                    plan.HasLanding = false; plan.HighJump = null; observed.NextEvasion = 0f;
                    CR666Terrain.Cancel(ai); return;
                }
            }
            if (plan != null && action.type == EnemyActionType.Move && action.gridPoint != null)
            {
                if (plan.MoveColumn != action.gridPoint.collumn)
                {
                    plan.MoveColumn = action.gridPoint.collumn;
                    plan.MoveStop = MoveStopX(body, body.X, TargetX(ai, plan.MoveColumn));
                    plan.MoveX = body.X; plan.MoveCheckAt = Time.time + 0.35f;
                }
                else if (body.IsOnGround() && Time.time >= plan.MoveCheckAt)
                {
                    if ((body.X - plan.MoveX) * (plan.MoveStop - plan.MoveX) < 2f * Mathf.Abs(plan.MoveStop - plan.MoveX))
                    {
                        BlockMove(plan, body, plan.MoveColumn);
                        plan.MoveColumn = int.MinValue;
                        CR666Terrain.Cancel(ai); return;
                    }
                    plan.MoveX = body.X; plan.MoveCheckAt = Time.time + 0.35f;
                }
            }
            else if (plan != null)
            {
                if (plan.MoveColumn != int.MinValue && body.IsOnGround() &&
                    Mathf.Abs(body.X - plan.MoveStop) > Mathf.Max(4f, body.speed * MovementSpeedController.Multiplier(body) * 0.05f))
                    BlockMove(plan, body, plan.MoveColumn);
                plan.MoveColumn = int.MinValue;
            }
            if (plan != null && body.IsOnGround() && plan.Airborne) { plan.HasLanding = false; plan.Airborne = false; plan.HighJump = null; }
            if (evasion && plan != null && QueueGuidedJump(ai, body, plan)) return;
            if (body.IsOnGround() && (action.type == EnemyActionType.UseSpecial2 || action.type == EnemyActionType.Jump))
            {
                if (action.gridPoint == null) action.gridPoint = new GridPoint(body.collumn +
                    (body.transform.localScale.x > 0f ? 2 : -2), body.row);
                Vector3 landing;
                if (!CR666Terrain.JumpRoute(ai, action.gridPoint, action.type == EnemyActionType.UseSpecial2, action.duration,
                    plan != null && action == plan.HighJump, out landing))
                {
                    if (plan != null)
                    {
                        plan.HasLanding = false;
                        if (action == plan.TrackedJump) { BlockJump(ai, body, plan); observed.NextEvasion = 0f; }
                    }
                    CR666Terrain.Cancel(ai);
                }
                else if (plan != null) { plan.HasLanding = true; plan.Landing = landing; }
                return;
            }
            if (!body.IsOnGround()) return;
            if (evasion) Evade(ai, body);
            if (ai.actionQueue.Count == 0) return;
            action = ai.actionQueue[0];
            if (evasion && LowHealth(body) && CorpseRoom(body, new Vector3(body.X, body.Y, 0f)) < 96f &&
                (action.type == EnemyActionType.Fire || action.type == EnemyActionType.Wait) && !Special(body))
            {
                // Reassess a long firing action before the next native think cycle.
                if (Retreat(ai)) return;
            }
            if (action.type == EnemyActionType.Move)
            {
                float targetX = TargetX(ai, action.gridPoint.collumn);
                if (CanMoveToward(body, MoveStopX(body, body.X, targetX))) return;
                // Native Move can jump and damage overhead terrain inside GetInput.
                // Replace the obstructed/edge step before those side effects occur.
                Vector3 landing;
                GridPoint target = action.gridPoint;
                if (pursuit && CR666Terrain.Jump(ai, target, false, 0.35f, out landing))
                {
                    ai.ClearActionQueue(true); ai.AddAction(EnemyActionType.Jump, target, 0.35f);
                    if (plan != null) { plan.HasLanding = true; plan.Landing = landing; }
                }
                else CR666Terrain.Cancel(ai);
            }
        }

        internal static void JumpInput(DolfLundgrenAI ai, ref bool left, ref bool right, bool jump)
        {
            if (!jump || ai.actionQueue.Count == 0 ||
                ai.actionQueue[0].type != EnemyActionType.UseSpecial2 && ai.actionQueue[0].type != EnemyActionType.Jump) return;
            DolphLundrenSoldier body = ai.GetComponent<DolphLundrenSoldier>();
            if (!CR666Terrain.Active(body)) return;
            // Native GetInput emits right for a target to the right but no left
            // input for a target to the left. Apply the queued direction to both peers.
            int column = ai.actionQueue[0].gridPoint.collumn;
            left = column < body.collumn; right = column > body.collumn;
        }

        internal static void LandingInput(DolfLundgrenAI ai, ref bool left, ref bool right, CR666Input received)
        {
            DolphLundrenSoldier body = ai.GetComponent<DolphLundrenSoldier>();
            if (!CR666Terrain.Active(body)) return;
            BossObservation memory;
            CR666Plan plan = BossController.Observations.TryGetValue(body, out memory) ? memory.CR666 : null;
            bool highJump = plan != null && ai.actionQueue.Count > 0 && ai.actionQueue[0] == plan.HighJump;
            if (body.IsOnGround())
            {
                if (highJump) { body.xI = 0f; if (BossController.Owns(body)) left = right = false; }
                return;
            }
            // Native super-jump input zeroes xI every frame after the apex and
            // throughout leftward ascent. Keep the prior velocity so ordinary
            // movement acceleration can carry the checked route on both peers.
            if (ai.actionQueue.Count > 0 && ai.actionQueue[0].type == EnemyActionType.UseSpecial2 && body.xI == 0f &&
                (!highJump || body.Y >= plan.Landing.y && Mathf.Abs(plan.Landing.x - body.X) > 4f))
                body.xI = received.Velocity;
            if (!BossController.Owns(body)) { left = received.Left; right = received.Right; return; }
            if (plan != null && plan.Forced && !plan.HasLanding) { left = right = false; return; }
            if (plan == null || !plan.HasLanding) return;
            plan.Airborne = true; plan.GuidedJumpStarted = true;
            if (highJump && body.Y < plan.Landing.y) { body.xI = 0f; left = right = false; return; }
            // Keep the approved landing after a short native Jump action expires.
            left = plan.Landing.x < body.X - 4f; right = plan.Landing.x > body.X + 4f;
        }
    }

    [HarmonyPatch(typeof(DolfLundgrenAI), "GetInput")]
    internal static class PlanCR666Footing
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        { return CR666Terrain.GuardCrush(instructions); }
        private static bool Prefix(DolfLundgrenAI __instance, ref bool left, ref bool right, ref bool up, ref bool down,
            ref bool jump, ref bool fire, ref bool special1, ref bool special2, ref bool special3, ref bool special4,
            ref bool climbButton, out CR666Input __state)
        {
            __state = new CR666Input { Left = left, Right = right, Fire = fire, Velocity = __instance.GetComponent<DolphLundrenSoldier>().xI };
            bool native = CR666Tactics.BeginInput(__instance, ref left, ref right, ref jump, ref fire);
            if (!native) up = down = special1 = special2 = special3 = special4 = climbButton = false;
            return native;
        }
        private static void Postfix(DolfLundgrenAI __instance, ref bool left, ref bool right, bool jump,
            ref bool fire, bool special1, bool special2, bool special3, CR666Input __state)
        {
            CR666Tactics.JumpInput(__instance, ref left, ref right, jump);
            CR666Tactics.MobileInput(__instance, ref left, ref right, ref fire, special1, special2, special3, __state);
            CR666Tactics.LandingInput(__instance, ref left, ref right, __state);
        }
    }

    [HarmonyPatch(typeof(DolphLundrenSoldier), "RunFiring")]
    internal static class CR666LauncherHold
    {
        private static bool Prefix(DolphLundrenSoldier __instance)
        { return !CR666Tactics.HoldLauncher(__instance); }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> code = new List<CodeInstruction>(instructions);
            System.Reflection.FieldInfo delay = AccessTools.Field(typeof(TestVanDammeAnim), "fireDelay");
            for (int i = 0; i < code.Count; i++)
            {
                CodeInstruction instruction = code[i];
                if (i + 1 < code.Count && instruction.opcode == OpCodes.Ldc_R4 && (float)instruction.operand == 0.5f &&
                    code[i + 1].opcode == OpCodes.Stfld && object.Equals(code[i + 1].operand, delay))
                {
                    instruction.opcode = OpCodes.Ldarg_0; instruction.operand = null;
                    yield return instruction;
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(CR666Tactics), "RocketWarmup", null, null));
                }
                else yield return instruction;
            }
        }
    }

    [HarmonyPatch(typeof(DolphLundrenSoldier), "UseFire")]
    internal static class CR666FireAttempt
    {
        private static void Prefix(DolphLundrenSoldier __instance, out bool __state)
        { __state = CR666Tactics.BeginFireAttempt(__instance); }

        private static void Postfix(DolphLundrenSoldier __instance, bool __state)
        { if (__state) CR666Tactics.EndFireAttempt(__instance); }

        private static Exception Finalizer(DolphLundrenSoldier __instance, bool __state, Exception __exception)
        {
            if (__state) CR666Tactics.EndFireAttempt(__instance);
            return __exception;
        }
    }

    [HarmonyPatch(typeof(TestVanDammeAnim), "PlayAttackSound", new Type[0])]
    internal static class CR666FireSound
    {
        private static bool Prefix(TestVanDammeAnim __instance)
        { return CR666Tactics.FireSoundAllowed(__instance); }
    }

    [HarmonyPatch(typeof(DolphLundrenSoldier), "FireWeapon")]
    internal static class CR666MovingMuzzle
    {
        private static bool Prefix(DolphLundrenSoldier __instance, ref float x, ref float y, float xSpeed, float ySpeed)
        {
            CR666Tactics.FireOrigin(__instance, ref x, ref y);
            bool allowed = CR666Terrain.Weapon(__instance, x, y, xSpeed, ySpeed);
            CR666Tactics.RecordFireAttempt(__instance, allowed);
            return allowed;
        }
    }

    [HarmonyPatch(typeof(TestVanDammeAnim), "CheckFacingDirection")]
    internal static class CR666MovingAim
    {
        private static void Postfix(TestVanDammeAnim __instance)
        {
            DolphLundrenSoldier body = __instance as DolphLundrenSoldier;
            if (body != null) CR666Tactics.FaceTarget(body);
        }
    }
}
