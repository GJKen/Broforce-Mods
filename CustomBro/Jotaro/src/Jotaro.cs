using BroMakerLib;
using BroMakerLib.Vanilla.Bros;
using Networking;
using UnityEngine;

namespace JotaroMod
{
    // NebroM keeps Neo's native sprites, fists, movement and BroMaker setup.
    [HeroPreset("Jotaro", HeroType.Nebro)]
    public class Jotaro : NebroM
    {
        private bool specialCommitted;

        protected override void Awake()
        {
            base.Awake();
            if (enabled) TimeStopController.InstallPatches();
        }

        protected override void PressSpecial()
        {
            if (TimeStopController.Active) return;
            if (SpecialAmmo <= 0)
            {
                HeroController.FlashSpecialAmmo(playerNum);
                return;
            }
            specialCommitted = false;
            base.PressSpecial();
        }

        protected override void UseSpecial()
        {
            if (specialCommitted || !IsMine) return;
            specialCommitted = true;
            if (SpecialAmmo <= 0 || TimeStopController.Active) return;

            SpecialAmmo--;
            global::Networking.Networking.RPC(PID.TargetAll,
                new RpcSignature(StartTimeStopRPC), false);
        }

        [AllowedRPC]
        public void StartTimeStopRPC()
        {
            if (TimeStopController.Active) return;
            TimeStopController.Begin(this);
            PlaySpecialAttackSound(0.7f);
        }

        // Releasing the key must not shorten the five-second ability.
        protected override void ReleaseSpecial() { }

        public override void Death(float xI, float yI, DamageObject damage)
        {
            TimeStopController.EndOwnedBy(this);
            base.Death(xI, yI, damage);
        }

        protected override void OnDestroy()
        {
            TimeStopController.EndOwnedBy(this);
            base.OnDestroy();
        }
    }
}
