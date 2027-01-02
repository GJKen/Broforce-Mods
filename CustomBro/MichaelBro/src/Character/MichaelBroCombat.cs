using System.Collections.Generic;
using UnityEngine;

namespace MichaelBroMod
{
    public sealed partial class MichaelBro
    {
        private readonly KnifeSwing swing = new KnifeSwing();
        private readonly HashSet<object> slashHits = new HashSet<object>();
        private bool slashSoundPlayed;
        private float fireHeldTime;
        private int hangingKnifeBody = -1;

        private bool HasRopeGrip()
        { return attachedToZipline != null || actionState == ActionState.Hanging; }

        private bool CanSlash()
        {
            return health > 0 && !usingSpecial && !doingMelee && !IsIncapacitated() &&
                !throwingHeldObject;
        }

        public void CollectAttackThreats(float horizon, List<Bounds> melee, List<Bounds> skills)
        {
            if (!CanSlash()) return;
            bool pending = swing.Active && (swing.Elapsed < 0.2f || swing.ContactWithin(horizon * slaughter.AttackMultiplier));
            if (!pending && !(fire && fireDelay <= horizon)) return;
            Bounds area = KnifeCombat.ContactBounds(this, false);
            float offset = area.center.x - X;
            Vector3 end = area.center + new Vector3(xI + xIAttackExtra, yI, 0f) * horizon;
            RaycastHit hit;
            if (Physics.Linecast(area.center, end, out hit, Map.groundLayer | Map.fragileLayer)) end = hit.point;
            end.z = 0f;
            area.Encapsulate(new Bounds(end, area.size));
            // During a held sequence the next slash can face either way. A step
            // just behind the player is still inside the next strike's reach.
            if (fire)
            {
                Bounds opposite = area;
                opposite.center -= Vector3.right * (2f * offset);
                area.Encapsulate(opposite);
            }
            // Leave half a tile of clearance for a continuing sequence.
            area.Expand(fire ? 16f : 8f);
            melee.Add(area);
        }

        protected override void RunFiring()
        {
            // Bypass Blade's deflection and Neo's alternating punch selection.
            fireHeldTime = fire && CanSlash() ? fireHeldTime + t : 0f;
            fireDelay -= t;
            if (!fire || !CanSlash() || fireDelay > 0f || swing.Active) return;
            StopRolling();
            UseFire();
            FireFlashAvatar();
            SetGestureAnimation(GestureElement.Gestures.None);
        }

        protected override void UseFire()
        {
            if (!CanSlash() || swing.Active) return;
            FireWeapon(X, Y, 0f, 0f);
        }

        protected override void FireWeapon(float x, float y, float xSpeed, float ySpeed)
        {
            if (!swing.Begin(fireHeldTime >= 0.2f)) return;
            slashHits.Clear();
            slashSoundPlayed = false;
            gunFrame = 1;
            SyncArms();
            Map.DisturbWildLife(X, Y, 60f, playerNum);
            TriggerBroFireEvent();
        }

        protected override void RunGun()
        {
            slaughter.Advance(t);
            if (!CanSlash()) swing.Cancel();
            bool contact = swing.Advance(t * slaughter.AttackMultiplier);
            gunFrame = swing.Active ? swing.Frame + 1 : 0;
            // Update the sprite cell before resolving contact on this same animation tick.
            if (!doingMelee && !usingSpecial && health > 0) SyncArms();
            // Re-read the final displayed body cell. Traversal and action changes can replace it during SyncArms.
            int body = (Mathf.RoundToInt(sprite.lowerLeftPixel.y / spritePixelHeight) - 1) * 32 +
                Mathf.RoundToInt(sprite.lowerLeftPixel.x / spritePixelWidth);
            if (contact && (LayeredBody(body) || WallDrag || wallClimbing))
                for (int strike = 0; strike < swing.Contacts; strike++)
                {
                    // Each downstroke has a swing sound, including an empty combo sweep.
                    sound.PlaySoundEffectAt(soundHolder.missSounds, swing.Combo ? 0.8f : 1f, transform.position, 0.8f, true, false, false, 0f);
                    if (swing.Combo) { slashHits.Clear(); slashSoundPlayed = false; }
                    if (KnifeCombat.Strike(this, 8 * slaughter.DamageMultiplier, false, slashHits) && !slashSoundPlayed)
                    {
                        slashSoundPlayed = true;
                        PlayKnifeHit();
                    }
                }
        }

        protected override void StartMelee()
        {
            // A new melee replaces high five, including an unfinished release.
            holdingHighFive = releasingHighFive = false;
            base.StartMelee();
        }

        protected override void StartKnifeMelee()
        {
            // BroBase selects Knife instead of ThrowingKnife when standing on an animal.
            fireHeldTime = 0f;
            swing.Cancel();
            gunFrame = 0;
            hangingKnifeBody = -1;
            base.StartKnifeMelee();
        }

        protected override void StartCustomMelee()
        {
            fireHeldTime = 0f;
            swing.Cancel();
            gunFrame = 0;
            if (doingMelee && frame <= 3)
            {
                meleeFollowUp = true;
                return;
            }
            if (!doingMelee)
            {
                int body = (Mathf.RoundToInt(sprite.lowerLeftPixel.y / spritePixelHeight) - 1) * 32 +
                    Mathf.RoundToInt(sprite.lowerLeftPixel.x / spritePixelWidth);
                hangingKnifeBody = HasRopeGrip() ? (body >= 119 && body <= 124 ? body : 119) : -1;
            }
            frame = 0;
            counter = -0.05f;
            meleeFollowUp = false;
            StartMeleeCommon();
            if (!throwingHeldObject) counter /= slaughter.AttackMultiplier;
        }

        protected override void CancelMelee()
        {
            bool keepHanging = doingMelee && hangingKnifeBody >= 0 && actionState == ActionState.Hanging;
            hangingKnifeBody = -1;
            base.CancelMelee();
            // Native melee recovery chooses a ground/air state; ceiling hangs retain their grip.
            if (keepHanging) { actionState = ActionState.Hanging; AnimateHanging(); }
        }

        protected override void ResetMeleeValues()
        {
            base.ResetMeleeValues();
            knifeThrown = false;
        }

        private void ThrowKitchenKnife()
        {
            knifeThrown = true;
            PlayAttackSound(0.44f);
            // Native Blade/Bride projectiles are simulated locally on each peer.
            // Prepare our pixels and damage before Fire, which can hit at spawn.
            KitchenKnife.Spawn(this, throwingKnife, 6 * slaughter.DamageMultiplier, xI);
            meleeChosenUnit = null;
            if (!performedMeleeAttack) { performedMeleeAttack = true; TriggerBroMeleeEvent(); }
        }

        private void PlayKnifeHit()
        { sound.PlaySoundEffectAt(soundHolder.meleeHitSound, 0.8f, transform.position, 0.8f, true, false, false, 0f); }
    }
}
