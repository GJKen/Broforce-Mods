using Networking;
using UnityEngine;

namespace MichaelBroMod
{
    public sealed partial class MichaelBro
    {
        private bool receivingDamage;

        // Blade treats IsAttacking as a melee-parry gate inside Damage.
        protected override bool IsAttacking()
        { return !receivingDamage && base.IsAttacking(); }

        [AllowedRPC]
        public override void Knock(DamageType type, float forceX, float forceY, bool forceTumble)
        {
            bool resist = Empowered && !receivingDamage;
            base.Knock(type, resist ? forceX * 0.25f : forceX,
                resist ? forceY * 0.25f : forceY, Empowered ? false : forceTumble);
        }

        public override void Damage(int damage, DamageType type, float forceX, float forceY,
            int direction, MonoBehaviour sender, float hitX, float hitY)
        {
            float moveX = xI, blastX = xIBlast, moveY = yI;
            bool resist = Empowered;
            receivingDamage = true;
            try { base.Damage(damage, type, forceX, forceY, direction, sender, hitX, hitY); }
            finally { receivingDamage = false; }
            if (resist && health > 0)
            {
                xI = moveX + (xI - moveX) * 0.25f;
                xIBlast = blastX + (xIBlast - blastX) * 0.25f;
                yI = moveY + (yI - moveY) * 0.25f;
            }
        }
    }
}
