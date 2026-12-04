using Networking;
using UnityEngine;

namespace JotabroMod
{
    public partial class Jotabro
    {
        private static bool IgnoreBlastKnockback(DamageType damageType)
        {
            // Barrels use Fire; grenades and other blasts also use Explosion/Plasma.
            return TimeStopController.Active && (damageType == DamageType.Explosion ||
                damageType == DamageType.Fire || damageType == DamageType.Plasma);
        }

        [AllowedRPC]
        public override void Knock(DamageType damageType, float xI, float yI, bool forceTumble)
        {
            // ExplodeUnits calls this immediately, outside the frozen Update loop.
            if (IgnoreBlastKnockback(damageType)) return;
            base.Knock(damageType, xI, yI, forceTumble);
        }

        public override void Damage(int damage, DamageType damageType, float xI, float yI,
            int direction, MonoBehaviour damageSender, float hitX, float hitY)
        {
            if (!IgnoreBlastKnockback(damageType))
            {
                base.Damage(damage, damageType, xI, yI, direction, damageSender, hitX, hitY);
                return;
            }
            float moveX = this.xI, blastX = xIBlast, moveY = this.yI;
            // Native Damage can add rocket-jump lift without calling Knock.
            // Keep its damage rules, including the jump branch, and remove only
            // the new impulse on a surviving hero. Existing momentum is retained.
            base.Damage(damage, damageType, xI, yI, direction, damageSender, hitX, hitY);
            if (health > 0)
            {
                this.xI = moveX;
                xIBlast = blastX;
                this.yI = moveY;
            }
        }
    }
}
