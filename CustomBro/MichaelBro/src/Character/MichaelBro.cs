using BroMakerLib;
using BroMakerLib.Vanilla.Bros;
using UnityEngine;

namespace MichaelBroMod
{
    [HeroPreset("MichaelBro", HeroType.Nebro)]
    public sealed partial class MichaelBro : NebroM
    {
        protected override void Awake()
        {
            base.Awake();
            if (!enabled) return;
            var preset = HeroController.GetHeroPrefab(HeroType.Nebro);
            useNewFrames = preset.useNewFrames;
            useDashFrames = preset.useDashFrames;
            canChimneyFlip = preset.canChimneyFlip;
            useNewLadderClimbingFrames = preset.useNewLadderClimbingFrames;
            useLadderClimbingTransition = false;
            useNewDuckingFrames = useNewThrowingFrames = useNewHighFivingFrames = true;
            useNewKnifingFrames = useNewKnifeClimbingFrames = useNewLedgeGrappleFrames = true;
            useNewPushingFrames = false;
            canAirdash = false;
            doRollOnLand = true;
            meleeType = MeleeType.ThrowingKnife;
            // Neo has no throwing-knife prefab; use Blade's native projectile.
            throwingKnife = ((Blade)HeroController.GetHeroPrefab(HeroType.Blade)).throwingKnife;
            fireRate = KnifeSwing.Duration;
            ApplyArtwork();
            KitchenKnife.InstallLaunch();
        }

        protected override void Start()
        {
            base.Start();
            if (!enabled) return;
            ApplyArtwork();
            slaughterVisual = new SlaughterVisual(GetComponent<Renderer>(), gunSprite.GetComponent<Renderer>(),
                sharedBodyMask, sharedArmsMask);
            slaughterAudio = SlaughterAudio.Create(this, slaughter, Info.path);
        }

        protected override void Update()
        {
            base.Update();
            if (!enabled || artwork == null) return;
            if (health > 0 && !doingMelee && !usingSpecial) SyncArms();
            StepSlaughter();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (slaughterVisual != null) slaughterVisual.Step(t, slaughter, enabled && health > 0);
        }

        public override void SetGestureAnimation(GestureElement.Gestures gesture)
        {
            // End melee before a gesture takes over its shared animation frame.
            if (doingMelee && gesture != GestureElement.Gestures.None) CancelMelee();
            base.SetGestureAnimation(gesture);
        }

        protected override void PressHighFiveMelee(bool forceHighFive)
        {
            if (!forceHighFive)
            {
                base.PressHighFiveMelee(false);
                return;
            }
            // Neo drops the native long-hold request and starts another melee.
            if (health <= 0 || MustIgnoreHighFiveMeleePress() || doingMelee || airdashTime > 0f) return;
            SetGestureAnimation(GestureElement.Gestures.None);
            StartHighFive();
        }

        protected override void StartHighFive()
        {
            // Update adds t after input; discard the previous animation's clock.
            counter = -t;
            base.StartHighFive();
        }

        protected override void Jump(bool wallJump)
        {
            // Neo's high-five jump checks this flag directly, bypassing canAirdash.
            airdashUpAvailable = false;
            base.Jump(wallJump);
        }

        public override void Death(float forceX, float forceY, DamageObject damage)
        {
            fireHeldTime = 0f;
            swing.Cancel();
            CancelSlaughter();
            base.Death(forceX, forceY, damage);
        }

        public override void StartPilotingUnit(Unit unit)
        {
            swing.Cancel();
            CancelSlaughter();
            base.StartPilotingUnit(unit);
        }

        protected override void OnDestroy()
        {
            CancelSlaughter();
            if (slaughterVisual != null) slaughterVisual.Destroy();
            if (slaughterAudio != null) slaughterAudio.Release();
            base.OnDestroy();
            if (artwork == null) return;
            // Native corpse fragments can still reference these materials.
            foreach (Material owned in artwork) UnityEngine.Object.Destroy(owned, 10f);
        }
    }
}
