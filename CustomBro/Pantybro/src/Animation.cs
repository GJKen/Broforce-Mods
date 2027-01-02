using UnityEngine;

namespace PantybroMod
{
    public sealed partial class Pantybro
    {
        private int bodyBeforeFire = -1;
        private int fireCell;
        private bool HasGrip
        {
            get { return actionState == ActionState.Hanging || attachedToZipline != null ||
                (actionState == ActionState.ClimbingLadder && hangingOneArmed); }
        }

        // Source arm cells use the same 32 px origin as the matching body cells.
        protected override void SetGunPosition(float xOffset, float yOffset)
        {
            gunSprite.transform.localPosition = new Vector3(0f, 0f, -1f);
            gunSprite.transform.localScale = Vector3.one;
        }

        // Pair the final body pose in Update instead of reading the preset's weapon frames.
        protected override void SetGunSprite(int spriteFrame, int spriteRow) { }

        protected override void AnimateHighFiveHold()
        {
            int pose = Mathf.Clamp(frame, 0, 1);
            base.AnimateHighFiveHold();
            // Source frames 1-2 raise/hold the hand; frame 3 starts the release turn.
            // CheckHighFive can enter release during the base call; retain that pose.
            if (holdingHighFive) BodyCell = 17 + pose;
        }

        private void SyncArms()
        {
            int cell = BodyCell;
            if (!armCells[cell])
            {
                DeactivateGun();
                return;
            }
            ActivateGun();
            SetGunPosition(0f, 0f);
            gunSprite.SetOffset(sprite.offset);
            gunSprite.SetLowerLeftPixel(cell % 32 * 32, (cell / 32 + 1) * 32);
        }

        protected override void AnimateClimbingLadder()
        {
            base.AnimateClimbingLadder();
            Vector2 cell = sprite.lowerLeftPixel;
            if (IsNearbyLadder(transform.localScale.x * 6f, 22f) && (up || down || left || right) &&
                cell.y == spritePixelHeight && cell.x >= 0f && cell.x < spritePixelWidth * 4)
                BodyCell = 32 + Mathf.Max(frame, 0) % 8;
        }

        private int BodyCell
        {
            get { return (Mathf.RoundToInt(sprite.lowerLeftPixel.y / spritePixelHeight) - 1) * 32 +
                Mathf.RoundToInt(sprite.lowerLeftPixel.x / spritePixelWidth); }
            set { sprite.SetLowerLeftPixel(value % 32 * spritePixelWidth, (value / 32 + 1) * spritePixelHeight); }
        }

        private void RestoreBody()
        {
            if (bodyBeforeFire >= 0 && BodyCell == fireCell) BodyCell = bodyBeforeFire;
            bodyBeforeFire = -1;
        }

        private void ShowFiringPose()
        {
            if (shotAge >= 0.18f || doingMelee || usingSpecial || throwingHeldObject) return;
            int pose = BodyCell;
            int phase = Mathf.Min(4, (int)(shotAge / 0.036f));
            int hand = leftGun ? 0 : 5;
            if (HasGrip)
            {
                // The active one-hand pose includes a handgun for ropes and ladders.
                if (shotAge < t) EffectsController.CreateMuzzleFlashEffect(X + Direction * 9f, Y + 8f,
                    -25f, Direction * 4f, 0f, transform);
                return;
            }
            else if ((pose >= 6 && pose <= 9) || (pose >= 40 && pose <= 47))
                fireCell = 278 + (pose == 8 || pose == 9 ? 10 : 0) + hand + phase;
            else if ((pose >= 32 && pose <= 39) || (pose >= 96 && pose <= 103))
                fireCell = 266 + (leftGun ? 0 : 6) + Mathf.Min(5, (int)(shotAge / 0.03f));
            else if (pose >= 64 && pose <= 75)
                fireCell = 298 + (pose >= 70 ? 10 : 0) + ((pose - 64) % 6 >= 3 ? 5 : 0) + phase;
            else if (pose <= 3 || pose == 24)
                fireCell = 256 + hand + phase;
            else return;
            bodyBeforeFire = pose;
            BodyCell = fireCell;
        }

        protected override void AnimateHanging()
        {
            if (doingMelee && !throwingHeldObject) AnimateKnifeMelee();
            else base.AnimateHanging();
        }

        protected override void AnimateKnifeMelee()
        {
            bool rope = attachedToZipline != null || actionState == ActionState.Hanging;
            int pose = frame;
            bool crouch = ducking || (down && !jumpingMelee);
            base.AnimateKnifeMelee();
            if (throwingHeldObject || !doingMelee) return;
            if (rope)
            {
                SetSpriteOffset(0f, actionState == ActionState.Hanging ? -2f : 0f);
                BodyCell = 391 + Mathf.Clamp(pose, 0, 6);
            }
            else if (crouch) BodyCell = 384 + Mathf.Clamp(pose, 0, 6);
        }
    }
}
