using System.Collections.Generic;
using HarmonyLib;
using System.Reflection;
using UnityEngine;

namespace EnemyAIEnhancement
{
    internal static partial class Controller
    {
        private static readonly FieldInfo dogHurt = AccessTools.Field(typeof(MookDog), "damagedDisableAttackTime");
        private static readonly FieldInfo dogScared = AccessTools.Field(typeof(Mook), "scaredTime");
        private static readonly FieldInfo dogHowl = AccessTools.Field(typeof(MookDog), "isHowling");
        private static readonly FieldInfo dogFetch = AccessTools.Field(typeof(DogAI), "fetchObject");
        private static readonly FieldInfo dogCorpse = AccessTools.Field(typeof(DogAI), "attractedToCorpse");
        private static readonly FieldInfo dogStanding = AccessTools.Field(typeof(TestVanDammeAnim), "standingHeadHeight");
        private static readonly FieldInfo hellGrowth = AccessTools.Field(typeof(HellDog), "growingFrames");
        private static readonly FieldInfo hellSpitting = AccessTools.Field(typeof(HellDog), "spittingBabies");
        private static readonly Dictionary<PolymorphicAI, ActionObject> dogCooldowns = new Dictionary<PolymorphicAI, ActionObject>();

        private static bool DogSpecialPhase(DogAI ai, MookDog dog)
        {
            return (bool)faceFirst.GetValue(ai) || ai.mentalState != MentalState.Alerted ||
                dog.IsIncapacitated() || dog.blindTime > 0f || dog.burnTime > 0f || Mathf.Abs(dog.xIBlast) > 20f ||
                (float)dogHurt.GetValue(dog) > 0f || (float)dogScared.GetValue(dog) > 0f || (bool)dogHowl.GetValue(dog) ||
                (bool)faceUsing.GetValue(dog) || (Transform)dogFetch.GetValue(ai) != null || (bool)dogCorpse.GetValue(ai) ||
                HasAction(ai, EnemyActionType.UseSpecial) || HasAction(ai, EnemyActionType.UseSpecial2) ||
                (dog.GetType() == typeof(HellDog) && ((int)hellGrowth.GetValue(dog) > 0 || (bool)hellSpitting.GetValue(dog)));
        }

        private static float DogHeight(MookDog dog)
        { return Mathf.Max(dog.height, Mathf.Max(dog.headHeight, (float)dogStanding.GetValue(dog))); }

        private static bool DogRoute(MookDog dog, float x)
        {
            float width = dog.HalfWidth, height = DogHeight(dog);
            if (Mathf.Min(x, dog.X) - width < 0f || Mathf.Max(x, dog.X) + width >= Map.Width * 16f ||
                dog.Y < 0f || dog.Y + height >= Map.Height * 16f) return false;
            Vector3 center = new Vector3(dog.X, dog.Y + 1f + height * 0.5f, 0f);
            Vector3 extents = new Vector3(width, height * 0.5f, 1f);
            return SupportedGroundRoute(dog, x, center, extents, true);
        }

        private static bool DogTick(DogAI ai, MookDog dog, ref int seenPlayer, bool force)
        {
            Memory memory;
            memories.TryGetValue(ai, out memory);
            if (memory != null && memory.DogFaction != dog.playerNum) { memories.Remove(ai); return false; }
            if (DogSpecialPhase(ai, dog)) return false;
            // Hold and delay can outlive Fire and the attack jump. Never replan them in midair.
            if (MeleeCommitted(ai, dogCooldowns)) return true;
            if (!dog.IsOnGround() || (dog.actionState != ActionState.Idle && dog.actionState != ActionState.Running)) return false;
            if (seenPlayer == -1) { memories.Remove(ai); return false; }
            PathAgent agent = ai.GetComponent<PathAgent>();
            if ((memory == null || memory.PathGoal == null) && (HasAction(ai, EnemyActionType.FollowPath) || (agent != null && agent.CurrentPath != null)) ||
                HasAction(ai, EnemyActionType.Jump) || (ai.actionQueue.Count > 0 &&
                (ai.actionQueue[0].type == EnemyActionType.Wait || memory == null))) return false;
            float now = Time.time;
            int target = seenPlayer;
            bool visible; Vector2 hero;
            memory = SenseGroundTarget(ai, dog, memory, force, now, ai.sightRangeY, ref target, out visible, out hero);
            if (memory == null) return false;
            if (Plugin.Settings.Has(dog, Enhancement.GrenadeAvoidance) && TryRetreat(ai, dog, memory)) return true;
            if (visible)
            {
                seenPlayer = target; SampleVisible(memory, dog, target, hero, now);
                float jump = ai.jumpWhileAttacking ? (dog.useAttackJumpForceForAttack ? dog.attackJumpForce : dog.jumpForce) : 0f;
                float run = Mathf.Max(dog.speed, dog.useNewFrames ? dog.awareMegaRunSpeed : dog.awareRunSpeed);
                float travel = Mathf.Max(24f, run * (ai.attackTime + Mathf.Max(ai.attackHoldFireDuration + ai.attackHoldFireDelay, 2f * jump / 726f)));
                Vector2 aim = MeleeAttackPoint(memory, dog, ai.attackHoldFireDelay, run);
                float reach = Mathf.Max(18f, Mathf.Min(ai.attackRangeX, travel));
                if (Mathf.Abs(aim.y - dog.Y) > 16f || Mathf.Abs(aim.x - dog.X) > reach)
                    return Plugin.Settings.Has(dog, Enhancement.Pursuit) && InterceptPursue(ai, dog, memory, true);
                if (!Plugin.Settings.Has(dog, Enhancement.Attack)) return false;
                int direction = aim.x < dog.X ? -1 : 1;
                float rise = jump * jump / 1452f, height = DogHeight(dog);
                if (dog.Y + height + rise >= Map.Height * 16f || !DogRoute(dog, dog.X + direction * travel) ||
                    Physics.CheckBox(new Vector3(dog.X + direction * travel * 0.5f, dog.Y + 1f + (height + rise) * 0.5f, 0f),
                    new Vector3(travel * 0.5f + dog.HalfWidth, (height + rise) * 0.5f, 1f), Quaternion.identity, Map.groundLayer | Map.fragileLayer)) return false;
                Begin(ai, memory, Plan.Attack, 0, direction);
                memory.PursuitPoint = aim;
                QueueAttackActions(ai, dog, direction, true, ai.attackTime, Mathf.Max(ai.delayBetweenFiring, ai.attackHoldFireDuration + ai.attackHoldFireDelay));
                dogCooldowns[ai] = ai.actionQueue[ai.actionQueue.Count - 1];
                return true;
            }
            if (Plugin.Settings.Has(dog, Enhancement.Memory) && memory.Player >= 0 && Targets.Alive(memory.Player) && now - memory.SeenAt <= MemorySeconds(dog))
            {
                if (Plugin.Settings.Has(dog, Enhancement.Pursuit) && InterceptPursue(ai, dog, memory, false)) return true;
                Search(ai, dog, memory, force); return true;
            }
            memory.Player = -1; memory.Plan = Plan.None; seenPlayer = -10;
            ai.SetMentalState(MentalState.Suspicious); ai.ClearActionQueue(true); ai.AddAction(EnemyActionType.Wait, 0.3f);
            return true;
        }
    }

    [HarmonyPatch(typeof(DogAI), "DoAlertedThink")]
    internal static class PlanDogCombat
    {
        private static bool Prefix(DogAI __instance, Mook ___mook, ref int ___seenEnemyNum)
        { return ___mook == null || Controller.Kind(__instance, ___mook) != EnemyKind.Dog || !Controller.Tick(__instance, ___mook, ref ___seenEnemyNum, true); }
    }
}
