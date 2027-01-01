using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace PerformanceOptimizer
{
    [HarmonyPatch]
    internal static class FragmentQueries
    {
        private static readonly Collider[] empty = new Collider[0];
        private static readonly Collider[] single = new Collider[1];
        private static readonly Collider[] probe = new Collider[2];
        private static int requests;
        private static bool busy;

        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(Shrapnel), "RunMovement", null, null);
            var motion = typeof(float).MakeByRefType();
            var bounce = typeof(bool).MakeByRefType();
            yield return AccessTools.Method(typeof(Map), "ConstrainToBlocks", new[] {
                typeof(MonoBehaviour), typeof(float), typeof(float), typeof(float),
                motion, motion, bounce, bounce, typeof(bool)
            }, null);
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            foreach (var code in instructions)
            {
                var method = code.operand as MethodInfo;
                string hook = null;
                if (method != null && __originalMethod.DeclaringType == typeof(Shrapnel)
                    && method.DeclaringType == typeof(Map) && method.Name == "InsideWall")
                    hook = "Inside";
                if (method != null && __originalMethod.DeclaringType == typeof(Map)
                    && method.DeclaringType == typeof(Physics) && method.Name == "OverlapSphere")
                    hook = method.GetParameters().Length == 3 ? "QueryDefault" : "Query";
                if (hook != null)
                {
                    // RunMovement's this or ConstrainToBlocks' obj identifies the caller.
                    yield return new CodeInstruction(OpCodes.Ldarg_0, null).MoveLabelsFrom(code);
                    code.operand = AccessTools.Method(typeof(FragmentQueries), hook, null, null);
                }
                yield return code;
            }
        }

        private static bool UseBuffer(MonoBehaviour obj)
        {
            // Grenades also derive from Shrapnel and can trigger callbacks while enumerating.
            if (!(obj is Gib) && (!(obj is Shrapnel) || obj.GetType() != typeof(Shrapnel))) return false;
            if (!Plugin.Settings.FragmentCollisions || ReferenceEquals(Plugin.Current, null)) return false;
            if (++requests >= 32) busy = true;
            return busy;
        }

        internal static void EndFrame()
        {
            if (requests < 16) busy = false;
            requests = 0;
        }

        internal static void Clear()
        {
            requests = 0;
            busy = false;
            single[0] = probe[0] = probe[1] = null;
        }

        private static bool Inside(float x, float y, float size, bool strict, Shrapnel obj)
        {
            if (!UseBuffer(obj)) return Map.InsideWall(x, y, size, strict);
            return Physics.OverlapSphereNonAlloc(new Vector3(x, y, 0f), size * 0.5f, probe,
                strict ? Map.groundLayerStrict : Map.groundLayer, QueryTriggerInteraction.UseGlobal) > 0;
        }

        private static Collider[] QueryDefault(Vector3 center, float radius, int mask, MonoBehaviour obj)
        {
            return Query(center, radius, mask, QueryTriggerInteraction.UseGlobal, obj);
        }

        private static Collider[] Query(Vector3 center, float radius, int mask, QueryTriggerInteraction trigger, MonoBehaviour obj)
        {
            if (UseBuffer(obj))
            {
                int hits = Physics.OverlapSphereNonAlloc(center, radius, probe, mask, trigger);
                if (hits == 0) return empty;
                if (hits == 1) { single[0] = probe[0]; return single; }
            }
            // A full probe cannot tell how many colliders were present or their order.
            return Physics.OverlapSphere(center, radius, mask, trigger);
        }
    }
}
