using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace EnemyAIEnhancement
{
    internal static class Targets
    {
        internal static bool Alive(int player)
        {
            if (player < 0 || player >= 4 || HeroController.players[player] == null) return false;
            TestVanDammeAnim character = HeroController.players[player].character;
            // Player.IsAlive also includes rescue/server waits without a spawned character.
            return character != null && character.gameObject.activeInHierarchy &&
                character.health > 0 && character.actionState != ActionState.Dead;
        }

        internal static bool Available(int faction, int player)
        {
            return Alive(player) && GameModeController.DoesPlayerNumDamage(faction, player) &&
                !HeroController.players[player].character.IsInStealthMode();
        }

        internal static bool Sight(Unit observer, float x, float y, int direction, float rangeX, float rangeY, ref int player)
        {
            return Sight(observer, x, y, direction, 0, rangeX, rangeY, ref player);
        }

        private static bool Sight(Unit observer, float x, float y, int direction, int vertical, float rangeX, float rangeY, ref int player)
        {
            int selected = -1; float best = float.PositiveInfinity;
            for (int i = 0; i < 4; i++)
            {
                if (!Available(observer.playerNum, i)) continue;
                Vector3 point = HeroController.GetPlayerPosition(i);
                float dx = point.x - (x - direction * 5f), dy = point.y - (y + 10f);
                if (Mathf.Abs(dx) >= rangeX || Mathf.Abs(dy) >= rangeY ||
                    direction != 0 && Mathf.Sign(dx) != Mathf.Sign(direction) ||
                    vertical != 0 && Mathf.Sign(dy) != Mathf.Sign(vertical)) continue;
                Vector3 origin = new Vector3(x, y + 6f, 0f);
                Vector3 delta = new Vector3(point.x, point.y + 6f, 0f) - origin;
                if (Physics.Raycast(origin, delta, Mathf.Max(0f, delta.magnitude - 6f), Map.groundLayer | Map.fragileLayer)) continue;
                if (Mathf.Abs(dx) < best) { selected = i; best = Mathf.Abs(dx); }
            }
            if (selected < 0) return false;
            player = selected;
            return true;
        }

        // These wrappers affect only native calls in supported enemy AI methods, not hero/global queries.
        internal static bool NativeSightAny(float x, float y, float rangeX, float rangeY, ref int player, PolymorphicAI ai)
        {
            Mook mook = ai.GetComponent<Mook>();
            if (!Filter(ai, mook)) return HeroController.CanSeePlayer(x, y, rangeX, rangeY, ref player);
            return Sight(mook, x, y, 0, rangeX, rangeY, ref player);
        }

        internal static bool NativeSight(float x, float y, int direction, float rangeX, float rangeY, ref int player, PolymorphicAI ai)
        {
            Mook mook = ai.GetComponent<Mook>();
            if (!Filter(ai, mook)) return HeroController.CanSeePlayer(x, y, direction, rangeX, rangeY, ref player);
            return Sight(mook, x, y, direction, rangeX, rangeY, ref player);
        }

        internal static bool NativeSightVertical(float x, float y, int direction, int vertical, float rangeX, float rangeY, ref int player, PolymorphicAI ai)
        {
            Mook mook = ai.GetComponent<Mook>();
            if (!Filter(ai, mook)) return HeroController.CanSeePlayer(x, y, direction, vertical, rangeX, rangeY, ref player);
            return Sight(mook, x, y, direction, vertical, rangeX, rangeY, ref player);
        }

        internal static Unit NPC(float x, float y, int direction, int rangeX, int rangeY, int faction)
        {
            int target = int.MinValue; float targetX = 0f, targetY = 0f;
            if (!Map.CanSeeNPCEnemyUnit(x, y, direction, rangeX, rangeY, faction, ref target, ref targetX, ref targetY)) return null;
            for (int i = Map.units.Count - 1; i >= 0; i--)
            {
                Unit unit = Map.units[i];
                if (unit == null || unit.health <= 0 || unit.playerNum != target || unit.X != targetX || unit.Y != targetY || unit.IsInStealthMode()) continue;
                // Villagers can use faction 5 or a player's faction; distinguish the actual unit.
                // Player-controlled damage proxies share the player's faction.
                if (target >= 0 && target < 4 && !unit.IsEnemy) return null;
                return unit;
            }
            return null;
        }

        internal static bool NativeCombatSight(float x, float y, int direction, float rangeX, float rangeY, ref int player, PolymorphicAI ai)
        {
            Mook mook = ai.GetComponent<Mook>();
            if (!Filter(ai, mook)) return HeroController.CanSeePlayer(x, y, direction, rangeX, rangeY, ref player);
            int hero = player;
            bool visible = Sight(mook, x, y, direction, rangeX, rangeY, ref hero);
            Unit npc = NPC(x, y, direction, (int)rangeX, (int)rangeY, mook.playerNum);
            if (npc != null && (!visible || Vector2.Distance(new Vector2(x, y), new Vector2(npc.X, npc.Y)) <
                Vector2.Distance(new Vector2(x, y), HeroController.GetPlayerPosition(hero))))
            { player = npc.playerNum; return true; }
            if (visible) player = hero;
            return visible;
        }

        private static bool Filter(PolymorphicAI ai, Mook mook)
        {
            return Plugin.Enabled && mook != null && mook.playerNum < 0 && !Map.isEditing &&
                !mook.beingControlledByTriggerAction && Controller.Kind(ai, mook) != EnemyKind.Unsupported && Plugin.Settings.Any(mook);
        }
    }

    [HarmonyPatch]
    internal static class FilterNativePlayerSight
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return new MethodBase[] {
                AccessTools.Method(typeof(PolymorphicAI), "LookForEnemy", null, null),
                AccessTools.Method(typeof(PolymorphicAI), "CanSeeEnemyThisWay", null, null),
                AccessTools.Method(typeof(PolymorphicAI), "DoAlertedThink", null, null),
                AccessTools.Method(typeof(MookTrooperAI), "DoAlertedThink", null, null),
                AccessTools.Method(typeof(MookBazookaAi), "DoAlertedThink", null, null),
                AccessTools.Method(typeof(BigGuyAI), "DoAlertedThink", null, null),
                AccessTools.Method(typeof(XenomorphAI), "LookForEnemy", null, null),
                AccessTools.Method(typeof(XenomorphAI), "GetEnemyDistanceInfo", null, null),
                AccessTools.Method(typeof(DogAI), "IsEnemyNearbyInAttackRange", null, null)
            };
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            foreach (CodeInstruction instruction in instructions)
            {
                MethodInfo method = instruction.operand as MethodInfo;
                if (instruction.opcode == OpCodes.Call && method != null && method.DeclaringType == typeof(HeroController) &&
                    method.Name == "CanSeePlayer" && method.GetParameters().Length >= 5)
                {
                    CodeInstruction source = new CodeInstruction(OpCodes.Ldarg_0, null);
                    source.labels.AddRange(instruction.labels); instruction.labels.Clear();
                    source.blocks.AddRange(instruction.blocks); instruction.blocks.Clear();
                    yield return source;
                    instruction.operand = AccessTools.Method(typeof(Targets), __originalMethod.Name == "DoAlertedThink" ? "NativeCombatSight" :
                        method.GetParameters().Length == 5 ? "NativeSightAny" : method.GetParameters().Length == 6 ? "NativeSight" : "NativeSightVertical", null, null);
                }
                yield return instruction;
            }
        }
    }
}
