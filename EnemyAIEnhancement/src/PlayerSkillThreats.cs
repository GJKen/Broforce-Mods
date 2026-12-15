using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace EnemyAIEnhancement
{
    // Optional character API. The delegate is bound only when a player changes character.
    internal static class AttackProviders
    {
        private delegate void CollectThreats(float horizon, List<Bounds> melee, List<Bounds> skills);
        private static readonly TestVanDammeAnim[] owners = new TestVanDammeAnim[4];
        private static readonly CollectThreats[] providers = new CollectThreats[4];
        private static readonly List<Bounds> melee = new List<Bounds>();
        private static readonly List<Bounds> skills = new List<Bounds>();
        internal static readonly List<CombatThreat> Traces = new List<CombatThreat>();

        internal static bool Bound(int player) { return providers[player] != null; }

        internal static bool Collect(int player, TestVanDammeAnim hero, Unit observer, List<Bounds> areas)
        {
            if (!ReferenceEquals(owners[player], hero))
            {
                owners[player] = hero;
                providers[player] = null;
                MethodInfo method = hero.GetType().GetMethod("CollectAttackThreats", BindingFlags.Instance | BindingFlags.Public,
                    null, new[] { typeof(float), typeof(List<Bounds>), typeof(List<Bounds>) }, null);
                if (method != null && method.ReturnType == typeof(void) && !method.ContainsGenericParameters)
                    providers[player] = (CollectThreats)Delegate.CreateDelegate(typeof(CollectThreats), hero, method);
            }
            if (!Bound(player)) return false;
            melee.Clear(); skills.Clear();
            try { providers[player](0.3f, melee, skills); }
            catch (Exception error)
            {
                providers[player] = null;
                Debug.LogWarning("[EnemyAIEnhancement] CollectAttackThreats disabled for " + hero.GetType().FullName + ": " + error);
                return false;
            }
            Vector3 origin = new Vector3(observer.X, observer.Y + 8f, 0f);
            foreach (Bounds area in skills)
                if (area.SqrDistance(origin) <= 450f * 450f && BossController.Sight(observer, origin, area.center))
                    SkillThreats.Add(observer, areas, area, hero.playerNum);
            foreach (Bounds area in melee)
            {
                if (!SkillThreats.Add(observer, SkillThreats.MeleeAreas, area, hero.playerNum)) continue;
                // Keep detached attacks at their own coordinates, even if the caster is offscreen.
                Traces.Add(new CombatThreat(area.center, area.center, Mathf.Max(area.extents.x, area.extents.y), 1f, null));
            }
            return true;
        }

        internal static void Reset()
        {
            Array.Clear(owners, 0, owners.Length); Array.Clear(providers, 0, providers.Length);
            melee.Clear(); skills.Clear(); Traces.Clear();
        }
    }

    internal static class PlayerSkillThreats
    {
        internal static readonly List<Bounds> Areas = new List<Bounds>();

        internal static void Gather(Unit observer)
        { GatherGeometry(observer, !(observer is Mookopter)); }

        internal static void GatherAreas(Unit observer)
        { GatherGeometry(observer, false); }

        private static void GatherGeometry(Unit observer, bool projectiles)
        {
            Areas.Clear();
            SkillThreats.GatherGeometry(observer, Areas, projectiles);
        }

        internal static float Clearance(Bounds body)
        { return CombatThreats.Clearance(body, Areas, SkillThreats.Blasts); }
    }
}
