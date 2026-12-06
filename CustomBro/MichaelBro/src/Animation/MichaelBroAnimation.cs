using UnityEngine;

namespace MichaelBroMod
{
    public sealed partial class MichaelBro
    {
        private static bool LayeredBody(int body)
        {
            return body == 0 || body == 1 || body == 2 || body == 3 || body == 24 || (body >= 6 && body <= 9) ||
                (body >= 32 && body <= 47) || (body >= 64 && body <= 75) ||
                (body >= 96 && body <= 103) || (body >= 119 && body <= 124);
        }

        private void SyncArms()
        {
            if (doingMelee || usingSpecial)
            {
                DeactivateGun();
                if (!hasBeenCoverInAcid) GetComponent<Renderer>().sharedMaterial = materialNormal;
                return;
            }
            int body = (Mathf.RoundToInt(sprite.lowerLeftPixel.y / spritePixelHeight) - 1) * 32 +
                Mathf.RoundToInt(sprite.lowerLeftPixel.x / spritePixelWidth);
            if (!LayeredBody(body))
            {
                DeactivateGun();
                if (!hasBeenCoverInAcid) GetComponent<Renderer>().sharedMaterial = materialNormal;
                return;
            }
            ActivateGun();
            // Exported arm positions share the body origin; Neo's +4 offset does not apply.
            bool crouching = (body >= 6 && body <= 9) || (body >= 40 && body <= 47);
            bool hanging = body >= 119 && body <= 124;
            bool resting = !swing.Active && (body == 0 || body == 3 || body == 24);
            SetGunPosition(crouching ? 2f : resting ? -1f : 0f, crouching ? -1f : 0f);
            int row = hanging ? 3 : 0;
            // Rest and attack share the body; only the independent arms change.
            gunSprite.SetLowerLeftPixel((swing.Active ? swing.Frame : 0) * 32, (row + 1) * 32);
            if (!hasBeenCoverInAcid) GetComponent<Renderer>().sharedMaterial = materialArmless;
        }

        protected override void SetGunPosition(float xOffset, float yOffset)
        { gunSprite.transform.localPosition = new Vector3(xOffset, yOffset, -1f); }

        protected override void SetGunSprite(int spriteFrame, int spriteRow)
        {
            // Traversal calls this after RunGun. Keep it on our own valid atlas cells.
            if (artwork != null && !doingMelee && !usingSpecial) SyncArms();
        }

        protected override void AnimateClimbingLadder()
        {
            base.AnimateClimbingLadder();
            Vector2 cell = sprite.lowerLeftPixel;
            if (IsNearbyLadder(transform.localScale.x * 6f, 22f) && (up || down || left || right) &&
                cell.y == spritePixelHeight && cell.x >= 0 && cell.x < spritePixelWidth * 4)
                sprite.SetLowerLeftPixel((Mathf.Max(frame, 0) % 8) * spritePixelWidth, spritePixelHeight * 2);
        }

        protected override void AnimateKnifeMelee()
        {
            AnimateMeleeCommon();
            // AnimateMeleeCommon can replace this attack with a native throw.
            if (throwingHeldObject) return;
            DeactivateGun();
            if (!hasBeenCoverInAcid) GetComponent<Renderer>().sharedMaterial = materialNormal;
            frameRate = 0.06f;
            int pose = Mathf.Clamp(frame, 0, 6);
            sprite.SetLowerLeftPixel(((standingMelee ? 0 : 8) + pose) * spritePixelWidth,
                10 * spritePixelHeight);
            if (frame >= 3 && frame <= 4) PerformKnifeMeleeAttack(true, !stabSoundPlayed);
            if (frame >= 6)
            {
                frame = 0;
                CancelMelee();
            }
        }

        protected override void AnimateSpecial()
        {
            SetSpriteOffset(0f, 0f);
            DeactivateGun();
            frameRate = 0.055f;
            // Existing knife-raising poses, followed by the prepared stance.
            int[] poses = { 25, 26, 28, 29, 30, 31 };
            sprite.SetLowerLeftPixel(poses[Mathf.Clamp(frame, 0, 5)] * spritePixelWidth, spritePixelHeight);
            if (frame >= 2) UseSpecial();
            if (frame >= 5) { frame = 0; usingSpecial = false; }
        }
    }
}
