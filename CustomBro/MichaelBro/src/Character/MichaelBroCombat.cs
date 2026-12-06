using System.Collections.Generic;
using UnityEngine;

namespace MichaelBroMod
{
    public sealed partial class MichaelBro
    {
        private readonly KnifeSwing swing = new KnifeSwing();
        private readonly HashSet<object> slashHits = new HashSet<object>();
        private readonly HashSet<object> stabHits = new HashSet<object>();
        private bool slashSoundPlayed, stabSoundPlayed;

        private bool CanSlash()
        {
            return health > 0 && !usingSpecial && !doingMelee && !IsIncapacitated() &&
                !WallDrag && !wallClimbing && !throwingHeldObject;
        }

        protected override void RunFiring()
        {
            // Bypass Blade's deflection and Neo's alternating punch selection.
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
            if (!swing.Begin()) return;
            slashHits.Clear();
            slashSoundPlayed = false;
            gunFrame = 1;
            SyncArms();
            sound.PlaySoundEffectAt(soundHolder.missSounds, 0.3f, transform.position, 0.8f, true, false, false, 0f);
            Map.DisturbWildLife(X, Y, 60f, playerNum);
            TriggerBroFireEvent();
        }

        protected override void RunGun()
        {
            slaughter.Advance(t);
            if (!CanSlash()) swing.Cancel();
            int body = (Mathf.RoundToInt(sprite.lowerLeftPixel.y / spritePixelHeight) - 1) * 32 +
                Mathf.RoundToInt(sprite.lowerLeftPixel.x / spritePixelWidth);
            if (swing.Advance(t) && LayeredBody(body) &&
                KnifeCombat.Strike(this, Empowered ? 16 : 8, false, slashHits) && !slashSoundPlayed)
            {
                slashSoundPlayed = true;
                PlayKnifeHit();
            }
            gunFrame = swing.Active ? swing.Frame + 1 : 0;
            // Native traversal can still request a weapon frame later this tick.
            if (!doingMelee && !usingSpecial && health > 0) SyncArms();
        }

        protected override void StartKnifeMelee()
        {
            swing.Cancel();
            gunFrame = 0;
            // Early repeat presses only queue a follow-up in the native state.
            // Keep this stab's hit set until a new animation actually starts.
            if (!doingMelee || frame > 3)
            {
                ResetMeleeValues();
            }
            if (!hasBeenCoverInAcid) GetComponent<Renderer>().sharedMaterial = materialNormal;
            base.StartKnifeMelee();
        }

        protected override void ResetMeleeValues()
        {
            base.ResetMeleeValues();
            stabHits.Clear();
            stabSoundPlayed = false;
        }

        protected override void PerformKnifeMeleeAttack(bool shouldTryHitTerrain, bool playMissSound)
        {
            if (!IsMine) return;
            bool hit = KnifeCombat.Strike(this, Empowered ? 32 : 16, true, stabHits);
            if (!stabSoundPlayed && (hit || playMissSound))
            {
                stabSoundPlayed = true;
                if (hit) PlayKnifeHit();
                else sound.PlaySoundEffectAt(soundHolder.missSounds, 0.3f, transform.position, 0.7f, true, false, false, 0f);
            }
            meleeHasHit |= hit;
            meleeChosenUnit = null;
            if (!performedMeleeAttack) { performedMeleeAttack = true; TriggerBroMeleeEvent(); }
        }

        private void PlayKnifeHit()
        { sound.PlaySoundEffectAt(soundHolder.meleeHitSound, 0.8f, transform.position, 0.8f, true, false, false, 0f); }
    }
}
