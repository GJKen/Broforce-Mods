using System.Collections.Generic;
using UnityEngine;

namespace JotabroMod
{
    internal sealed class StarPlatinum
    {
        private readonly Jotabro owner;
        private readonly StandAttackState state = new StandAttackState();
        private readonly StandVisibilityState presence = new StandVisibilityState();
        private readonly StarPlatinumVisual visual;
        private readonly StandPortrait portrait;
        private readonly HashSet<object> hitObjects = new HashSet<object>();
        private PunchTarget target;
        private float searchRemaining;
        private float sendRemaining;
        private bool publishedAttack;
        private StandPhase publishedPhase;
        private bool remoteAttack;
        private Vector2 remoteOffset;
        private int remoteFacing = 1;
        private int fistFacing;
        private bool dying;
        private bool waitForFireRelease;
        internal bool SuppressNativeAttack { get; private set; }

        internal StarPlatinum(Jotabro character, Renderer arms)
        {
            owner = character;
            visual = new StarPlatinumVisual(owner, arms);
            portrait = owner.Portrait;
            portrait.Refresh(false, false);
        }

        private Vector2 Origin { get { return new Vector2(owner.X, owner.Y + 8f); } }
        private PunchTarget FindTarget()
        {
            return PunchCombat.StandTarget(owner, Origin, StandAttackState.Range, TimeStopController.Active);
        }

        internal void Step(float seconds, bool held, bool allowed, bool knifeHeld, bool toggleAllowed)
        {
            if (owner.health <= 0 || owner.actionState == ActionState.Dead) { Die(); return; }
            if (dying) return;
            bool local = owner.IsMine;
            bool summon = false;
            if (local)
            {
                if (!held) waitForFireRelease = false;
                bool toggled = presence.UpdateKnifeHold(seconds, knifeHeld, toggleAllowed);
                if (toggled) waitForFireRelease = held;
                summon = state.UpdateHold(seconds, held, allowed && !waitForFireRelease && !toggled);
                presence.Advance(seconds, summon, held && allowed);
            }
            else presence.AdvanceTransition(seconds);
            bool barrageRequested = presence.Ready && (local ? summon : remoteAttack && allowed && held);
            SuppressNativeAttack = local ? summon :
                allowed && held && (remoteAttack || presence.Phase == StandPhase.Appearing);
            bool audible = owner.SetStandBarrage(barrageRequested, SuppressNativeAttack);
            bool hitDue = state.Animate(seconds, barrageRequested && audible);
            Vector2 destination = new Vector2(-owner.Direction * 10f, 4f);
            int facing = owner.Direction;
            if (!local && state.Attacking)
            {
                destination = remoteOffset;
                facing = remoteFacing;
            }
            else if (state.Attacking)
            {
                searchRemaining -= seconds;
                // Reconsider a dead target every frame so a newly arrived live
                // enemy takes priority immediately, including after a kill.
                if (searchRemaining <= 0f || (target != null &&
                    (!target.Living || !PunchCombat.CanChase(target, TimeStopController.Active) ||
                    !PunchCombat.Aim(owner, target, Origin, StandAttackState.Range))))
                {
                    target = FindTarget();
                    searchRemaining = 0.1f;
                }
                if (target != null)
                {
                    Vector2 delta = target.Point - Origin;
                    facing = delta.x < 0f ? -1 : 1;
                    destination = delta - FistOffset(facing);
                }
                else
                {
                    destination = new Vector2(facing * 16f, 0f);
                    RaycastHit wall;
                    if (Physics.Raycast(new Vector3(Origin.x, Origin.y, 0f), Vector3.right * facing,
                        out wall, StandAttackState.Range, Map.groundLayer))
                        destination = new Vector2(wall.point.x, wall.point.y) - Origin - FistOffset(facing);
                }
            }
            else if (local) target = null;
            visual.Step(seconds, state.Attacking, destination, facing, state.AnimationFrame, presence.AnimationCell, presence.Visible);
            fistFacing = facing;
            portrait.Refresh(presence.Visible, state.Attacking);
            if (!local) return;
            if (hitDue) Hit(facing);
            sendRemaining -= seconds;
            if (barrageRequested != publishedAttack || presence.Phase != publishedPhase ||
                (presence.Visible && sendRemaining <= 0f))
            {
                publishedAttack = barrageRequested;
                publishedPhase = presence.Phase;
                sendRemaining = 0.1f;
                // Peers keep their audio loop alive through the same quiet tail.
                owner.PublishStandPose(barrageRequested, (int)presence.Phase, presence.TransitionTime,
                    Vector2.ClampMagnitude(destination, StandAttackState.PoseLimit), facing);
            }
        }

        private static Vector2 FistOffset(int facing)
        {
            return new Vector2(facing * StandAttackState.FistReach, StandAttackState.FistHeight);
        }

        private Vector2 FistPoint(int facing) { return Origin + visual.Offset + FistOffset(facing); }

        internal void CollectFist(List<Bounds> melee)
        {
            if (dying || !state.Attacking) return;
            Vector2 fist = FistPoint(fistFacing), reach = fist - Origin;
            if (!StandAttackState.InRange(reach.x, reach.y)) return;
            float size = StandAttackState.HitRadius * 2f;
            melee.Add(new Bounds(new Vector3(fist.x, fist.y, 0f), new Vector3(size, size, 0f)));
        }

        private void Hit(int facing)
        {
            Vector2 fist = FistPoint(facing);
            // The pose can travel beyond Range to put its fist on a lower
            // target. Only the fist, inside the owner's reach, deals damage.
            Vector2 reach = fist - Origin;
            if (!StandAttackState.InRange(reach.x, reach.y)) return;
            hitObjects.Clear();
            bool hit = PunchCombat.Hit(owner, Origin, fist, StandAttackState.HitRadius, StandAttackState.HitRadius,
                StandAttackState.Range, StandAttackState.HitDamage, DamageType.Melee,
                facing * 520f, 460f, false, hitObjects, true, true, true, true);
            float hitX = fist.x;
            float hitY = fist.y;
            RaycastHit groundHit = default(RaycastHit);
            bool groundContact = false;
            if (reach.sqrMagnitude > 0f)
                foreach (RaycastHit contact in Physics.RaycastAll(new Vector3(Origin.x, Origin.y, 0f),
                    new Vector3(reach.x, reach.y, 0f), Mathf.Min(StandAttackState.Range, reach.magnitude + 6f),
                    PunchCombat.ContactLayers))
                {
                    if (contact.collider.isTrigger || PunchCombat.IsReceiver(contact.collider) ||
                        contact.collider.GetComponentInParent<Doodad>() != null) continue;
                    if (!groundContact || contact.distance < groundHit.distance) { groundHit = contact; groundContact = true; }
                }
            // Scenery keeps its terrain checks; a wall must not suppress the
            // hit feedback for enemies already struck by the stand's fist.
            bool sceneryBlocked = groundContact && groundHit.distance + 6f < reach.magnitude;
            if (!sceneryBlocked && PunchCombat.DamageDoodads(owner, Origin, fist, 6f, StandAttackState.HitDamage,
                DamageType.Melee, facing * 80f, 20f, hitObjects))
                hit = true;
            // Keep the native ground/fragile-object route so doors and barriers
            // receive the same DamageObject as a normal punch.
            if (!sceneryBlocked && groundContact && groundHit.collider.GetComponentInParent<Unit>() == null &&
                groundHit.collider.GetComponentInParent<Doodad>() == null &&
                (new Vector2(groundHit.point.x, groundHit.point.y) - fist).sqrMagnitude <= 100f)
            {
                MapController.Damage_Networked(owner, groundHit.collider.gameObject, StandAttackState.HitDamage, DamageType.Bullet,
                    facing * 100f, 0f, groundHit.point.x, groundHit.point.y);
                hit = true;
                hitX = groundHit.point.x;
                hitY = groundHit.point.y;
            }
            if (!sceneryBlocked) Map.HurtWildLife(fist.x, fist.y, 6f);
            if (hit) EffectsController.CreateWhiteFlashPopSmall(hitX, hitY);
        }

        internal void ReceivePose(bool attacking, int phase, float elapsed, Vector2 offset, int facing)
        {
            if (dying || owner.GetPilottedUnit() != null) return;
            presence.Receive((StandPhase)phase, elapsed);
            remoteAttack = attacking;
            remoteOffset = Vector2.ClampMagnitude(offset, StandAttackState.PoseLimit);
            remoteFacing = facing < 0 ? -1 : 1;
        }

        internal void DismissForVehicle()
        {
            // Reuse the detached death fade: the pilot's Update stops in the
            // vehicle, while the existing visual finishes its dismissal.
            Die();
            if (owner.IsMine)
                owner.PublishStandPose(false, (int)presence.Phase, presence.TransitionTime, visual.Offset, owner.Direction);
        }

        internal void Destroy()
        {
            if (owner.health <= 0 || owner.actionState == ActionState.Dead) Die();
            portrait.Release();
            visual.Destroy();
        }

        internal void Die()
        {
            if (dying) return;
            dying = true;
            state.Advance(0f, false, false);
            SuppressNativeAttack = remoteAttack = false;
            owner.SetStandBarrage(false, false);
            portrait.Refresh(false, false);
            visual.Die(presence);
        }
    }
}
