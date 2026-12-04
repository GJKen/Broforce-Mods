using System.Collections.Generic;
using Rogueforce;
using UnityEngine;

namespace JotabroMod
{
    internal sealed class PunchTarget
    {
        internal Unit Unit;
        internal Projectile Projectile;
        internal CollisionDamageTarget Route;
        internal Vector2 Point;
        internal object Key { get { return Route != null ? Route.Key : Projectile != null ? (object)Projectile : Unit; } }
        internal bool Living { get { return Unit == null || Unit.health > 0; } }
    }

    internal static class PunchCombat
    {
        internal static int ContactLayers { get { return Map.groundLayer | Map.groundAndDamageableObjects | Map.fragileLayer; } }

        internal static Vector2 Closest(Bounds bounds, Vector2 point)
        { return new Vector2(Mathf.Clamp(point.x, bounds.min.x, bounds.max.x), Mathf.Clamp(point.y, bounds.min.y, bounds.max.y)); }

        private static Bounds Body(Unit unit, bool native)
        {
            if (native) return new Bounds(new Vector3(unit.X, unit.Y + unit.height * .5f + 3f, 0f),
                new Vector3(unit.width * 2f, unit.height * 2f, 1f));
            float height = Mathf.Max(unit.height, unit.headHeight);
            return new Bounds(new Vector3(unit.X, unit.Y + height * .5f, 0f),
                new Vector3(Mathf.Max(2f, unit.width), height, 1f));
        }

        private static Bounds Body(Projectile projectile)
        {
            float diameter = Mathf.Max(1f, projectile.projectileSize) * 2f;
            return new Bounds(new Vector3(projectile.X, projectile.Y, 0f), new Vector3(diameter, diameter, 1f));
        }

        private static bool CanDamageProjectile(Jotabro owner, Projectile projectile)
        {
            return projectile != null && !projectile.destroyed && projectile.health > 0 && projectile.isDamageable &&
                projectile.gameObject.activeInHierarchy && GameModeController.DoesPlayerNumDamage(owner.playerNum, projectile.playerNum);
        }

        internal static bool Aim(Jotabro owner, PunchTarget target, Vector2 origin, float range)
        {
            if (target.Projectile != null)
            {
                if (!CanDamageProjectile(owner, target.Projectile)) return false;
                target.Point = Closest(Body(target.Projectile), origin);
            }
            else if (target.Route != null)
            {
                if (!target.Route.CanDamage(owner.playerNum, DamageType.Melee)) return false;
                target.Point = Closest(target.Route.Contact.bounds, origin);
            }
            else
            {
                if (target.Unit == null || target.Unit.destroyed || !target.Unit.gameObject.activeInHierarchy || target.Unit.invulnerable) return false;
                if (!GameModeController.DoesPlayerNumDamage(owner.playerNum, target.Unit.playerNum)) return false;
                target.Point = Closest(Body(target.Unit, false), origin);
            }
            // Stand pursuit ignores scenery, but still requires a valid target in range.
            return (target.Point - origin).sqrMagnitude <= range * range;
        }

        internal static bool Visible(Vector2 origin, Vector2 point, Unit unit, CollisionDamageTarget receiver, Doodad scenery)
        {
            Vector2 delta = point - origin;
            if (scenery == null && delta.sqrMagnitude < .0001f) return true;
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(origin.x, origin.y, 0f),
                new Vector3(delta.x, delta.y, 0f), Mathf.Max(0f, delta.magnitude - .01f), ContactLayers))
            {
                Collider contact = hit.collider;
                // Scenery ignores other damage receivers; unit targeting still
                // treats independent boss contacts as occluders.
                if (scenery != null)
                {
                    if (contact.transform.IsChildOf(scenery.transform) || contact.gameObject == scenery.gameObject ||
                        contact.isTrigger || IsReceiver(contact)) continue;
                }
                else if (!CollisionDamageTarget.Active(contact) || contact.isTrigger ||
                    (unit != null && contact.GetComponentInParent<Unit>() == unit) ||
                    (receiver != null && receiver.Owns(contact)) ||
                    contact.GetComponentInParent<Unit>() != null || contact.GetComponentInParent<Projectile>() != null ||
                    contact.GetComponent<DamageRelay>() != null) continue;
                return false;
            }
            return true;
        }

        private static bool ContactPoint(Bounds bounds, Vector2 center, float xr, float yr,
            Vector2 origin, float range, out Vector2 point)
        {
            float left = Mathf.Max(bounds.min.x, center.x - xr), right = Mathf.Min(bounds.max.x, center.x + xr);
            float bottom = Mathf.Max(bounds.min.y, center.y - yr), top = Mathf.Min(bounds.max.y, center.y + yr);
            point = new Vector2(Mathf.Clamp(origin.x, left, Mathf.Max(left, right)),
                Mathf.Clamp(origin.y, bottom, Mathf.Max(bottom, top)));
            return left <= right && bottom <= top && (point - origin).sqrMagnitude <= range * range;
        }

        internal static List<PunchTarget> Targets(Jotabro owner, Vector2 origin, Vector2 center,
            float xr, float yr, float range, DamageType type, bool nativeBodies, bool includeProjectiles, bool ignoreWalls)
        {
            List<PunchTarget> result = new List<PunchTarget>();
            HashSet<Unit> routed = new HashSet<Unit>();
            foreach (Collider contact in Physics.OverlapSphere(new Vector3(center.x, center.y, 0f),
                Mathf.Sqrt(xr * xr + yr * yr), ContactLayers))
            {
                DamageRelay relay = contact.GetComponent<DamageRelay>();
                if (relay != null && relay.unit != null) routed.Add(relay.unit);
                CollisionDamageTarget route = CollisionDamageTarget.Find(contact, type);
                if (route == null) continue;
                Unit unit = route.UnitTarget;
                // A closed relay must not be bypassed by the native body pass.
                route.ExcludeBodies(routed);
                Vector2 point;
                if (unit == owner || !route.CanDamage(owner.playerNum, type) ||
                    !ContactPoint(contact.bounds, center, xr, yr, origin, range, out point) ||
                    (!ignoreWalls && !Visible(origin, point, unit, route, null))) continue;
                result.Add(new PunchTarget { Unit = unit, Route = route, Point = point });
            }
            if (Map.units != null)
                foreach (Unit unit in Map.units)
                {
                    Vector2 point;
                    if (unit == null || unit == owner || unit.destroyed || routed.Contains(unit) || unit.invulnerable ||
                        !unit.gameObject.activeInHierarchy || !GameModeController.DoesPlayerNumDamage(owner.playerNum, unit.playerNum) ||
                        !ContactPoint(Body(unit, nativeBodies), center, xr, yr, origin, range, out point) ||
                        (!ignoreWalls && !Visible(origin, point, unit, null, null))) continue;
                    result.Add(new PunchTarget { Unit = unit, Point = point });
                }
            if (includeProjectiles && Map.damageableProjectiles != null)
                foreach (Projectile projectile in Map.damageableProjectiles)
                {
                    Vector2 point;
                    if (!CanDamageProjectile(owner, projectile) ||
                        !ContactPoint(Body(projectile), center, xr, yr, origin, range, out point) ||
                        (!ignoreWalls && !Visible(origin, point, null, null, null))) continue;
                    result.Add(new PunchTarget { Projectile = projectile, Point = point });
                }
            return result;
        }

        internal static bool CanChase(PunchTarget target, bool timeStopped)
        {
            return timeStopped || (target.Projectile == null &&
                (target.Route == null || !(target.Route.Key is SawBlade)));
        }

        internal static PunchTarget StandTarget(Jotabro owner, Vector2 origin, float range, bool timeStopped)
        {
            List<PunchTarget> targets = Targets(owner, origin, origin, range, range, range, DamageType.Melee, false, true, true);
            targets.RemoveAll(delegate(PunchTarget candidate) { return !CanChase(candidate, timeStopped); });
            return Nearest(targets, origin);
        }

        internal static PunchTarget Nearest(List<PunchTarget> targets, Vector2 origin)
        {
            PunchTarget best = null;
            float distance = float.MaxValue;
            foreach (PunchTarget target in targets)
            {
                float next = (target.Point - origin).sqrMagnitude;
                if (best == null || (target.Living && !best.Living) ||
                    (target.Living == best.Living && next < distance)) { best = target; distance = next; }
            }
            return best;
        }

        internal static bool Hit(Jotabro owner, Vector2 origin, Vector2 center, float xr, float yr,
            float range, int damage, DamageType type, float forceX, float forceY, bool single,
            HashSet<object> hits, bool canHeadshot, bool canGib, bool includeProjectiles, bool ignoreWalls)
        {
            if (!owner.IsMine) return false;
            List<PunchTarget> targets = Targets(owner, origin, center, xr, yr, range, type, range == float.MaxValue, includeProjectiles, ignoreWalls);
            if (single)
            {
                PunchTarget closest = Nearest(targets, center);
                return closest != null && Submit(owner, closest, damage, type, forceX, forceY, hits, center, canHeadshot, canGib);
            }
            // Native fists stop after one living Unit. Independent boss health
            // pools can be touched, but connected pieces share this strike.
            bool hit = false, hitLivingUnit = false;
            foreach (PunchTarget target in targets)
            {
                if (target.Unit != null && target.Living && hitLivingUnit) continue;
                bool living = target.Living;
                if (!Submit(owner, target, damage, type, forceX, forceY, hits, center, canHeadshot, canGib)) continue;
                if (target.Unit != null && living) hitLivingUnit = true;
                hit = true;
            }
            return hit;
        }

        private static bool Submit(Jotabro owner, PunchTarget target, int damage, DamageType type,
            float forceX, float forceY, HashSet<object> hits, Vector2 center, bool canHeadshot, bool canGib)
        {
            // Gib marks the Unit immediately; time stop delays CheckDestroyed
            // removing its active object and its entry in Map.units.
            if (target.Unit != null && target.Unit.destroyed) return false;
            if (target.Projectile != null && !CanDamageProjectile(owner, target.Projectile)) return false;
            if (CollisionDamageTarget.AlreadyHit(target.Key, hits)) return false;
            if (target.Route != null && !target.Route.CanDamage(owner.playerNum, type)) return false;
            CollisionDamageTarget.Register(target.Key, hits);
            // HitClosestUnit's native knife path uses its literal four points;
            // the fist HitUnits path applies Rogueforce's damage modifier.
            // Corpse damage lets the native Unit damage path reach its gib
            // threshold. Native fists and knives retain their zero-damage knock.
            int modified = !target.Living && !canGib ? 0 : type == DamageType.Knifed ? damage :
                ValueOrchestrator.GetModifiedDamage(damage, owner.playerNum);
            if (target.Projectile != null)
            {
                owner.HitStandProjectile(target.Projectile, modified, forceX, forceY);
            }
            else if (target.Route != null)
                MapController.Damage_Networked(owner, target.Route.Contact.gameObject, modified, type,
                    target.Unit != null ? forceX : 0f, target.Unit != null ? forceY : 0f, target.Point.x, target.Point.y);
            else if (canHeadshot && target.Living && target.Unit.CanHeadShot() &&
                target.Unit.Y + target.Unit.height * .5f + 3f - center.y < -target.Unit.height)
                Map.HeadShotUnit(owner, target.Unit, modified, type, forceX, forceY,
                    (int)Mathf.Sign(forceX), true, center.x, center.y);
            else
                Map.KnockAndDamageUnit(owner, target.Unit, modified, type, forceX, forceY,
                    (int)Mathf.Sign(forceX), true, target.Point.x, target.Point.y, false);
            return true;
        }

        internal static bool IsReceiver(Collider contact)
        {
            return contact.GetComponent<DamageRelay>() != null || contact.GetComponentInParent<Unit>() != null ||
                contact.GetComponentInParent<Projectile>() != null ||
                CollisionDamageTarget.Find(contact, DamageType.Melee) != null;
        }

        internal static bool DamageDoodads(Jotabro owner, Vector2 origin, Vector2 center,
            float range, int damage, DamageType type, float forceX, float forceY, HashSet<object> hits)
        {
            if (!owner.IsMine) return false;
            bool hit = false;
            for (int i = Map.destroyableDoodads.Count - 1; i >= 0; i--)
            {
                Doodad target = Map.destroyableDoodads[i];
                if (target == null || target is SawBlade || hits.Contains(target) ||
                    (owner.playerNum >= 0 ? target.immuneToHeroDamage : !target.CanBeDamagedByMooks) ||
                    !target.IsPointInRange(center.x, center.y, range)) continue;
                if (!Visible(origin, new Vector2(target.centerX, target.centerY), null, null, target)) continue;
                bool accepted = false;
                target.DamageOptional(new DamageObject(damage, type, forceX, forceY, center.x, center.y, owner), ref accepted);
                if (accepted) { hits.Add(target); hit = true; }
            }
            return hit;
        }
    }
}
