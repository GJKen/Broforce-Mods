using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace EnemyAIEnhancement
{
    internal sealed class EnemyHealthApplied : MonoBehaviour { }

    [HarmonyPatch]
    internal static class EnemyHealth
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (Type type in typeof(Unit).Assembly.GetTypes())
            {
                if (!typeof(Unit).IsAssignableFrom(type)) continue;
                MethodInfo start = type.GetMethod("Start", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
                if (start != null && start.ReturnType == typeof(void)) yield return start;
            }
        }

        private static void Postfix(Unit __instance, MethodBase __originalMethod)
        {
            // Only the outermost override may scale: Mookopter.Start adds native
            // multiplayer health after Tank.Start has already returned.
            if (__originalMethod.DeclaringType != AccessTools.Method(__instance.GetType(), "Start", Type.EmptyTypes, null).DeclaringType) return;
            Apply(__instance);
        }

        internal static void Apply(Unit unit)
        {
            if (!Plugin.Enabled || unit.IsHero || unit.playerNum >= 0 || unit.health <= 0 ||
                unit.GetComponent<EnemyHealthApplied>() != null) return;
            EnemyId id = EnemyCatalogue.Identify(unit);
            // Native destructible guns inherit the vehicle's setting.
            for (Transform parent = unit.transform.parent; id == EnemyId.Unsupported && parent != null; parent = parent.parent)
            {
                Unit owner = parent.GetComponent<Unit>();
                if (owner != null)
                {
                    if (owner.IsHero || owner.playerNum >= 0) return;
                    id = EnemyCatalogue.Identify(owner);
                }
            }
            float multiplier = Plugin.Settings.HealthMultiplier(id);
            if (multiplier == 1f) return;
            unit.gameObject.AddComponent<EnemyHealthApplied>();
            unit.maxHealth = Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(unit.maxHealth, unit.health) * multiplier));
            unit.health = Mathf.Max(1, Mathf.RoundToInt(unit.health * multiplier));
        }
    }
}
