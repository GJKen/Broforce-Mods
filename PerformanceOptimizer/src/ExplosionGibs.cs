using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace PerformanceOptimizer
{
    // ExplodeUnits multiplies its yI argument in the unit loop. A grenade can therefore
    // launch the 24th victim's gibs at 400 * 1.5^24 / 4, causing thousands of recursive
    // terrain queries per piece. Keep the damage call intact and correct the gib impulse.
    [HarmonyPatch(typeof(Map), "ExplodeUnits")]
    internal static class ExplosionGibs
    {
        private struct Hit
        {
            internal Unit victim;
            internal float received, visual;
        }

        private static Hit current;

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            var initial = generator.DeclareLocal(typeof(float));
            yield return new CodeInstruction(OpCodes.Ldarg_S, (byte)8);
            yield return new CodeInstruction(OpCodes.Stloc, initial);
            bool found = false;
            foreach (var code in instructions)
            {
                var method = code.operand as MethodInfo;
                // The inner blast calls this overload with knock=false. The outer ring
                // passes zero damage and forceTumble and must keep its original call.
                if (!found && method != null && method.DeclaringType == typeof(Map)
                    && method.Name == "KnockAndDamageUnit" && method.GetParameters().Length == 11)
                {
                    yield return new CodeInstruction(OpCodes.Ldloc, initial).MoveLabelsFrom(code);
                    yield return new CodeInstruction(OpCodes.Ldarg_S, (byte)8);
                    yield return new CodeInstruction(OpCodes.Ldarg_3, null);
                    yield return new CodeInstruction(OpCodes.Ldarg_S, (byte)7);
                    code.operand = AccessTools.Method(typeof(ExplosionGibs), "Damage", null, null);
                    found = true;
                }
                yield return code;
            }
            if (!found) throw new InvalidOperationException("Missing inner blast damage call");
        }

        private static void Damage(MonoBehaviour sender, Unit unit, int damage, DamageType kind,
            float vx, float vy, int direction, bool knock, float x, float y, bool send,
            float initial, float accumulated, float range, float force)
        {
            Hit previous = current;
            current = new Hit();
            try
            {
                if (Plugin.Settings.ExplosionImpulse && unit is Mook && !unit.IsHero)
                {
                    float dx = unit.X - x;
                    float lift = Mathf.Abs(dx) < range * 0.4f ? initial * 1.5f : initial;
                    if (lift != accumulated)
                    {
                        // Recompute the radial component before adding the lift. Subtracting
                        // a very large accumulated impulse would lose the radial speed.
                        float dy = unit.Y + unit.height * 0.5f - y;
                        float distance = Mathf.Sqrt(dx * dx + dy * dy);
                        current.victim = unit;
                        current.received = vy;
                        current.visual = distance > 0f ? dy / distance * force + lift : 0f;
                    }
                }
                Map.KnockAndDamageUnit(sender, unit, damage, kind, vx, vy, direction, knock, x, y, send);
            }
            finally
            {
                current = previous; // Chain explosions can enter this method recursively.
            }
        }

        // The base Gib method passes the impulse to both CreateGibEffects (captured by
        // CustomMapMultiplayer) and GibRPC. Correct it here before either copy escapes.
        [HarmonyPatch]
        private static class Launch
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(TestVanDammeAnim), "Gib", null, null);
                // Client-side hit prediction can draw gibs without entering Gib.
                yield return AccessTools.Method(typeof(TestVanDammeAnim), "CreateGibs", null, null);
            }

            private static void Prefix(TestVanDammeAnim __instance, ref float yI)
            {
                if (!ReferenceEquals(current.victim, __instance)) return;
                float expected = __instance.yI + current.received + __instance.yIBlast;
                if (yI == expected || Mathf.Approximately(yI, expected))
                    yI = __instance.yI + current.visual + __instance.yIBlast;
                else if (yI == current.received)
                    yI = current.visual;
                else return;
                current.victim = null; // Do not correct the same hit again in CreateGibs.
            }
        }
    }
}
