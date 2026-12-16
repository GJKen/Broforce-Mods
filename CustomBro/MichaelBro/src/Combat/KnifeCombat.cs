using System.Collections.Generic;
using Networking;
using UnityEngine;

namespace MichaelBroMod
{
    // Derived from Jotabro's contact routing; native damage owns armour and death.
    internal static class KnifeCombat
    {
        private sealed class Target
        {
            internal Unit Unit;
            internal CollisionDamageTarget Route;
            internal Vector2 Point;
            internal object Key { get { return Route != null ? Route.Key : Unit; } }
        }

        private static int Layers
        { get { return Map.groundLayer | Map.groundAndDamageableObjects | Map.fragileLayer; } }

        internal static bool IsReceiver(Collider contact)
        {
            return contact.GetComponent<DamageRelay>() != null || contact.GetComponentInParent<Unit>() != null ||
                contact.GetComponentInParent<Projectile>() != null ||
                CollisionDamageTarget.Find(contact, DamageType.Knifed) != null;
        }

        private static bool Visible(Vector2 origin, Vector2 point, Unit unit, CollisionDamageTarget route, Doodad doodad)
        {
            Vector2 delta = point - origin;
            if (delta.sqrMagnitude < 0.0001f) return true;
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(origin.x, origin.y, 0f),
                new Vector3(delta.x, delta.y, 0f), Mathf.Max(0f, delta.magnitude - 0.01f), Layers))
            {
                Collider contact = hit.collider;
                if (contact.isTrigger || !CollisionDamageTarget.Active(contact) ||
                    contact.GetComponentInParent<Unit>() != null || contact.GetComponentInParent<Projectile>() != null ||
                    (unit != null && contact.GetComponentInParent<Unit>() == unit) ||
                    (route != null && route.Owns(contact)) ||
                    (doodad != null && (contact.gameObject == doodad.gameObject || contact.transform.IsChildOf(doodad.transform)))) continue;
                if (doodad != null && IsReceiver(contact)) continue;
                // Receiver phase gates are checked by CollisionDamageTarget.
                if (contact.GetComponent<DamageRelay>() != null) continue;
                return false;
            }
            return true;
        }

        private static bool Contact(Bounds bounds, Vector2 center, float xr, float yr, out Vector2 point)
        {
            float left = Mathf.Max(bounds.min.x, center.x - xr), right = Mathf.Min(bounds.max.x, center.x + xr);
            float bottom = Mathf.Max(bounds.min.y, center.y - yr), top = Mathf.Min(bounds.max.y, center.y + yr);
            point = new Vector2(Mathf.Clamp(center.x, left, Mathf.Max(left, right)),
                Mathf.Clamp(center.y, bottom, Mathf.Max(bottom, top)));
            return left <= right && bottom <= top;
        }

        internal static Bounds ContactBounds(MichaelBro owner, bool heavy)
        {
            return new Bounds(new Vector3(owner.X + owner.Direction * (heavy ? 12f : 9f), owner.Y + 8f, 0f),
                new Vector3(heavy ? 24f : 20f, heavy ? 20f : 24f, 0f));
        }

        internal static bool Strike(MichaelBro owner, int damage, bool heavy, HashSet<object> hits)
        {
            if (!owner.IsMine) return false;
            Vector2 origin = new Vector2(owner.X, owner.Y + 8f);
            Bounds contactBounds = ContactBounds(owner, heavy);
            Vector2 center = contactBounds.center;
            float xr = contactBounds.extents.x, yr = contactBounds.extents.y;
            List<Target> targets = new List<Target>();
            HashSet<Unit> routed = new HashSet<Unit>();
            foreach (Collider contact in Physics.OverlapSphere(new Vector3(center.x, center.y, 0f),
                Mathf.Sqrt(xr * xr + yr * yr), Layers))
            {
                DamageRelay relay = contact.GetComponent<DamageRelay>();
                if (relay != null && relay.unit != null) routed.Add(relay.unit);
                CollisionDamageTarget route = CollisionDamageTarget.Find(contact, DamageType.Knifed);
                if (route == null) continue;
                route.ExcludeBodies(routed);
                Vector2 point;
                if (route.UnitTarget == owner || (route.UnitTarget != null && route.UnitTarget.health <= 0) ||
                    !route.CanDamage(owner.playerNum, DamageType.Knifed) ||
                    !Contact(contact.bounds, center, xr, yr, out point) ||
                    !Visible(origin, point, route.UnitTarget, route, null)) continue;
                targets.Add(new Target { Unit = route.UnitTarget, Route = route, Point = point });
            }
            if (Map.units != null)
                foreach (Unit unit in Map.units)
                {
                    if (unit == null || unit == owner || unit.destroyed || unit.health <= 0 || unit.invulnerable ||
                        !unit.gameObject.activeInHierarchy || routed.Contains(unit) ||
                        !GameModeController.DoesPlayerNumDamage(owner.playerNum, unit.playerNum)) continue;
                    Bounds body = new Bounds(new Vector3(unit.X, unit.Y + unit.height * 0.5f, 0f),
                        new Vector3(Mathf.Max(2f, unit.width), Mathf.Max(unit.height, unit.headHeight), 1f));
                    Vector2 point;
                    if (Contact(body, center, xr, yr, out point) && Visible(origin, point, unit, null, null))
                        targets.Add(new Target { Unit = unit, Point = point });
                }
            targets.Sort(delegate(Target a, Target b) {
                return (a.Point - origin).sqrMagnitude.CompareTo((b.Point - origin).sqrMagnitude);
            });
            // Count unique unit keys across all receivers for this individual sweep.
            int bodiesHit = 0;
            foreach (object key in hits) if (key is Unit) bodiesHit++;
            bool hit = false;
            foreach (Target target in targets)
            {
                if (CollisionDamageTarget.AlreadyHit(target.Key, hits) || (target.Unit != null && bodiesHit >= 3)) continue;
                CollisionDamageTarget.Register(target.Key, hits);
                float forceX = owner.Direction * (heavy ? 160f : 70f), forceY = heavy ? 180f : 60f;
                if (target.Route != null)
                    MapController.Damage_Networked(owner, target.Route.Contact.gameObject, damage, DamageType.Knifed,
                        target.Unit != null ? forceX : 0f, target.Unit != null ? forceY : 0f, target.Point.x, target.Point.y);
                else
                    Map.KnockAndDamageUnit(owner, target.Unit, damage, DamageType.Knifed, forceX, forceY,
                        owner.Direction, true, target.Point.x, target.Point.y, false);
                if (target.Unit != null)
                {
                    bodiesHit++;
                    if (owner.Empowered) Launch(target.Unit, owner.Direction);
                }
                hit = true;
            }
            hit |= Scenery(owner, origin, center, heavy, hits);
            return hit;
        }

        internal static void Launch(Unit target, int direction)
        {
            if (target == null || target.IsHeavy()) return;
            global::Networking.Networking.RPC<DamageType, float, float, bool>(PID.TargetAll,
                new RpcSignature<DamageType, float, float, bool>(target.Knock),
                DamageType.Knifed, direction * 320f, 180f, true, false);
        }

        private static bool Scenery(MichaelBro owner, Vector2 origin, Vector2 center, bool heavy, HashSet<object> hits)
        {
            bool hit = false;
            for (int i = Map.destroyableDoodads.Count - 1; i >= 0; i--)
            {
                Doodad target = Map.destroyableDoodads[i];
                if (target == null || target is SawBlade || hits.Contains(target) ||
                    (owner.playerNum >= 0 ? target.immuneToHeroDamage : !target.CanBeDamagedByMooks) ||
                    !target.IsPointInRange(center.x, center.y, 8f) ||
                    !Visible(origin, new Vector2(target.centerX, target.centerY), null, null, target)) continue;
                bool accepted = false;
                target.DamageOptional(new DamageObject(heavy ? 5 : 3, DamageType.Knifed, 0f, 0f,
                    center.x, center.y, owner), ref accepted);
                if (accepted) { hits.Add(target); hit = true; }
            }
            RaycastHit wall;
            if (Physics.Raycast(new Vector3(origin.x, owner.Y + 6f, 0f), Vector3.right * owner.Direction,
                out wall, heavy ? 23f : 19f, Map.groundLayer | Map.fragileLayer) &&
                !wall.collider.isTrigger && !IsReceiver(wall.collider) && !hits.Contains(wall.collider.gameObject) &&
                (wall.collider.GetComponentInParent<Doodad>() == null || !hits.Contains(wall.collider.GetComponentInParent<Doodad>())))
            {
                hits.Add(wall.collider.gameObject);
                MapController.Damage_Networked(owner, wall.collider.gameObject, heavy ? 4 : 2,
                    DamageType.Knifed, 0f, 0f, wall.point.x, wall.point.y);
                EffectsController.CreateProjectilePuff(wall.point.x, wall.point.y);
                hit = true;
            }
            return hit;
        }
    }
}
