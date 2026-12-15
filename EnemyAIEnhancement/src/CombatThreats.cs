using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace EnemyAIEnhancement
{
    internal struct CombatThreat
    {
        internal Vector3 Start, End;
        internal float Radius, Weight;
        internal Projectile Projectile;
        internal CombatThreat(Vector3 start, Vector3 end, float radius, float weight, Projectile projectile)
        { Start = start; End = end; Radius = radius; Weight = weight; Projectile = projectile; }
    }

    // One collection per planning pass. Each consumer keeps its own geometry.
    internal sealed class CombatThreats
    {
        internal readonly List<CombatThreat> Traces = new List<CombatThreat>();
        private readonly List<Bounds> areas = new List<Bounds>();
        private readonly List<Bounds> meleeAreas = new List<Bounds>();
        private readonly List<Vector3> blasts = new List<Vector3>();
        private static readonly FieldInfo melee = AccessTools.Field(typeof(TestVanDammeAnim), "doingMelee");
        private static readonly FieldInfo dash = AccessTools.Field(typeof(TestVanDammeAnim), "dashingMelee");
        private static readonly FieldInfo guidedHits = AccessTools.Field(typeof(BulletGuidedRobrocop), "hitObjects");

        internal static bool MeleeAttack(TestVanDammeAnim hero, bool heldKnife)
        {
            BroBase bro = hero as BroBase;
            return (bool)melee.GetValue(hero) || (bool)dash.GetValue(hero) ||
                heldKnife && bro != null && bro.fire && bro.meleeType == BroBase.MeleeType.ThrowingKnife;
        }

        internal static bool AlreadyHit(BulletGuidedRobrocop guided, Unit observer)
        { return ((List<BroforceObject>)guidedHits.GetValue(guided)).Contains(observer); }

        internal static IEnumerable<Projectile> Projectiles()
        {
            if (Map.projectiles != null) foreach (Projectile projectile in Map.projectiles) yield return projectile;
            // RemoteRocket.CheckSpawnPoint skips Map.projectiles registration.
            for (int player = 0; player < 4; player++)
            {
                if (HeroController.players[player] == null || HeroController.players[player].character == null) continue;
                Projectile remote = HeroController.players[player].character.remoteProjectile;
                if (remote != null && (Map.projectiles == null || !Map.projectiles.Contains(remote))) yield return remote;
            }
        }

        internal static bool Live(Projectile projectile)
        { return projectile != null && projectile.enabled && projectile.gameObject.activeInHierarchy && projectile.life > 0f && projectile.damage > 0; }

        internal static float Radius(Projectile projectile)
        {
            if (projectile is BulletGuidedRobrocop) return Mathf.Max(8f, projectile.projectileSize);
            Rocket rocket = projectile as Rocket;
            return Mathf.Max(4f, rocket == null ? projectile.projectileSize : Mathf.Max(projectile.projectileSize, rocket.range * 1.5f));
        }

        internal static Vector3 Predict(Unit observer, Projectile projectile, float horizon)
        {
            Vector3 start = new Vector3(projectile.X, projectile.Y, 0f);
            float time = Mathf.Min(horizon, projectile.life);
            Vector3 velocity = new Vector3(projectile.xI, projectile.yI, 0f);
            DrunkRocket drunk = projectile as DrunkRocket;
            Vector3 end = start + velocity * time;
            if (drunk != null) end += velocity.normalized * drunk.acceleration * time * time * 0.5f;
            Arrow arrow = projectile as Arrow;
            if (arrow != null)
            {
                float age = (float)AccessTools.Field(typeof(Arrow), "startingLife").GetValue(arrow) - arrow.life;
                float falling = Mathf.Clamp(age + time - 0.25f, 0f, time);
                end.y -= 250f * falling * falling;
            }
            Flare flare = projectile as Flare;
            if (flare != null) end.y -= ((bool)AccessTools.Field(typeof(Flare), "hasBounced").GetValue(flare) ? 250f : 150f) * time * time;
            BulletGuidedRobrocop guided = projectile as BulletGuidedRobrocop;
            if (guided != null && guided.targetUnits != null && guided.targetUnits.Contains(observer))
                end = Vector3.MoveTowards(start, new Vector3(observer.X, observer.Y, 0f),
                    Mathf.Max(guided.projSpeed, new Vector2(projectile.xI, projectile.yI).magnitude) * time);
            RaycastHit wall;
            // Guided bullets can follow PathAgent around terrain or penetrate it.
            // A straight occlusion ray must not erase a confirmed lock.
            if (guided == null && Physics.Linecast(start, end, out wall, Map.groundLayer | Map.fragileLayer)) end = wall.point;
            end.z = 0f;
            return end;
        }

        internal void Clear() { Traces.Clear(); areas.Clear(); meleeAreas.Clear(); blasts.Clear(); }

        internal void Gather(Unit observer, Bounds bounds, Predicate<Projectile> additionalThreat)
        {
            Clear();
            PlayerSkillThreats.GatherAreas(observer);
            areas.AddRange(PlayerSkillThreats.Areas);
            meleeAreas.AddRange(SkillThreats.MeleeAreas);
            Traces.AddRange(AttackProviders.Traces);
            blasts.AddRange(SkillThreats.Blasts);
            Vector3 center = bounds.center; center.z = 0f;
            foreach (Projectile projectile in Projectiles())
            {
                if (!Live(projectile) || !SkillThreats.Hostile(observer, projectile.playerNum) &&
                    (additionalThreat == null || !additionalThreat(projectile))) continue;
                // Native guided rounds cannot damage a unit already in hitObjects.
                BulletGuidedRobrocop guided = projectile as BulletGuidedRobrocop;
                if (guided != null && AlreadyHit(guided, observer)) continue;
                Vector3 start = new Vector3(projectile.X, projectile.Y, 0f);
                if (Vector3.SqrMagnitude(start - center) > 450f * 450f) continue;
                Traces.Add(new CombatThreat(start, Predict(observer, projectile, 0.45f), Radius(projectile),
                    projectile is BulletGuidedRobrocop ? 2.5f : 1f, projectile));
            }
            for (int player = 0; player < 4; player++)
            {
                if (!Targets.Available(observer.playerNum, player)) continue;
                TestVanDammeAnim hero = HeroController.players[player].character;
                Vector3 origin = new Vector3(hero.X, hero.Y + hero.height * 0.5f, 0f);
                if (Vector3.Distance(origin, center) > 360f || !BossController.Sight(observer,
                    new Vector3(observer.X, observer.Y, 0f), new Vector3(hero.X, hero.Y, 0f))) continue;
                int facing = hero.transform.localScale.x >= 0f ? 1 : -1;
                // Only native projectile primaries provide a horizontal fire cue.
                // Skills and custom weapons are collected from their actual geometry.
                bool ranged = hero.GetType().Assembly == typeof(Map).Assembly && hero.projectile != null &&
                    hero.heroType != HeroType.BronanTheBrobarian && hero.heroType != HeroType.TheBrode &&
                    hero.heroType != HeroType.Blade && hero.heroType != HeroType.BroLee &&
                    hero.heroType != HeroType.BroveHeart && hero.heroType != HeroType.TheBrolander &&
                    hero.heroType != HeroType.CaseyBroback;
                if (hero.fire && ranged)
                    Traces.Add(new CombatThreat(origin, origin + Vector3.right * facing * 360f, 10f, 0.25f, null));
                if (MeleeAttack(hero, !AttackProviders.Bound(player)))
                {
                    Vector3 reach = new Vector3(Mathf.Clamp((hero.xI + hero.xIAttackExtra) * 0.3f, -96f, 96f), Mathf.Clamp(hero.yI * 0.3f, -48f, 48f), 0f);
                    Traces.Add(new CombatThreat(origin, origin + reach + Vector3.right * facing * 24f, 36f, 1f, null));
                }
            }
        }

        internal bool InMelee(Bounds body, Vector3 shift)
        {
            body.center += shift;
            foreach (Bounds area in meleeAreas)
                if (body.Intersects(area)) return true;
            return false;
        }

        internal bool Urgent(Unit observer, Bounds body)
        {
            if (Clearance(body, areas, blasts) < 32f) return true;
            foreach (CombatThreat threat in Traces)
            {
                Vector3 end = threat.End;
                BulletGuidedRobrocop guided = threat.Projectile as BulletGuidedRobrocop;
                if (guided != null && guided.targetUnits != null && guided.targetUnits.Contains(observer) &&
                    Vector3.SqrMagnitude(threat.Start - new Vector3(body.center.x, body.center.y, 0f)) < 320f * 320f) return true;
                Vector3 delta = end - threat.Start;
                if (delta.sqrMagnitude < 0.01f) continue;
                Bounds danger = body; danger.Expand((threat.Radius + 12f) * 2f);
                float hit;
                if (danger.IntersectRay(new Ray(threat.Start, delta.normalized), out hit) && hit <= delta.magnitude) return true;
            }
            return false;
        }

        internal float Risk(Bounds body, Vector3 shift)
        {
            body.center += shift; body.center = new Vector3(body.center.x, body.center.y, 0f);
            float risk = Mathf.Max(0f, (32f - Clearance(body, areas, blasts)) / 32f);
            foreach (CombatThreat threat in Traces)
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

        internal static float Clearance(Bounds body, IList<Bounds> regions, IList<Vector3> blastCenters)
        {
            float result = BlastClearance(body, blastCenters);
            foreach (Bounds area in regions)
            {
                float dx = Mathf.Abs(body.center.x - area.center.x) - body.extents.x - area.extents.x;
                float dy = Mathf.Abs(body.center.y - area.center.y) - body.extents.y - area.extents.y;
                float distance = new Vector2(Mathf.Max(0f, dx), Mathf.Max(0f, dy)).magnitude + Mathf.Min(0f, Mathf.Max(dx, dy));
                result = Mathf.Min(result, distance);
            }
            return result;
        }

        internal static float BlastClearance(Bounds body, IList<Vector3> blastCenters)
        {
            float result = float.PositiveInfinity;
            foreach (Vector3 center in blastCenters)
            {
                float dx = Mathf.Abs(body.center.x - center.x) - body.extents.x;
                float dy = Mathf.Abs(body.center.y - center.y) - body.extents.y;
                float distance = new Vector2(Mathf.Max(0f, dx), Mathf.Max(0f, dy)).magnitude + Mathf.Min(0f, Mathf.Max(dx, dy)) - 133f;
                result = Mathf.Min(result, distance);
            }
            return result;
        }
    }
}
