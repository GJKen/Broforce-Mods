using UnityEngine;

namespace MichaelBroMod
{
    public sealed partial class MichaelBro
    {
        private static bool LayeredBody(int body)
        {
            return body == 0 || body == 1 || body == 2 || body == 3 || body == 24 || (body >= 6 && body <= 9) ||
                (body >= 32 && body <= 47) || (body >= 64 && body <= 75) ||
                (body >= 76 && body <= 95) || (body >= 96 && body <= 103) || (body >= 119 && body <= 124);
        }

        private void SyncArms()
        {
            if (doingMelee || usingSpecial)
            {
                DeactivateGun();
                return;
            }
            int body = (Mathf.RoundToInt(sprite.lowerLeftPixel.y / spritePixelHeight) - 1) * 32 +
                Mathf.RoundToInt(sprite.lowerLeftPixel.x / spritePixelWidth);
            bool wallPose = body >= 76 && body <= 95;
            if (wallPose || WallDrag || wallClimbing)
            {
                // Blade's climb stab uses a full-body pose, not an overlaid arm.
                DeactivateGun();
                if (swing.Active)
                {
                    int pose = swing.Combo ? (swing.Frame + 1) % 4 : Mathf.Clamp(swing.Frame, 0, 6);
                    int attackBody = 288 + pose;
                    sprite.SetLowerLeftPixel((attackBody % 32) * spritePixelWidth,
                        (attackBody / 32 + 1) * spritePixelHeight);
                }
                return;
            }
            if (!LayeredBody(body))
            {
                DeactivateGun();
                return;
            }
            ActivateGun();
            // Exported arm positions share the body origin; Neo's +4 offset does not apply.
            bool crouching = (body >= 6 && body <= 9) || (body >= 40 && body <= 47);
            bool hanging = body >= 119 && body <= 124;
            bool resting = !swing.Active && ((body >= 0 && body <= 3) || body == 24 || hanging);
            bool jumping = body >= 64 && body <= 75;
            if (!swing.Active && (crouching || (body >= 32 && body <= 39) || (body >= 96 && body <= 103)))
            {
                // Like Broctor Death, locomotion arms follow the displayed body phase.
                int arm = crouching && body < 32 ? 48 : (crouching ? body : 32 + body % 8);
                SetGunPosition(0f, 0f);
                gunSprite.SetLowerLeftPixel((arm % 32) * 32, (arm / 32 + 1) * 32);
                return;
            }
            int row = hanging ? 3 : (swing.Active && swing.Combo ? 2 : 0);
            int column = swing.Active ? swing.Frame : 0;
            if (hanging && !swing.Active) column = 26;
            // The left hand grips the rope; shared right-hand weapon poses stay at their native origin.
            if (hanging && swing.Active && swing.Combo) column += 8;
            float armX = crouching ? (body < 32 ? 1f : 0f) : (resting || jumping ? -1f : 0f);
            float armY = crouching ? (body < 32 ? -1f : body >= 46 ? -3f : -4f) : hanging ? 1f : 0f;
            SetGunPosition(armX, armY);
            // Rest and attack share the body; only the independent arms change.
            gunSprite.SetLowerLeftPixel(column * 32, (row + 1) * 32);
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
        { base.AnimateKnifeMelee(); }

        protected override void AnimateHighFiveHold()
        {
            int pose = Mathf.Clamp(frame, 0, 1);
            base.AnimateHighFiveHold();
            // The third source pose belongs to release, not the waiting loop.
            if (holdingHighFive)
                sprite.SetLowerLeftPixel((17 + pose) * spritePixelWidth, spritePixelHeight);
        }

        protected override void AnimateHanging()
        {
            if (doingMelee && !throwingHeldObject) AnimateCustomMelee();
            else base.AnimateHanging();
        }

        protected override void AnimateCustomMelee()
        {
            // The edited six-pose bodies omit the pre-release arc after the two preparation poses.
            if (!throwingHeldObject && HasRopeGrip() &&
                (hangingKnifeBody == 119 || hangingKnifeBody == 124) && frame == 2) frame = 3;
            float previousCounter = counter;
            AnimateMeleeCommon();
            // Keep native grenade/mook throwing interactions on the melee key.
            if (throwingHeldObject) return;
            // Scale the native startup/follow-up holds as well as the visible poses.
            counter = previousCounter + (counter - previousCounter) / slaughter.AttackMultiplier;
            frameRate = 0.025f / slaughter.AttackMultiplier;
            int pose = Mathf.Clamp(frame, 0, 6);
            if (hangingKnifeBody >= 0 && HasRopeGrip())
            {
                float bodyOffset = actionState == ActionState.Hanging ? -2f : 0f;
                SetSpriteOffset(0f, bodyOffset);
                sprite.SetLowerLeftPixel((hangingKnifeBody % 32) * spritePixelWidth,
                    (hangingKnifeBody / 32 + 1) * spritePixelHeight);
                ActivateGun();
                SetGunPosition(0f, 1f + bodyOffset);
                gunSprite.SetLowerLeftPixel((17 + pose) * 32, 2 * 32);
            }
            else
            {
                hangingKnifeBody = -1;
                DeactivateGun();
                // Sixth non-empty source row from the bottom: row 8, columns 25..31.
                sprite.SetLowerLeftPixel((25 + pose) * spritePixelWidth, 9 * spritePixelHeight);
            }
            if (frame >= 3 && !knifeThrown) ThrowKitchenKnife();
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
