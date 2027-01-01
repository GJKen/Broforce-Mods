using System;
using System.Collections.Generic;
using UnityEngine;

namespace EnemyAIEnhancement
{
    internal enum Plan { None, Attack, Pursue, Search, Retreat, Space, Guard, Escape }

    internal sealed class Memory
    {
        internal int Player = -1;
        internal Vector2 LastSeen;
        internal float SeenAt = float.NegativeInfinity;
        internal float NextSense;
        internal int AnchorColumn;
        internal Plan Plan;
        internal int Destination;
        internal int Direction;
        internal ScoutMookInterestPoint ScoutPoint;
        internal GridPoint ScoutGoal;
        internal ActionObject FlightCooldown;
        internal int XenoFaction;
        internal bool XenoBrainBox;
        internal int DogFaction;
        internal GridPoint PathGoal;
        internal int PathTerrain;
        internal float NextPath;
        internal Vector2 VisibleVelocity;
        internal Vector2 PursuitPoint;
        internal int IntelFaction;
        internal bool DirectObservation;
        internal bool SharedPending;
        internal float NextIntelSense;
        internal float NextReport;
    }

    internal static partial class Controller
    {
        private const float SenseInterval = 0.2f;
        internal static float ResponseInterval(Unit unit) { return SenseInterval + Plugin.Settings.Value(unit, Enhancement.ResponseTime); }
        private static float MemorySeconds(Unit unit) { return Plugin.Settings.Value(unit, Enhancement.Memory); }
        private static bool MemoryExpired(Mook mook, Memory memory, float now)
        {
            return !Plugin.Settings.Has(mook, Enhancement.Memory) || memory.Player < 0 ||
                !Targets.Alive(memory.Player) || now - memory.SeenAt > MemorySeconds(mook);
        }
        private static int PursuitTiles(Unit unit) { return Mathf.RoundToInt(Plugin.Settings.Value(unit, Enhancement.Pursuit)); }
        private static readonly Dictionary<PolymorphicAI, ActionObject> discoveryWaits = new Dictionary<PolymorphicAI, ActionObject>();
        private static readonly Dictionary<PolymorphicAI, Memory> memories = new Dictionary<PolymorphicAI, Memory>();
        private static object mapUnits;
        internal static int Plans, Searches, Retreats, ReceivedQueues;
        internal static int TrackedCount { get { return memories.Count; } }

        private static bool Supported(PolymorphicAI ai, Mook mook)
        {
            return Plugin.Enabled && mook != null && Kind(ai, mook) != EnemyKind.Unsupported && Plugin.Settings.Any(mook) && mook.playerNum < 0 &&
                ai.IsMine && mook.IsMine && mook.health > 0 && !mook.beingControlledByTriggerAction &&
                !Map.isEditing && Map.units != null && !GameModeController.IsLevelFinished() && !ArmouredNativePhase(mook);
        }

        private static Memory GetMemory(PolymorphicAI ai, Mook mook)
        {
            if (!ReferenceEquals(mapUnits, Map.units))
            {
                RestoreJetpackHeights();
                if (mapUnits != null) { faceCooldowns.Clear(); xenoCooldowns.Clear(); dogCooldowns.Clear(); undeadCooldowns.Clear(); groundCooldowns.Clear(); }
                memories.Clear();
                mapUnits = Map.units;
            }
            Memory memory;
            if (!memories.TryGetValue(ai, out memory))
            {
                memory = new Memory();
                // FullyAlert can run before the freshly spawned unit's first grid update.
                memory.AnchorColumn = Map.GetCollumn(mook.X);
                memory.IntelFaction = mook.playerNum;
                AlienXenomorph xeno = mook as AlienXenomorph;
                if (xeno != null) { memory.XenoFaction = mook.playerNum; memory.XenoBrainBox = xeno.hasBrainBox; }
                if (Kind(ai, mook) == EnemyKind.Dog) memory.DogFaction = mook.playerNum;
                memories.Add(ai, memory);
            }
            return memory;
        }

        internal static void RememberAlert(PolymorphicAI ai, Mook mook, float x, float y, int player)
        {
            if (!Supported(ai, mook) || !Targets.Alive(player)) return;
            EnemyKind kind = Kind(ai, mook);
            if (kind == EnemyKind.Scout || kind == EnemyKind.Xenomorph ||
                kind == EnemyKind.Dog || IsUndead(kind) || AggressiveGround(ai, mook) ||
                kind == EnemyKind.LostSoul || NinjaNativePhase(ai, mook) ||
                IsInterceptKind(kind) || kind == EnemyKind.Mosquito ||
                CommandKind(kind) || kind == EnemyKind.Elite ||
                !ai.IsAlerted() || player < 0 || player >= 4) return;
            Memory memory = GetMemory(ai, mook);
            memory.Player = player;
            memory.LastSeen = new Vector2(x, y);
            memory.SeenAt = Time.time;
        }

        internal static void ReactToPlayer(PolymorphicAI ai, Mook mook, int player)
        {
            if (!Supported(ai, mook) || !Plugin.Settings.Enabled(ai, mook, Enhancement.Reaction) || !Targets.Alive(player) || !ai.IsAlerted() ||
                GroundNativePhase(ai, mook) || NinjaNativePhase(ai, mook)) return;
            EnemyKind kind = Kind(ai, mook);
            if (kind != EnemyKind.Trooper && kind != EnemyKind.Bazooka && kind != EnemyKind.Grenadier &&
                kind != EnemyKind.Bruiser && kind != EnemyKind.Suicide && !IsUndead(kind) &&
                !AggressiveGround(ai, mook) && !IsInterceptKind(kind) && !IsJetpack(kind)) return;
            if (IsJetpack(kind) ? JetpackNativePhase((MookJetpack)mook) : !mook.IsOnGround()) return;
            if (GroundCommitted(ai) || (kind == EnemyKind.Dog &&
                (DogSpecialPhase((DogAI)ai, (MookDog)mook) || MeleeCommitted(ai, dogCooldowns))) ||
                (kind == EnemyKind.Xenomorph && (XenomorphNativePhase((XenomorphAI)ai, (AlienXenomorph)mook) || MeleeCommitted(ai, xenoCooldowns))) ||
                (IsNewMelee(kind) && (GroundPathNativePhase(ai, mook) || kind == EnemyKind.Brute && BruteCommitted(ai)))) return;
            int target = player;
            if (!Targets.Sight(mook, mook.X, mook.Y, 0, ai.sightRangeX, ai.sightRangeY, ref target) ||
                PreferNativeNPC(ai, mook, true, HeroController.GetPlayerPosition(target))) return;
            // Only replace the native discovery greeting, never a jump, attack or scripted action.
            ClearDiscoveryQueue(ai);
        }

        internal static void ClearDiscoveryQueue(PolymorphicAI ai)
        {
            if (DiscoveryPending(ai)) return;
            float remaining = 0f;
            foreach (ActionObject action in ai.actionQueue)
            {
                if (action.type != EnemyActionType.Wait && action.type != EnemyActionType.GreetPlayer &&
                    action.type != EnemyActionType.FacePoint && action.type != EnemyActionType.PlaySpecialSound) return;
                if (action.type == EnemyActionType.Wait) remaining += Mathf.Max(0f, action.duration);
            }
            float strength = Plugin.Settings.Value(ai.GetComponent<Unit>(), Enhancement.Reaction);
            if (strength <= 0f) return;
            ai.ClearActionQueue(true);
            if (strength < 1f && remaining > 0f)
            {
                ai.AddAction(EnemyActionType.Wait, remaining * (1f - strength));
                discoveryWaits[ai] = ai.actionQueue[0];
            }
        }

        internal static bool DiscoveryPending(PolymorphicAI ai)
        {
            ActionObject wait;
            if (!discoveryWaits.TryGetValue(ai, out wait)) return false;
            if (ai.actionQueue.Contains(wait)) return true;
            discoveryWaits.Remove(ai); return false;
        }

        internal static bool Tick(PolymorphicAI ai, Mook mook, ref int seenPlayer, bool force)
        {
            if (Plugin.Enabled && DiscoveryPending(ai)) return true;
            if (NinjaNativePhase(ai, mook)) return false;
            EnemyKind kind = mook != null ? Kind(ai, mook) : EnemyKind.Unsupported;
            if (kind == EnemyKind.Scout)
            {
                RefreshScout((ScoutAI)ai, mook);
                return false;
            }
            if (!Supported(ai, mook))
            {
                RestoreJetpackHeight(mook as MookJetpack);
                memories.Remove(ai);
                return false;
            }
            bool flight = IsJetpack(kind);
            SharedPlayer(ai, mook, ref seenPlayer);
            if (kind == EnemyKind.Elite) return EliteTick((BigGuyEliteAI)ai, (MookBigGuyElite)mook, ref seenPlayer, force);
            if (CommandKind(kind)) return CommandTick(ai, mook, ref seenPlayer, force);
            if (AggressiveGround(ai, mook)) return GroundTick(ai, mook, ref seenPlayer, force);
            if (IsNewMelee(kind)) return NewMeleeTick(ai, mook, ref seenPlayer, force);
            if (kind == EnemyKind.Mosquito) return false;
            if (kind == EnemyKind.LostSoul) return false; // Native flying input has its own opportunity hook.
            if (IsUndead(kind)) return UndeadTick(ai, mook, ref seenPlayer, force);
            if (kind == EnemyKind.Dog) return DogTick((DogAI)ai, (MookDog)mook, ref seenPlayer, force);
            if (kind == EnemyKind.Xenomorph) return XenomorphTick((XenomorphAI)ai, (AlienXenomorph)mook, ref seenPlayer, force);
            bool facehugger = kind == EnemyKind.Facehugger;
            if (facehugger && FacehuggerNativePhase((FacehuggerAI)ai, (AlienFaceHugger)mook)) return false;
            if (flight && JetpackNativePhase((MookJetpack)mook))
            {
                RestoreJetpackHeight((MookJetpack)mook);
                return false;
            }
            if (mook is MookRiotShield && !((MookRiotShield)mook).hasShield)
            {
                memories.Remove(ai);
                return false;
            }
            if (mook.IsIncapacitated() || mook.blindTime > 0f || (!flight && !mook.IsOnGround()) ||
                (ai.mentalState != MentalState.Alerted && ai.mentalState != MentalState.Idle &&
                 ai.mentalState != MentalState.Suspicious)) return false;
            if (ai.mentalState == MentalState.Idle &&
                !SortOfFollow.IsItSortOfVisible(mook.X, mook.Y, 128f, 128f)) return false;

            Memory memory = GetMemory(ai, mook);
            if (facehugger && (FacehuggerCommitted(ai, mook) ||
                (ai.actionQueue.Count > 0 && ai.actionQueue[0].type == EnemyActionType.Wait))) return true;
            // Native SuicideAI owns every frame after ignition, including its next charge actions.
            if (SuicideCommitted(ai)) return false;
            if (kind == EnemyKind.Suicide && (!Plugin.Settings.Enabled(ai, mook, Enhancement.Pursuit) ||
                HasAction(ai, EnemyActionType.PlaySpecialSound))) return false;
            // Finish the whole burst and its cooldown before reacquiring or avoiding a grenade.
            if (kind == EnemyKind.Bruiser)
            {
                if (HasAction(ai, EnemyActionType.Fire)) memory.Plan = Plan.Attack;
                // Also covers a cooldown kept across a toggle, when local memory was cleared.
                if (ai.actionQueue.Count > 0) return true;
            }
            // A committed throw must reach its release frame without changing aim or restarting Fire.
            if (mook is MookGrenadier && ((bool)throwing.GetValue(mook) || GroundCommitted(ai))) return true;
            float now = Time.time;
            if (!force && now < memory.NextSense) return false;
            memory.NextSense = now + ResponseInterval(mook);

            if (!flight && kind != EnemyKind.Suicide && Plugin.Settings.Enabled(ai, mook, Enhancement.GrenadeAvoidance) && TryRetreat(ai, mook, memory)) return true;
            if (memory.Plan == Plan.Retreat)
            {
                ai.ClearActionQueue(true);
                memory.Plan = Plan.None;
            }
            if (!ai.IsAlerted())
            {
                if (flight) RestoreJetpackHeight((MookJetpack)mook);
                return false;
            }

            int target = seenPlayer;
            bool visible = Targets.Sight(mook, mook.X, mook.Y, 0,
                (float)ai.sightRangeX, (float)ai.sightRangeY, ref target);
            Vector2 point = visible ? (Vector2)HeroController.GetPlayerPosition(target) : Vector2.zero;
            if (PreferNativeNPC(ai, mook, visible, point))
            {
                if (flight) RestoreJetpackHeight((MookJetpack)mook);
                memories.Remove(ai);
                return false;
            }
            if (visible)
            {
                seenPlayer = target;
                memory.Player = target;
                memory.LastSeen = HeroController.GetPlayerPosition(target);
                memory.SeenAt = now;
                if (flight) return JetpackCombat(ai, (MookJetpack)mook, memory, force);
                if (facehugger) return FacehuggerCombat((FacehuggerAI)ai, (AlienFaceHugger)mook, memory);
                if (kind == EnemyKind.Suicide) return SuicideCombat(ai, mook, memory, force);
                if (kind == EnemyKind.Bruiser) return BruiserCombat(ai, mook, memory, force);
                if (kind != EnemyKind.Trooper)
                    return SpecialistCombat(ai, mook, memory, force);
                if (Plugin.Settings.Enabled(ai, mook, Enhancement.Pursuit) && Mathf.Abs(memory.LastSeen.x - mook.X) > 128f &&
                    TryPursue(ai, mook, memory)) return true;
                if (!Plugin.Settings.Has(mook, Enhancement.Attack)) return false;
                Attack(ai, mook, memory, force);
                return true;
            }

            if (Plugin.Settings.Enabled(ai, mook, Enhancement.Memory) && memory.Player >= 0 &&
                Targets.Alive(memory.Player) && now - memory.SeenAt <= MemorySeconds(mook))
            {
                if (flight) return JetpackSearch(ai, (MookJetpack)mook, memory, force);
                if (Plugin.Settings.Enabled(ai, mook, Enhancement.Pursuit) && TryPursue(ai, mook, memory)) return true;
                Search(ai, mook, memory, force);
                return true;
            }

            // Sound/NPC alerts have no enhanced player memory. Let native AI finish them.
            if (memory.Player < 0)
            {
                if (flight) RestoreJetpackHeight((MookJetpack)mook);
                memories.Remove(ai);
                return false;
            }
            // Expire knowledge explicitly, including the queued fire/movement, and replicate the transition.
            if (flight) RestoreJetpackHeight((MookJetpack)mook);
            memory.Player = -1;
            memory.Plan = Plan.None;
            seenPlayer = -10;
            ai.SetMentalState(MentalState.Suspicious);
            ai.ClearActionQueue(true);
            ai.AddAction(EnemyActionType.Wait, 0.3f);
            return true;
        }

        private static void Attack(PolymorphicAI ai, Mook mook, Memory memory, bool force)
        {
            int direction = memory.LastSeen.x < mook.X ? -1 : 1;
            if (!force && memory.Plan == Plan.Attack && memory.Direction == direction && ai.actionQueue.Count > 0)
                return;
            bool turning = ai.FacingDirection != direction;
            Begin(ai, memory, Plan.Attack, 0, direction);
            QueueAttackActions(ai, mook, direction, turning, ai.attackTime, Mathf.Max(0.2f, ai.delayBetweenFiring));
        }

        private static void QueueAttackActions(PolymorphicAI ai, Mook mook, int direction,
            bool facePoint, float fireTime, float waitTime)
        {
            if (facePoint) ai.AddAction(EnemyActionType.FacePoint, new GridPoint(mook.collumn + direction, mook.row), 0f);
            ai.AddAction(EnemyActionType.Fire, fireTime);
            ai.AddAction(EnemyActionType.Wait, waitTime);
        }

        private static bool TryPursue(PolymorphicAI ai, Mook mook, Memory memory)
        { return PursuePoint(ai, mook, memory, memory.LastSeen); }

        private static bool PursuePoint(PolymorphicAI ai, Mook mook, Memory memory, Vector2 point)
        {
            if (Mathf.Abs(point.y - mook.Y) > 20f || Mathf.Abs(point.x - mook.X) < 18f)
                return false;
            int pursuitTiles = PursuitTiles(mook);
            int targetColumn = Mathf.Clamp(Map.GetCollumn(point.x),
                memory.AnchorColumn - pursuitTiles, memory.AnchorColumn + pursuitTiles);
            int direction = System.Math.Sign(targetColumn - mook.collumn);
            if (direction == 0) return false;
            int destination = mook.collumn;
            int steps = System.Math.Min(2, System.Math.Abs(targetColumn - mook.collumn));
            for (int step = 1; step <= steps; step++)
            {
                int column = mook.collumn + direction * step;
                if (!SafeStep(mook, column)) break;
                destination = column;
            }
            if (destination == mook.collumn) return false;
            if (memory.Plan == Plan.Pursue && ai.actionQueue.Count > 0)
            {
                ActionObject current = ai.actionQueue[0];
                if (current.type == EnemyActionType.Move && current.gridPoint != null &&
                    current.gridPoint.row == mook.row && System.Math.Sign(current.gridPoint.collumn - mook.collumn) == direction &&
                    SafeRoute(mook, current.gridPoint.collumn)) return true;
            }
            Begin(ai, memory, Plan.Pursue, destination, direction);
            ai.AddAction(EnemyActionType.Move, new GridPoint(destination, mook.row));
            ai.AddAction(EnemyActionType.Wait, 0.15f);
            Searches++;
            return true;
        }

        private static void Search(PolymorphicAI ai, Mook mook, Memory memory, bool force)
        {
            if (!force && memory.Plan == Plan.Search && ai.actionQueue.Count > 0) return;
            int direction = -ai.FacingDirection;
            Begin(ai, memory, Plan.Search, 0, direction);
            ai.AddAction(EnemyActionType.FacePoint, new GridPoint(mook.collumn + direction, mook.row), 0f);
            ai.AddAction(EnemyActionType.Wait, 0.45f);
            Searches++;
        }

        private static bool SafeStep(Mook mook, int column)
        {
            EnemyKind kind = Kind(mook.enemyAI, mook);
            if (kind == EnemyKind.Skinless) return UndeadRoute(mook, column * 16f);
            if (kind == EnemyKind.Brute || kind == EnemyKind.Melter) return DogRoute((MookDog)mook, column * 16f);
            if (kind == EnemyKind.Elite) return ArmouredStep(mook, column);
            if (CommandKind(kind)) return UndeadRoute(mook, column * 16f);
            if (AggressiveGround(mook.enemyAI, mook)) return UndeadRoute(mook, column * 16f);
            if (mook.GetType() == typeof(UndeadTrooper) || mook.GetType() == typeof(MookSuicideUndead)) return UndeadRoute(mook, column * 16f);
            if (mook.GetType() == typeof(MookDog) || mook.GetType() == typeof(HellDog)) return DogRoute((MookDog)mook, column * 16f);
            if (mook.GetType() == typeof(AlienXenomorph)) return XenomorphRoute((AlienXenomorph)mook, column * 16f);
            if (mook.GetType() == typeof(AlienFaceHugger)) return FacehuggerRoute(mook, column * 16f);
            if (mook is MookArmouredGuy) return ArmouredStep(mook, column);
            if (!Map.IsBlockSolid(column, mook.row - 1) || Map.IsBlockSolid(column, mook.row) ||
                Map.IsBlockSolid(column, mook.row + 1)) return false;
            Vector3 start = new Vector3(mook.X, mook.Y + 7f, 0f);
            Vector3 delta = new Vector3((float)(column * 16) - mook.X, 0f, 0f);
            return !Physics.Raycast(start, delta, delta.magnitude, Map.groundLayer | Map.fragileLayer);
        }

        private static bool SafeRoute(Mook mook, int destination)
        {
            int distance = System.Math.Abs(destination - mook.collumn);
            if (distance > PursuitTiles(mook)) return false;
            int direction = System.Math.Sign(destination - mook.collumn);
            for (int i = 1; i <= distance; i++)
                if (!SafeStep(mook, mook.collumn + direction * i)) return false;
            return true;
        }

        private static float Clearance(float x, float y, Mook mook)
        {
            Bounds body = new Bounds(new Vector3(x, y + mook.height * 0.5f, 0f), new Vector3(mook.HalfWidth * 2f, mook.height, 0f));
            return PlayerSkillThreats.Clearance(body);
        }

        private static bool TryRetreat(PolymorphicAI ai, Mook mook, Memory memory)
        {
            PlayerSkillThreats.Gather(mook);
            if (PlayerSkillThreats.Areas.Count == 0) return false;
            float current = Clearance(mook.X, mook.Y, mook);
            if (current >= 0f) return false;
            int destination = mook.collumn;
            float bestScore = current;
            for (int direction = -1; direction <= 1; direction += 2)
            {
                for (int step = 1; step <= 6; step++)
                {
                    int column = mook.collumn + direction * step;
                    if (!SafeStep(mook, column)) break;
                    float score = Mathf.Min(8f, Clearance((float)(column * 16), mook.Y, mook)) - step * 0.25f;
                    if (score > bestScore + 1f) { bestScore = score; destination = column; }
                }
            }
            if (destination == mook.collumn) return false;
            if (memory.Plan == Plan.Retreat && ai.actionQueue.Count > 0 &&
                memory.Destination == destination && SafeRoute(mook, destination)) return true;
            Begin(ai, memory, Plan.Retreat, destination, System.Math.Sign(destination - mook.collumn));
            ai.AddAction(EnemyActionType.Move, new GridPoint(destination, mook.row));
            ai.AddAction(EnemyActionType.Wait, 0.1f);
            Retreats++;
            return true;
        }

        private static void Begin(PolymorphicAI ai, Memory memory, Plan plan, int destination, int direction)
        {
            if (memory.PathGoal != null) { ai.GetComponent<PathAgent>().CurrentPath = null; memory.PathGoal = null; }
            if (ai.GetType() == typeof(FacehuggerAI)) ai.GetComponent<PathAgent>().CurrentPath = null;
            ai.ClearActionQueue(true);
            memory.Plan = plan;
            memory.Destination = destination;
            memory.Direction = direction;
            Plans++;
        }

        private static void EndMemoryPlan(PolymorphicAI ai, Memory memory, ref int seenPlayer)
        {
            Begin(ai, memory, Plan.None, 0, 0);
            memory.Player = -1; seenPlayer = -10;
            ai.SetMentalState(MentalState.Suspicious); ai.AddAction(EnemyActionType.Wait, 0.3f);
        }

        internal static void Forget(PolymorphicAI ai)
        {
            RestoreJetpackHeight(ai.GetComponent<MookJetpack>());
            memories.Remove(ai);
            faceCooldowns.Remove(ai);
            xenoCooldowns.Remove(ai);
            dogCooldowns.Remove(ai);
            undeadCooldowns.Remove(ai);
            groundCooldowns.Remove(ai);
            discoveryWaits.Remove(ai);
            MookNinjaAI ninja = ai as MookNinjaAI;
            if (ninja != null) { ninjaWarnings.Remove(ninja); ninjaRevealsSent.Remove(ninja); }
        }

        internal static void Reset(bool cancelOwnedPlans)
        {
            EnemyCatalogue.ClearVariantNames();
            WormController.Reset();
            VehicleController.Reset();
            BossController.Reset();
            SkillThreats.Reset();
            if (cancelOwnedPlans)
                foreach (KeyValuePair<PolymorphicAI, Memory> pair in memories)
                {
                    if (pair.Key == null || !pair.Key.IsMine || pair.Value.Plan == Plan.None) continue;
                    Mook mook = pair.Key.GetComponent<Mook>();
                    if (mook == null || mook.playerNum >= 0 || mook.beingControlledByTriggerAction || !mook.IsMine) continue;
                    EnemyKind kind = Kind(pair.Key, mook);
                    if (!(kind == EnemyKind.Xenomorph && MeleeCommitted(pair.Key, xenoCooldowns)) &&
                        !(IsNewMelee(kind) && NewMeleePreserves(pair.Key, mook)) &&
                        !(AggressiveGround(pair.Key, mook) && (GroundCommitted(pair.Key) || GroundNativePhase(pair.Key, mook))) &&
                        !(CommandKind(kind) && (GroundCommitted(pair.Key) || GroundNativePhase(pair.Key, mook))) &&
                        !(kind == EnemyKind.Elite && (ElitePhase((BigGuyEliteAI)pair.Key, (MookBigGuyElite)mook) || EliteCommitted(pair.Key))) &&
                        !(IsUndead(kind) && (UndeadCommitted(pair.Key) || UndeadNativePhase(pair.Key, mook))) &&
                        !(kind == EnemyKind.Dog && (MeleeCommitted(pair.Key, dogCooldowns) || DogSpecialPhase((DogAI)pair.Key, (MookDog)mook))) &&
                        kind != EnemyKind.Scout && !NinjaNativePhase(pair.Key, mook) &&
                        !(kind == EnemyKind.Facehugger && FacehuggerCommitted(pair.Key, mook)) &&
                        !(IsJetpack(kind) && pair.Value.FlightCooldown != null && pair.Key.actionQueue.Contains(pair.Value.FlightCooldown)) &&
                        !ArmouredNativePhase(mook) && !SuicideCommitted(pair.Key) && !(kind == EnemyKind.Bruiser &&
                        pair.Value.Plan == Plan.Attack && pair.Key.actionQueue.Count > 0))
                    {
                        if (pair.Value.PathGoal != null) pair.Key.GetComponent<PathAgent>().CurrentPath = null;
                        pair.Key.ClearActionQueue(true);
                    }
                }
            memories.Clear();
            RestoreJetpackHeights();
            discoveryWaits.Clear();
            ninjaRevealsSent.Clear();
            mapUnits = null;
        }
    }
}
