using System.Collections.Generic;
using UnityEngine;

namespace PantybroMod
{
    // Sweep a piercing round in short steps. One hit per unit or terrain collider per shot.
    internal sealed class LightBolt
    {
        internal readonly Transform visual;
        private readonly Pantybro owner;
        private readonly List<Unit> hitUnits = new List<Unit>();
        private readonly HashSet<Collider> hitGround = new HashSet<Collider>();
        private readonly bool cross;
        private readonly Vector2 direction;
        private Vector2 position;
        private float distance;

        internal LightBolt(Pantybro owner, Transform visual, Vector2 aim, bool cross)
        {
            this.owner = owner;
            this.visual = visual;
            this.cross = cross;
            position = visual.position;
            direction = aim;
            distance = cross ? 290f : 185f;
            visual.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
        }

        internal bool Advance(float dt)
        {
            float travel = Mathf.Min(distance, (cross ? 320f : 530f) * dt);
            distance -= travel;
            int power = cross ? 22 : 7;
            float radius = cross ? 10f : 3f;
            if (owner.IsMine)
            {
                int mask = Map.groundAndDamageableObjects | Map.groundLayer | Map.fragileLayer;
                foreach (RaycastHit hit in Physics.SphereCastAll(position, radius, direction, travel, mask))
                {
                    Collider contact = hit.collider;
                    if (contact.isTrigger || contact.GetComponentInParent<Unit>() != null ||
                        !hitGround.Add(contact)) continue;
                    MapController.Damage_Networked(owner, contact.gameObject, power, DamageType.Bullet,
                        direction.x * 250f, direction.y * 250f, hit.point.x, hit.point.y);
                }
            }
            while (travel > 0f)
            {
                float step = Mathf.Min(5f, travel);
                travel -= step;
                position += direction * step;
                if (owner.IsMine)
                    Map.HitUnits(owner, owner.playerNum, power, 0, DamageType.Bullet, radius, radius,
                        position.x, position.y, direction.x * 480f, 170f + direction.y * 250f,
                        true, true, true, hitUnits, true, false);
            }
            visual.position = new Vector3(position.x, position.y, visual.position.z);
            return distance > 0f;
        }
    }
}
