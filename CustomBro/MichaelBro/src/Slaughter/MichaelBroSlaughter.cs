using Networking;
using UnityEngine;

namespace MichaelBroMod
{
    public sealed partial class MichaelBro
    {
        internal const float SlaughterDuration = SlaughterState.Duration;
        private readonly SlaughterState slaughter = new SlaughterState();
        private SlaughterVisual slaughterVisual;
        private bool specialCommitted;
        internal bool Empowered { get { return slaughter.Active; } }

        protected override void PressSpecial()
        {
            if (Empowered || health <= 0 || IsIncapacitated()) return;
            if (SpecialAmmo <= 0) { HeroController.FlashSpecialAmmo(playerNum); return; }
            swing.Cancel();
            gunFrame = 0;
            specialCommitted = false;
            if (!hasBeenCoverInAcid) GetComponent<Renderer>().sharedMaterial = materialNormal;
            base.PressSpecial();
        }

        protected override void UseSpecial()
        {
            if (specialCommitted || !IsMine || SpecialAmmo <= 0 || Empowered) return;
            specialCommitted = true;
            SpecialAmmo--;
            HeroController.SetSpecialAmmo(playerNum, SpecialAmmo);
            TriggerBroSpecialEvent();
            global::Networking.Networking.RPC(PID.TargetAll, new RpcSignature(StartSlaughterRPC), false);
        }

        [AllowedRPC]
        public void StartSlaughterRPC()
        {
            if (health <= 0 || !slaughter.Begin()) return;
            EffectsController.CreateWhiteFlashPopSmall(X, Y + 8f);
        }

        protected override void ReleaseSpecial() { }
    }
}
