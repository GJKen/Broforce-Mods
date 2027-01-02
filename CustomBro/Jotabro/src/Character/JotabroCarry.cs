using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using Networking;
using UnityEngine;

namespace JotabroMod
{
    public partial class Jotabro
    {
        private static readonly FieldInfo gestureMovementLock = typeof(TestVanDammeAnim).GetField(
            "blockMovementForGesture", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo detachSkinnedMook = typeof(SkinnedMook).GetMethod(
            "StopAllHangingStuff", BindingFlags.Instance | BindingFlags.NonPublic);
        private Mook carriedMook;
        private MookPickupState pickup;
        private Vector2 pickupStart;
        private float carriedZ;
        private Vector3 carryGunOffset;
        private SpriteBase.ANCHOR_METHOD carryGunAnchor;
        private int pickupFacing;
        private int pickupStartedFrame;
        private readonly MookPickupInput pickupInput = new MookPickupInput();
        private bool pickupComboReady;
        private bool consumePickupFlex;
        private bool HasMookPickup { get { return pickup != null; } }

        protected override void CheckInput()
        {
            base.CheckInput();
            if (!IsMine || PauseController.pauseStatus != PauseStatus.UnPaused || Time.timeScale <= 0f) return;
            pickupInput.Update(highFive, buttonGesture);
            bool ready = TimeStopController.Active && TimeStopController.CanMove(this) && pickupInput.Ready;
            bool consumeFlex = buttonGesture && (consumePickupFlex || ready);
            // Native input sync does not include buttonGesture.
            if (ready != pickupComboReady || consumeFlex != consumePickupFlex)
                global::Networking.Networking.RPC<bool, bool>(PID.TargetAll,
                    new RpcSignature<bool, bool>(MookPickupInputRPC), ready, consumeFlex, false);
            if (HasMookPickup && pickupInput.KnifePressed)
                global::Networking.Networking.RPC(PID.TargetAll,
                    new RpcSignature(EndMookPickupRPC), false);
            else if (ready && !HasMookPickup)
            {
                // Flex can lock native melee before the second key arrives.
                // Resolve the combo here after both keys have been sampled.
                FindNearbyMook();
                if (nearbyMook != null) ThrowBackMook(nearbyMook);
            }
        }

        [AllowedRPC]
        public void MookPickupInputRPC(bool ready, bool consumeFlex)
        {
            pickupComboReady = ready;
            consumePickupFlex = consumeFlex;
        }

        [AllowedRPC]
        public override void SetGestureAnimation(GestureElement.Gestures gesture)
        {
            // Native Update dispatches Flex one frame after sampling input.
            if (gesture == GestureElement.Gestures.Flex &&
                (HasMookPickup || consumePickupFlex)) return;
            // End melee before a gesture takes over its shared animation frame.
            if (doingMelee && gesture != GestureElement.Gestures.None) CancelMelee();
            base.SetGestureAnimation(gesture);
        }

        protected override void PressHighFiveMelee(bool forceHighFive)
        {
            if (HasMookPickup) return;
            if (!forceHighFive)
            {
                base.PressHighFiveMelee(false);
                return;
            }
            // Neo drops forceHighFive and starts another knife attack. Keep
            // the native hold timer, but finish its request with a high five.
            if (health <= 0 || MustIgnoreHighFiveMeleePress() || doingMelee || airdashTime > 0f) return;
            SetGestureAnimation(GestureElement.Gestures.None);
            StartHighFive();
        }

        protected override void FindNearbyMook()
        {
            if (!TimeStopController.Active || !TimeStopController.CanMove(this) || !pickupComboReady)
            {
                base.FindNearbyMook();
                return;
            }
            nearbyMook = CanPickUpMook(skinnedMookOnMyBack) ? skinnedMookOnMyBack :
                MookPickupTargets.Find(X, Y, Direction);
        }

        private bool CanPickUpMook(Mook mook)
        {
            return MookPickupTargets.CanPickUp(mook, mook != null && mook == skinnedMookOnMyBack);
        }

        protected override void ThrowBackMook(Mook mook)
        {
            if (!TimeStopController.Active || !TimeStopController.CanMove(this) || !pickupComboReady)
            {
                base.ThrowBackMook(mook);
                return;
            }
            if (!IsMine || HasMookPickup || !CanPickUpMook(mook)) return;
            foreach (Jotabro other in UnityEngine.Object.FindObjectsOfType<Jotabro>())
                if (other.carriedMook == mook) return;
            global::Networking.Networking.RPC<Mook>(PID.TargetAll,
                new RpcSignature<Mook>(BeginMookPickupRPC), mook, false);
        }

        [AllowedRPC]
        public void BeginMookPickupRPC(Mook mook)
        {
            if (!TimeStopController.Active || HasMookPickup || !CanPickUpMook(mook)) return;
            if (mook == skinnedMookOnMyBack) detachSkinnedMook.Invoke(mook, null);
            CancelMelee();
            base.SetGestureAnimation(GestureElement.Gestures.None);
            gestureMovementLock.SetValue(this, false);
            holdingHighFive = releasingHighFive = false;
            nearbyMook = null;
            meleeChosenUnit = null;
            carriedMook = mook;
            carriedZ = mook.transform.position.z;
            pickupFacing = Direction;
            pickupStart = new Vector2((mook.X - X) * Direction, mook.Y - Y);
            string[] lines = File.ReadAllLines(Path.Combine(Info.path, "mook-pickup.txt"));
            float[] durations = Array.ConvertAll<string, float>(lines,
                delegate(string value) { return float.Parse(value, CultureInfo.InvariantCulture); });
            pickup = new MookPickupState(durations);
            pickup.Begin();
            pickupStartedFrame = Time.frameCount;
            carryGunOffset = gunSprite.offset;
            carryGunAnchor = gunSprite.anchor;
            gunFrame = 0;
            gunCounter = 0f;
            specialAttackDashTime = 0f;
            airdashTime = 0f;
            frame = 0;
            counter = 0f;
            // Keep the enemy outside the hero hierarchy. Parenting would give
            // frozen enemy components the hero's time-stop movement context.
            RenderMookPickup();
            PositionCarriedMook();
        }

        private void StepMookPickup()
        {
            if (!HasMookPickup) return;
            if (IsCarryTraversal)
            {
                EndMookPickup(false);
                ChangeFrame();
                return;
            }
            if (carriedMook == null || carriedMook.health <= 0 || health <= 0 ||
                !TimeStopController.Active || IsIncapacitated())
            {
                EndMookPickup();
                return;
            }
            if (PauseController.pauseStatus == PauseStatus.UnPaused && Time.timeScale > 0f &&
                TimeStopController.CanMove(this) && pickupStartedFrame != Time.frameCount) pickup.Advance(t);
            RenderMookPickup();
        }

        protected override void ChangeFrame()
        {
            // Let native traversal select its pose exactly once, without
            // resetting the animation clock or advancing chimneyFlip twice.
            if (HasMookPickup && IsCarryTraversal) EndMookPickup(false);
            if (HasMookPickup)
            {
                if (pickup.Carrying && actionState == ActionState.ClimbingLadder)
                    frameRate = 0.044455f;
                else if (pickup.Carrying && actionState == ActionState.Running)
                {
                    if (IsCarryCrouching) base.AnimateActualDuckingRunning();
                    else base.AnimateActualNewRunningFrames();
                }
                RenderMookPickup();
                return;
            }
            base.ChangeFrame();
        }

        private bool IsCarryTraversal
        {
            get { return chimneyFlip || wallClimbing || WallDrag ||
                actionState == ActionState.Hanging || attachedToZipline != null; }
        }

        private bool IsCarryGroundDash
        {
            get { return actionState == ActionState.Running && dashing && useDashFrames && !ducking; }
        }

        private bool IsCarryCrouching
        {
            get { return ducking && useDuckingFrames &&
                (actionState == ActionState.Running || actionState == ActionState.Idle); }
        }

        private int CarryBodyCell
        {
            get
            {
                if (actionState == ActionState.ClimbingLadder)
                    return pickup.LadderBodyCell(up || down || left || right, frame);
                return pickup.BodyCell(IsCarryGroundDash, IsCarryCrouching, actionState == ActionState.Running,
                    actionState == ActionState.Running ? frame : 0);
            }
        }

        private void RenderMookPickup()
        {
            SetSpriteOffset(0f, 0f);
            int body = CarryBodyCell;
            sprite.SetLowerLeftPixel(body % 32 * spritePixelWidth, (body / 32 + 1) * spritePixelHeight);
            GetComponent<Renderer>().sharedMaterial = materialNormal;
            ActivateGun();
            gunSprite.meshRender.sharedMaterial = gunMaterial;
            gunSprite.SetAnchor(sprite.anchor);
            gunSprite.SetOffset(sprite.offset);
            // Native Neo places his arms four pixels to the right. These
            // source cels already use the complete body's coordinates.
            gunSprite.transform.localPosition = new Vector3(0f, 0f, -4f);
            gunSprite.transform.localScale = Vector3.one;
            int arm = MookPickupState.ArmCell(body);
            gunSprite.SetLowerLeftPixel(arm % 32 * gunSpritePixelWidth, (arm / 32 + 1) * gunSpritePixelHeight);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (HasMookPickup && carriedMook != null)
            {
                RenderMookPickup();
                PositionCarriedMook();
            }
        }

        private void PositionCarriedMook()
        {
            int body = CarryBodyCell;
            Vector2 offset = JotabroArtwork.CarryOffsets[body < 480 ? 32 + body - 472 : body - 480];
            float x = Mathf.Round(X + (pickup.EnemyX(pickupStart.x) + offset.x) * Direction);
            float y = Mathf.Round(Y + pickup.EnemyY(pickupStart.y) + offset.y);
            carriedMook.SetXY(x, y);
            float bodyZ = transform.TransformPoint(sprite.offset).z;
            carriedMook.transform.position = new Vector3(x, y, bodyZ - 2f);
        }

        internal void EndMookPickup()
        {
            EndMookPickup(true);
        }

        private void EndMookPickup(bool resetAnimation)
        {
            if (!HasMookPickup) return;
            int animationFrame = frame;
            if (carriedMook != null)
            {
                Vector3 position = carriedMook.transform.position;
                position.z = carriedZ;
                carriedMook.transform.position = position;
            }
            carriedMook = null;
            pickup = null;
            base.SetGestureAnimation(GestureElement.Gestures.None);
            gestureMovementLock.SetValue(this, false);
            holdingHighFive = releasingHighFive = false;
            gunSprite.SetAnchor(carryGunAnchor);
            gunSprite.SetOffset(carryGunOffset);
            SetGunPosition(0f, 0f);
            gunFrame = 0;
            SetGunFrame();
            if (!resetAnimation)
            {
                // Clearing a native gesture can reset frame even for None.
                frame = animationFrame;
                return;
            }
            frame = 0;
            counter = 0f;
            ChangeFrame();
        }

        [AllowedRPC]
        public void EndMookPickupRPC()
        {
            // Consume the drop press rather than immediately forcing a native
            // high-five after the original pickup key was held for a long time.
            showHighFiveAfterMeleeTimer = 0f;
            EndMookPickup();
        }

        protected override bool MustIgnoreHighFiveMeleePress()
        {
            return HasMookPickup || base.MustIgnoreHighFiveMeleePress();
        }

        protected override void CalculateMovement()
        {
            if (HasMookPickup && !pickup.Carrying)
            {
                xI = 0f;
                return;
            }
            base.CalculateMovement();
        }

        protected override void CheckFacingDirection()
        {
            if (HasMookPickup && !pickup.Carrying)
            {
                transform.localScale = new Vector3(pickupFacing, yScale, 1f);
                return;
            }
            base.CheckFacingDirection();
        }
    }
}
