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
            meleeType = MeleeType.Knife;
            fireRate = KnifeSwing.Duration;
            ApplyArtwork();
        }

        protected override void Start()
        {
            base.Start();
            if (!enabled) return;
            ApplyArtwork();
            slaughterVisual = new SlaughterVisual(this, artwork[0]);
        }

        protected override void Update()
        {
            base.Update();
            if (!enabled || artwork == null) return;
            if (health > 0 && !doingMelee && !usingSpecial) SyncArms();
            if (slaughterVisual != null) slaughterVisual.Step(slaughter.Remaining, health > 0);
        }

        protected override void Jump(bool wallJump)
        {
            // Neo's high-five jump checks this flag directly, bypassing canAirdash.
            airdashUpAvailable = false;
            base.Jump(wallJump);
        }

        public override void Death(float forceX, float forceY, DamageObject damage)
        {
            swing.Cancel();
            slaughter.Cancel();
            if (slaughterVisual != null) slaughterVisual.Step(0f, false);
            base.Death(forceX, forceY, damage);
        }

        public override void StartPilotingUnit(Unit unit)
        {
            swing.Cancel();
            slaughter.Cancel();
            if (slaughterVisual != null) slaughterVisual.Step(0f, false);
            base.StartPilotingUnit(unit);
        }

        protected override void OnDestroy()
        {
            if (slaughterVisual != null) slaughterVisual.Destroy();
            base.OnDestroy();
            if (artwork == null) return;
            // Native corpse fragments can still reference these materials.
            foreach (Material owned in artwork) UnityEngine.Object.Destroy(owned, 10f);
        }
    }
}
